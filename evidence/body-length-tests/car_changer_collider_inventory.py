import sys, json, math, UnityPy

def qmul(a, b):
    ax, ay, az, aw = a; bx, by, bz, bw = b
    return (aw*bx + ax*bw + ay*bz - az*by,
            aw*by - ax*bz + ay*bw + az*bx,
            aw*bz + ax*by - ay*bx + az*bw,
            aw*bw - ax*bx - ay*by - az*bz)

def qrot(q, v):
    x, y, z, w = q
    vx, vy, vz = v
    # v' = q v q*
    tx = 2*(y*vz - z*vy); ty = 2*(z*vx - x*vz); tz = 2*(x*vy - y*vx)
    return (vx + w*tx + (y*tz - z*ty), vy + w*ty + (z*tx - x*tz), vz + w*tz + (x*ty - y*tx))

class Frame:
    def __init__(self, q=(0,0,0,1), t=(0,0,0), s=(1,1,1)):
        self.q, self.t, self.s = q, t, s
    def point(self, p):
        p = (p[0]*self.s[0], p[1]*self.s[1], p[2]*self.s[2])
        r = qrot(self.q, p)
        return (r[0]+self.t[0], r[1]+self.t[1], r[2]+self.t[2])
    def child(self, tr):
        lq = (tr.m_LocalRotation.x, tr.m_LocalRotation.y, tr.m_LocalRotation.z, tr.m_LocalRotation.w)
        lt = (tr.m_LocalPosition.x, tr.m_LocalPosition.y, tr.m_LocalPosition.z)
        ls = (tr.m_LocalScale.x, tr.m_LocalScale.y, tr.m_LocalScale.z)
        # approximate: non-uniform parent scale with rotation is ignored beyond component product
        t = self.point(lt)
        return Frame(qmul(self.q, lq), t, (self.s[0]*ls[0], self.s[1]*ls[1], self.s[2]*ls[2]))
    def axes(self):
        return [qrot(self.q, a) for a in ((1,0,0),(0,1,0),(0,0,1))]

def comps(go):
    out = []
    for c in go.m_Component:
        ptr = c.component if hasattr(c, "component") else c[1]
        try:
            out.append(ptr.read())
        except Exception:
            pass
    return out

def tname(obj):
    return obj.object_reader.type.name

def walk(tr, frame, path, rows, mods):
    go = tr.m_GameObject.read()
    here = frame.child(tr)
    p = path + "/" + go.m_Name if path else go.m_Name
    for c in comps(go):
        kind = tname(c)
        if kind == "MonoBehaviour":
            try:
                tree = c.object_reader.read_typetree()
            except Exception:
                tree = {}
            script = None
            try:
                script = c.m_Script.read().m_ClassName
            except Exception:
                pass
            if script and ("Hide" in script or "Move" in script or "Teleport" in script):
                mods.append({"path": p, "script": script, "fields": {k: v for k, v in tree.items() if not k.startswith("m_")}})
        if kind in ("BoxCollider", "MeshCollider", "CapsuleCollider", "SphereCollider"):
            row = {"path": p, "kind": kind, "active": bool(go.m_IsActive), "enabled": bool(getattr(c, "m_Enabled", 1)),
                   "trigger": bool(getattr(c, "m_IsTrigger", 0))}
            if kind == "BoxCollider":
                ctr = (c.m_Center.x, c.m_Center.y, c.m_Center.z); sz = (c.m_Size.x, c.m_Size.y, c.m_Size.z)
                corners = [here.point((ctr[0]+sx*sz[0]/2, ctr[1]+sy*sz[1]/2, ctr[2]+sz_*sz[2]/2))
                           for sx in (-1,1) for sy in (-1,1) for sz_ in (-1,1)]
                row["min"] = [round(min(c_[i] for c_ in corners), 3) for i in range(3)]
                row["max"] = [round(max(c_[i] for c_ in corners), 3) for i in range(3)]
                # which local axis is aligned with car z?
                ax = here.axes()
                zc = [abs(a[2]) for a in ax]
                row["forwardAlignment"] = [round(v, 4) for v in zc]
                row["alignedAxis"] = next((("xyz")[i] for i in range(3) if zc[i] > 0.9999), None)
            elif kind == "MeshCollider":
                try:
                    m = c.m_Mesh.read(); row["mesh"] = m.m_Name
                except Exception:
                    row["mesh"] = None
                o = here.point((0,0,0)); row["origin"] = [round(v,3) for v in o]
            else:
                o = here.point((c.m_Center.x, c.m_Center.y, c.m_Center.z)); row["centre"] = [round(v,3) for v in o]
            rows.append(row)
    for ch in tr.m_Children:
        walk(ch.read(), here, p, rows, mods)

def transform_of(go):
    for c in comps(go):
        if tname(c) == "Transform":
            return c

result = {}
for path in sys.argv[1:]:
    env = UnityPy.load(path)
    byid = {o.path_id: o for o in env.objects}
    mod = path.replace("\\", "/").split("/")[-2]
    for o in env.objects:
        if o.type.name != "MonoBehaviour":
            continue
        try:
            tree = o.read_typetree()
        except Exception:
            continue
        if "ModificationId" not in tree or "CollisionCollider" not in tree:
            continue
        entry = {"mod": mod, "incompatible": tree.get("IncompatibleModifications"),
                 "hideBody": tree.get("HideOriginalBody"), "groups": {}}
        for field in ("BodyPrefab", "CollisionCollider", "WalkableCollider", "ItemsCollider", "InteriorPrefab", "InteriorLODPrefab"):
            pid = tree.get(field, {}).get("m_PathID", 0)
            if not pid or pid not in byid:
                continue
            go = byid[pid].read()
            tr = transform_of(go)
            rows, mods = [], []
            walk(tr, Frame(), "", rows, mods)
            entry["groups"][field] = {"root": go.m_Name, "colliders": rows if field != "BodyPrefab" else len(rows),
                                      "bodyColliders": rows if field == "BodyPrefab" else None, "modifiers": mods}
        result[tree["ModificationId"] + "@" + mod] = entry
# Usage: python car_changer_collider_inventory.py <change_bundle>... (UnityPy). Prints each Car Changer config's collider prefabs in car space.
for k, e in result.items():
    print("==", k, "incompatible", e["incompatible"])
    for g, d in e["groups"].items():
        cols = d["colliders"] if isinstance(d["colliders"], list) else d["bodyColliders"] or []
        print("  ", g, d["root"], "colliders", len(cols), "modifiers", [(m["script"], m["path"]) for m in d["modifiers"]])
        for r in cols:
            if r["kind"] == "BoxCollider":
                print("     ", r["kind"], r["path"], "z", r["min"][2], "..", r["max"][2], "y", r["min"][1], "..", r["max"][1], "aligned", r["alignedAxis"], r["forwardAlignment"], "" if r["active"] else "INACTIVE", "trig" if r["trigger"] else "")
            else:
                print("     ", r["kind"], r["path"], r.get("mesh"), r.get("origin") or r.get("centre"), "" if r["active"] else "INACTIVE")

