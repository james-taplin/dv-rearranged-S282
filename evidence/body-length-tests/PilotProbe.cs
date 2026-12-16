using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

// Validate.BodyRecipes.ps1 -PilotLab <absolute path to Validate.ArticulatedCurves lab.json>
public static partial class BodyRecipeProbe
{
    // James, 15 Dec 2026: a generated solid must be closed and face outward under its renderer's
    // winding rule (a mirrored transform reverses the culling): no edge used an odd number of times
    // (welded by position) and every welded island enclosing positive volume. Null when sound.
    static string SolidFault(MeshFilter f, Transform car)
    {
        var m = f.sharedMesh; var vs = m.vertices; var tr = m.triangles;
        var w = car.worldToLocalMatrix * f.transform.localToWorldMatrix;
        float flip = w.determinant < 0f ? -1f : 1f;
        Vector3Int Key(Vector3 q) => new Vector3Int(Mathf.RoundToInt(q.x * 2000f), Mathf.RoundToInt(q.y * 2000f), Mathf.RoundToInt(q.z * 2000f));
        var pts = tr.Select(i => w.MultiplyPoint3x4(vs[i])).ToArray();
        var parent = new Dictionary<Vector3Int, Vector3Int>();
        Vector3Int Find(Vector3Int k) { while (parent[k] != k) { parent[k] = parent[parent[k]]; k = parent[k]; } return k; }
        foreach (var q in pts) { var k = Key(q); if (!parent.ContainsKey(k)) parent[k] = k; }
        var edges = new Dictionary<(Vector3Int, Vector3Int), int>();
        for (int k = 0; k + 2 < pts.Length; k += 3)
        {
            var r = Find(Key(pts[k]));
            for (int j = 1; j < 3; j++) { var o = Find(Key(pts[k + j])); if (o != r) parent[o] = r; }
            for (int j = 0; j < 3; j++)
            {
                Vector3Int a = Key(pts[k + j]), b = Key(pts[k + (j + 1) % 3]);
                if (a == b) continue;
                var e = a.x < b.x || a.x == b.x && (a.y < b.y || a.y == b.y && a.z < b.z) ? (a, b) : (b, a);
                edges[e] = edges.TryGetValue(e, out int n) ? n + 1 : 1;
            }
        }
        var volume = new Dictionary<Vector3Int, float>();
        for (int k = 0; k + 2 < pts.Length; k += 3)
        {
            var r = Find(Key(pts[k]));
            volume[r] = (volume.TryGetValue(r, out var v0) ? v0 : 0f) + flip * Vector3.Dot(pts[k], Vector3.Cross(pts[k + 1], pts[k + 2])) / 6f;
        }
        int open = edges.Values.Count(n => n % 2 != 0), inside = volume.Values.Count(v => v < 1e-7f);
        return open == 0 && inside == 0 ? null : f.name + ": " + open + " open edge(s), " + inside + " inside-out island(s)";
    }

    // 57 is body-only and absent from the running-gear capture. Use its actual
    // measured layout and production solver on steady arcs through both bogies.
    static IEnumerable<(Vector3, Quaternion)> FatPilotPoses(Component runner)
    {
        var layout = Call(runner.GetType(), "MeasureBigMallet", runner, Enum.ToObject(T("WheelArrangementType"), 57), false);
        float pin = (float)Get(layout, "PinZ"), scale = (float)Get(layout, "Scale");
        float[] drivers = { 3.2f, 4.7495f, 6.3f, 8f };
        float[] Axles(string field) => drivers.Select(z => (float)Get(layout, field) + scale * z).ToArray();
        var groups = new[] { Axles("RearOffset"), Axles("FrontOffset") };
        var nodes = new[] { groups[0].First(), pin, groups[1].Last() };
        Mark("Fat Fellow nodes " + string.Join(",", nodes));
        var type = T("ArticulatedRailFit");
        var fit = Activator.CreateInstance(type, F, null, new object[] { nodes }, null);
        yield return (Vector3.zero, Quaternion.identity);
        foreach (float radius in new[] { 35f, -35f, 45f, -45f, 50f, -50f })
        {
            Call(type, "Clear", fit);
            float d = Mathf.Sqrt(radius * radius - 2.4f * 2.4f);
            for (int k = 0; k < 2; ++k)
                foreach (float z in groups[k])
                {
                    float x = Mathf.Sign(radius) * d * (Mathf.Abs(radius) / Mathf.Sqrt(d*d + (z-5.6f)*(z-5.6f)) - 1f);
                    Call(type, "Sample", fit, k, z, x);
                }
            Check((bool)Call(type, "Solve", fit), "Fat Fellow rail fit");
            Quaternion Turn(int k) => Quaternion.AngleAxis(Mathf.Asin((float)Call(type, "Sine", fit, k)) * Mathf.Rad2Deg, Vector3.up);
            var hinge = new Vector3((float)Call(type, "Lateral", fit, 0), 0, nodes[0]) + Turn(0) * Vector3.forward * (pin - nodes[0]);
            yield return (hinge - Turn(1) * Vector3.forward * pin, Turn(1));
        }
    }

    static IEnumerator RunPilotCases(GameObject template, string lab, string output)
    {
        var cases = JObject.Parse(File.ReadAllText(lab))["cases"].ToDictionary(c => (int)c["id"]);
        var results = new JArray();
        var type = T("WheelRearranger");
        foreach (int id in Enumerable.Range(0, 58).Where(i => (bool)Call("WheelArrangement", "IsArticulatedId", i)))
        {
            Mark("Pilot " + id);
            var car = Rig(template);
            var recipe = Call("BodyLengthRecipe", "Native", id);
            var owner = Call("BodyLengthRestoration", "RestoreEarly", car, recipe);
            var layout = Get(recipe, "Layout");
            var presentation = Call("BodyLengthPresentation", "Begin", car, layout);
            var runner = id == 57 ? Gear(car, owner, id) : car.gameObject.AddComponent(type);
            Set(runner, "loco", car);
            var level = car.transform.Find("LocoS282A_Body/Static_LOD0");
            var split = level.Find("s282a_split_body(Clone)");
            Set(runner, "splitLoco", split);
            var frame = id == 57 ? (Transform)Get(runner,"articulatedFrontFrame") :
                Child(car.transform.Find("LocoS282A_Body/MovingParts_LOD0"), "pin");
            var engine = Child(frame, "front");
            Set(runner, "articulatedFrontFrame", frame);
            Set(runner, "articulatedFrontRoot", engine);
            var buffers = car.transform.Find("[buffers]");
            var stems = level.Find("s282_buffer_stems");
            if (id == 57) // LMS MovePilot's visual offsets. The recipe owns the anchor and interior mounts.
                foreach (var part in new[] { buffers, stems }) part.localPosition += Vector3.forward * 2.55f;
            Call(type, "FinishBodyFittings", runner, presentation, layout);
            bool truckless = (bool)Call("WheelArrangement", "UsesTrucklessGirder", id);
            if (truckless) Call(type, "ApplyNoLeadingTruckFront", runner, id);
            var pilot = split.Find("s282a_pilot");
            var rails = level.parent.GetComponentsInChildren<MeshRenderer>(true)
                .Where(r => r.name == "s282a_handrail_f").ToDictionary(r => r, r => r.enabled);
            var sideRail = split.Find("s282a_handrail_l").GetComponent<MeshRenderer>();
            bool sideEnabled = sideRail.enabled;
            var beam = pilot.Find("s282a_pilot_frame").GetComponent<MeshFilter>();
            var saddle = split.Find("s282a_front_boiler_support");
            var box = split.Find("s282a_frame_box_front");
            var step = split.Find("s282a_steps_l");
            var original = step.GetComponent<MeshFilter>().sharedMesh;
            var chain = car.frontCoupler.visualCoupler.chain;
            var hose = car.frontCoupler.visualCoupler.hoses;
            var chainLocal = chain.localPosition;
            var hoseLocal = hose.localPosition;
            var anchor = car.FrontCouplerAnchor.localPosition;
            var fixedPoint = saddle.position;
            var rest = new[] { pilot, box, step, split.Find("s282a_steps_r"),
                buffers.Find("Buffer_FL"), buffers.Find("Buffer_FR"), stems }.ToDictionary(p => p, p => p.position);
            var nose = UsedBounds(beam.sharedMesh, beam.transform, car.transform);
            var directions = rest.Keys.ToDictionary(t => t, t => t.forward);
            Check(nose.max.z > (id == 57 ? 14.1f : 11.6f), "Actual pilot deck " + id + " " + nose);
            var reference = new Vector3(0, 1.039f, nose.max.z);
            var local = pilot.InverseTransformPoint(reference);
            var poses = id == 57 ? FatPilotPoses(runner).ToList() : cases[id]["poses"].Select(p => {
                var m = p["engines"]["front"];
                return (new Vector3((float)m[12], (float)m[13], (float)m[14]),
                    Quaternion.LookRotation(new Vector3((float)m[8], (float)m[9], (float)m[10])));
            }).ToList();
            Check(poses.Count == (id == 57 ? 7 : 79), "Missing curve poses");
            var pivot = Vector3.forward * (id == 57 ? (float)Get(Call(type, "MeasureBigMallet", runner,
                Enum.ToObject(T("WheelArrangementType"), id), false), "PinZ") : (float)cases[id]["pinZ"]);
            frame.localPosition = pivot; engine.localPosition = -pivot;
            bool railsShown = rails.Any(r => r.Value && r.Key.transform.parent == split);
            Call(type, "BindArticulatedPilot", runner, id);
            Check(rails.Count == 2 && rails.Keys.All(r => !r.enabled) && sideRail.enabled == sideEnabled,
                "Front rails hidden in both split LODs, side rail unchanged");
            // James, 15 Dec 2026: steps split at a tread, rails cut into posts and a smokebox rail.
            var hanging = new[] { "s282a_steps_l (boiler)", "s282a_steps_r (boiler)" }.Select(n => split.Find(n)).ToArray();
            Check(hanging.All(h => h != null && h.GetComponent<MeshRenderer>().enabled), "Upper steps stay on the boiler " + id);
            foreach (var h in hanging)
            {
                var b = UsedBounds(h.GetComponent<MeshFilter>().sharedMesh, h, car.transform);
                // James, 15 Dec 2026: the whole step hangs from the board, feet at y1.10, nothing on the deck.
                Check(b.min.y > 1.26f && b.min.y < 1.27f && b.max.y > 2.18f, "Hanging step span " + id + " " + b);
            }
            foreach (var name in new[] { "s282a_steps_l", "s282a_steps_r" })
            {
                var nativeStep = engine.Find(name);
                Check(nativeStep != null && split.Find(name) == null && !nativeStep.GetComponent<MeshRenderer>().enabled,
                    "Native step carried and hidden " + name);
            }
            var springClamps = engine.GetComponentsInChildren<MeshFilter>(true).Where(m => m.name == "Rearranged spring hanger clamps").ToArray();
            // James, 15 and 16 Dec 2026: clamps on both ends of each hanger bolt, a child of the spring unit,
            // from |x| .246 (inboard) to .70 (outboard) and seated on the rail top (y.915). The rig's own front root
            // carries no suspension, so the clamps are built only in game; check any that are present.
            foreach (var clamp in springClamps)
            {
                var cb = UsedBounds(clamp.sharedMesh, clamp.transform, car.transform);
                float inner = Mathf.Min(Mathf.Abs(cb.min.x), Mathf.Abs(cb.max.x)), outer = Mathf.Max(Mathf.Abs(cb.min.x), Mathf.Abs(cb.max.x));
                Check(cb.min.x * cb.max.x > 0f && inner > .24f && inner < .26f && outer < .70f && cb.min.y > .90f && cb.max.y < 1.52f &&
                    clamp.transform.parent.name.IndexOf("s282a_suspension_", StringComparison.Ordinal) >= 0, "Spring hanger clamp " + cb);
                Check(SolidFault(clamp, car.transform) == null, "Spring hanger clamp solid " + SolidFault(clamp, car.transform));
            }
            var truckPivot = engine.Find("Rearranged truck pivot");
            // The rig fits running gear (and so the leading truck) only for 57.
            bool hasTruck = Get(runner, "frontTruck") != null;
            Mark("Pilot " + id + " leading truck " + hasTruck);
            Check((truckPivot != null) == hasTruck, "Truck pivot exactly with a four-wheel leading truck " + id);
            if (truckPivot != null)
            {
                var pb = UsedBounds(truckPivot.GetComponent<MeshFilter>().sharedMesh, truckPivot, car.transform);
                Check(pb.max.y < .92f && pb.min.y > .3f && Mathf.Abs(pb.center.x) < .01f, "Truck pivot bounds " + id + " " + pb);
                var pivotFilter = truckPivot.GetComponent<MeshFilter>();
                Check(SolidFault(pivotFilter, car.transform) == null, "Truck pivot solid " + id + " " + SolidFault(pivotFilter, car.transform));
            }
            var postRail = engine.Find("Rearranged pilot posts");
            var boxRail = split.Find("Rearranged smokebox rail");
            bool expectRails = railsShown && id != 57;
            Check((postRail != null) == expectRails && (boxRail != null) == expectRails, "Divided front rail " + id + " shown " + railsShown);
            if (expectRails)
            {
                var sourceRail = split.Find("s282a_handrail_f").gameObject;
                bool originalActive = sourceRail.activeSelf;
                foreach (bool visible in new[] { false, true, originalActive })
                {
                    sourceRail.SetActive(visible);
                    Call(type, "PosePilotInterior", runner);
                    Check(postRail.gameObject.activeSelf == visible && boxRail.gameObject.activeSelf == visible &&
                        sideRail.enabled == sideEnabled && rails.Keys.All(r => !r.enabled), "NoFrontRailing split visibility " + id + " " + visible);
                }
                var pb = UsedBounds(postRail.GetComponent<MeshFilter>().sharedMesh, postRail, car.transform);
                var rb = UsedBounds(boxRail.GetComponent<MeshFilter>().sharedMesh, boxRail, car.transform);
                Check(pb.max.y > 2.12f && pb.max.y < 2.14f && pb.min.y < 1.05f && pb.min.z > 10.9f, "Pilot posts " + pb);
                Check(rb.min.y > 2.55f && rb.max.y < 2.67f && rb.min.z > 9.85f && rb.max.z < 10.52f, "Smokebox rail " + rb);
            }
            if ((bool)Call("WheelArrangement", "UsesArticulatedGirder", id))
            {
                var bb = UsedBounds(box.GetComponent<MeshFilter>().sharedMesh, box, car.transform);
                // No leading truck: one centre riser with a wide plate (top 1.118); otherwise rail risers (1.093).
                float plateTop = (bool)Call("WheelArrangement", "UsesTrucklessGirder", id) ? 1.118f : 1.093f;
                Check(bb.max.y > plateTop - .001f && bb.max.y < plateTop + .001f, "Sole risers " + id + " " + bb);
            }
            var contacts = car.interior.GetComponentsInChildren<MeshCollider>(true).Where(c => c.name == "[Pilot contact]").ToArray();
            Check(contacts.Length == 2 && contacts.All(c => c.sharedMesh != null && c.sharedMesh.vertexCount > 100), "Pilot contact pair");
            float advance = id == 57 ? 2.03f : 0f;
            foreach (var c in contacts)
            {
                var b = UsedBounds(c.sharedMesh, c.transform, car.interior);
                Check(b.max.y < 1.30f && b.max.z > 12.2f + advance && b.min.y < .1f,
                    "Buffers and cowcatcher, no steps or uprights " + b);
                var fixedPart = c.transform.parent.parent.Find("MeshCollider");
                foreach (var part in new[] { c.transform, fixedPart })
                {
                    var mesh = part.GetComponent<MeshCollider>().sharedMesh;
                    var v = mesh.vertices;
                    var toCar = car.interior.worldToLocalMatrix * part.localToWorldMatrix;
                    // Fat Fellow's footplate stretch also reaches the headlight
                    // contacts above y3.31. Check the measured rail bands only.
                    var front = mesh.triangles.Select(i => toCar.MultiplyPoint3x4(v[i]))
                        .Where(p => p.z > 10.97f + advance).ToArray();
                    Check(!front.Any(p => p.y > 2.5f && p.y < 2.70f || p.y > 2.04f && p.y < 2.11f),
                        "No front rail contact on " + part.name);
                    if (id == 57 && part == fixedPart)
                        Check(front.Any(p => p.y > 3.3f), "Fixed headlight contact retained");
                }
            }
            var boxFilter = box.GetComponent<MeshFilter>();
            var support = saddle.GetComponent<MeshFilter>();
            var seat = UsedBounds(boxFilter.sharedMesh, box, car.transform);
            var sole = UsedBounds(support.sharedMesh, saddle, car.transform);
            Check(seat.max.y < sole.min.y, "Centre box vs saddle " + id + " " + seat.max.y + " >= " + sole.min.y);
            if ((bool)Call("WheelArrangement", "UsesArticulatedGirder", id))
            {
                // The fixed sole bar (girder foot, y < 1.135) lies over both riser wear plates (box tops above
                // 1.03) at rest, also on the Fat Fellow, whose girder and risers both go forward with its smokebox.
                Vector3[] Car(MeshFilter f) { var m = f.sharedMesh; var v = m.vertices; var w = car.transform.worldToLocalMatrix * f.transform.localToWorldMatrix; return m.triangles.Select(i => w.MultiplyPoint3x4(v[i])).ToArray(); }
                var plate = Car(support).Where(p => p.y < 1.135f).ToArray();
                var shoes = Car(boxFilter).Where(p => p.y > 1.03f).ToArray();
                // James, 15 Dec 2026: no see-through faces. Every welded island of the new support, and the riser
                // solids on the centre box, must enclose positive volume with the renderer's winding rule
                // (a mirrored transform reverses the culling).
                string Inside(MeshFilter f, bool risersOnly)
                {
                    var m = f.sharedMesh; var vs = m.vertices; var tr = m.triangles;
                    var w = car.transform.worldToLocalMatrix * f.transform.localToWorldMatrix;
                    float flip = w.determinant < 0f ? -1f : 1f;
                    Vector3Int Key(Vector3 q) => new Vector3Int(Mathf.RoundToInt(q.x * 2000f), Mathf.RoundToInt(q.y * 2000f), Mathf.RoundToInt(q.z * 2000f));
                    var parent = new Dictionary<Vector3Int, Vector3Int>();
                    Vector3Int Find(Vector3Int k) { while (parent[k] != k) { parent[k] = parent[parent[k]]; k = parent[k]; } return k; }
                    var pts = tr.Select(i => w.MultiplyPoint3x4(vs[i])).ToArray();
                    foreach (var q in pts) { var k = Key(q); if (!parent.ContainsKey(k)) parent[k] = k; }
                    for (int k = 0; k + 2 < pts.Length; k += 3)
                    {
                        var r = Find(Key(pts[k]));
                        for (int j = 1; j < 3; j++) { var o = Find(Key(pts[k + j])); if (o != r) parent[o] = r; }
                    }
                    var volume = new Dictionary<Vector3Int, float>(); var lo = new Dictionary<Vector3Int, Vector3>(); var hi = new Dictionary<Vector3Int, Vector3>();
                    for (int k = 0; k + 2 < pts.Length; k += 3)
                    {
                        var r = Find(Key(pts[k]));
                        volume[r] = (volume.TryGetValue(r, out var v0) ? v0 : 0f) + flip * Vector3.Dot(pts[k], Vector3.Cross(pts[k + 1], pts[k + 2])) / 6f;
                        for (int j = 0; j < 3; j++)
                        {
                            lo[r] = lo.ContainsKey(r) ? Vector3.Min(lo[r], pts[k + j]) : pts[k + j];
                            hi[r] = hi.ContainsKey(r) ? Vector3.Max(hi[r], pts[k + j]) : pts[k + j];
                        }
                    }
                    var bad = volume.Where(p => p.Value < 1e-7f && (!risersOnly || lo[p.Key].y > .9f && hi[p.Key].y < 1.13f && lo[p.Key].z > 10.3f && (Mathf.Abs(lo[p.Key].x + hi[p.Key].x) * .5f > .3f || hi[p.Key].y > 1.09f)))
                        .Select(p => "[" + lo[p.Key] + ".." + hi[p.Key] + " v" + p.Value + "]").ToArray();
                    return bad.Length == 0 ? null : string.Join(" ", bad.Take(4));
                }
                Check(Inside(support, false) == null, "Support faces outward " + id + " " + Inside(support, false));
                Check(SolidFault(support, car.transform) == null, "Support solid " + id + " " + SolidFault(support, car.transform));
                Check(Inside(boxFilter, true) == null, "Riser faces outward " + id + " " + Inside(boxFilter, true));
                bool single = (bool)Call("WheelArrangement", "UsesTrucklessGirder", id);
                if (single)
                {
                    // James, 15 Dec 2026: no leading truck - one centre leg (|x| <= .10) from a cradle under the
                    // smokebox nose to a foot riding a wide bearing block (|x| .60), no side legs.
                    // 16 Dec 2026: cradle, leg and foot are one casting, so the leg is checked end to end.
                    Check(plate.Length > 0 && shoes.Length > 0 && shoes.Min(p => p.z) <= plate.Min(p => p.z) + .001f && shoes.Max(p => p.z) >= plate.Max(p => p.z) &&
                        shoes.Max(p => Mathf.Abs(p.x)) >= plate.Max(p => Mathf.Abs(p.x)) + .33f && plate.Min(p => p.y) - shoes.Max(p => p.y) < .005f,
                        "Single support foot over the centre plate " + id);
                    var centre = Car(support).Where(p => Mathf.Abs(p.x) < .17f && p.y < 1.9f).ToArray();
                    Check(centre.Any(p => p.y < 1.13f) && centre.Any(p => p.y > 1.7f), "Single centre leg " + id);
                    Check(!Car(support).Any(p => Mathf.Abs(p.x) > .53f && Mathf.Abs(p.x) < .66f && p.y > 1.2f && p.y < 1.6f), "No side legs " + id);
                    Check(Car(support).Where(p => p.y > 1.12f).All(p => p.z < 10.62f), "No support over the nose " + id);
                }
                else
                {
                Check(plate.Length > 0 && shoes.Length > 0 && shoes.Min(p => p.z) < plate.Min(p => p.z) && shoes.Max(p => p.z) > plate.Max(p => p.z) &&
                    plate.Max(p => Mathf.Abs(p.x)) >= shoes.Max(p => Mathf.Abs(p.x)) && shoes.Min(p => p.x) < 0f && shoes.Max(p => p.x) > 0f &&
                    plate.Min(p => p.y) - shoes.Max(p => p.y) < .005f,
                    "Sole bar over the riser plates " + id + " plate z" + (plate.Length > 0 ? plate.Min(p => p.z) + ".." + plate.Max(p => p.z) : "-") +
                    " shoes z" + (shoes.Length > 0 ? shoes.Min(p => p.z) + ".." + shoes.Max(p => p.z) : "-"));
                // James, 15 Dec 2026: two legs (|x| .54..65) from the sole bar to the head beam replace the tines;
                // nothing of the support runs forward over the nose any more.
                // James, 15 Dec 2026: the legs lean in - a foot at |x| .48..67 on the bar, a head at |x| .28..46 in the cradle.
                var legs = Car(support).Where(p => p.y > 1.12f && p.y < 1.75f).ToArray();
                Check(new[] { -1f, 1f }.All(s => legs.Any(p => p.x * s > .6f && p.y < 1.20f) && legs.Any(p => p.x * s > .27f && p.x * s < .31f && p.y > 1.69f && p.y < 1.71f)),
                    "Front support legs " + id + " n" + legs.Length);
                Check(Car(support).Where(p => p.y > 1.12f).All(p => p.z < (float)Get(layout, "BodyAdvance") + 10.6f), "No support over the nose " + id);
                }
            }
            // Optional geometry export for offline air-line design (S282_AIR_EXPORT names a folder):
            // every drawn LOD0 body and pilot mesh near the compressors, in car metres, with the
            // production air lines applied (AirLineJoiner), and the front frame's curve poses.
            string airExport = Environment.GetEnvironmentVariable("S282_AIR_EXPORT");
            if (!string.IsNullOrEmpty(airExport)) ExportAirScene(car, id, (float)Get(layout, "BodyAdvance"), poses, airExport);
            var hangingRest = hanging.ToDictionary(h => h, h => h.position);
            var boxRailRest = boxRail != null ? boxRail.position : Vector3.zero;
            var postRest = postRail != null ? postRail.position : Vector3.zero;
            float worst = 0, sweep = 0;
            foreach (var (offset, turn) in poses)
            {
                frame.localPosition = offset + turn * pivot;
                frame.localRotation = turn;
                Call(type, "PosePilotInterior", runner);
                var target = offset + turn * reference;
                worst = Mathf.Max(worst, (target - pilot.TransformPoint(local)).magnitude);
                sweep = Mathf.Max(sweep, Mathf.Abs(target.x));
                foreach (var pair in rest)
                {
                    Near((pair.Key.position - (offset + turn * pair.Value)).magnitude, 0, "Pilot fitting " + pair.Key.name);
                    Near((pair.Key.forward - turn * directions[pair.Key]).magnitude, 0, "Rotation " + pair.Key.name);
                }
                foreach (var mount in new[] { chain, hose })
                {
                    var v = mount == chain ? chainLocal : hoseLocal;
                    Near((mount.localPosition - v).magnitude, 0, "Native mount local");
                    Near((car.interior.InverseTransformPoint(mount.position) - (offset + turn * v)).magnitude, 0, "Interior tracking");
                }
                foreach (var c in contacts)
                    Near((c.transform.TransformPoint(reference) - target).magnitude, 0, "Contact pose");
                Check(car.FrontCouplerAnchor.localPosition == anchor && saddle.position == fixedPoint, "Fixed anchor and support");
                Check(hanging.All(h => h.position == hangingRest[h]) && (boxRail == null || boxRail.position == boxRailRest), "Boiler fittings fixed");
                if (postRail != null)
                    Near((postRail.position - (offset + turn * postRest)).magnitude, 0, "Posts follow the engine");
            }
            Check(worst < .001f && sweep > .05f, "Deck tracks front frame");
            Call(owner.GetType(), "AssertCommitted", owner);
            // BeforeArrangement restores the physical recipe ahead of the visual
            // unwind. In particular the +2.55 m interior offset must stay cleared.
            if (id == 57) Call(owner.GetType(), "RestoreStock", owner);
            Call(type, "ReleaseArticulatedPilot", runner);
            if (id == 57) Near(chain.localPosition.z, chainLocal.z - 2.55f, "Stock chain after Fat Fellow");
            Check(rails.All(p => p.Key.enabled == p.Value), "Rail state restored");
            Check(hanging.All(h => !h.gameObject.activeSelf) && (postRail == null || !postRail.gameObject.activeSelf) &&
                (boxRail == null || !boxRail.gameObject.activeSelf) && (truckPivot == null || !truckPivot.gameObject.activeSelf) &&
                springClamps.All(c => c == null || !c.gameObject.activeSelf), "Divided fittings retired");
            Check(new[] { "s282a_steps_l", "s282a_steps_r" }.All(n => split.Find(n)?.GetComponent<MeshRenderer>().enabled == true), "Native steps shown again");
            Check(pilot.parent == split && buffers.parent == car.transform && chain.parent == car.interior &&
                hose.parent == car.interior && step.GetComponent<MeshFilter>().sharedMesh == original, "Restore parents and meshes");
            foreach (var pair in rest) Near((pair.Key.position - pair.Value).magnitude, 0, "Restored " + pair.Key.name);
            if (truckless) Call(type, "SuspendThreeCylinder", runner);
            Call("BodyLengthPresentation", "Suspend", car);
            Call(owner.GetType(), "RestoreStock", owner);
            Near(car.FrontCouplerAnchor.localPosition.z, 12.225f, "Stock front anchor");
            results.Add(new JObject { ["id"]=id, ["poses"]=poses.Count, ["maxSweepM"]=sweep, ["maxErrorM"]=worst,
                ["boxGapM"]=sole.min.y-seat.max.y, ["deckFrontM"]=nose.max.z });
            UnityEngine.Object.Destroy(car.interior.gameObject);
            UnityEngine.Object.Destroy(car.gameObject);
            yield return null;
        }
        Check(results.Count == 15, "All articulated layouts");
        File.WriteAllText(output, new JObject { ["passed"]=true, ["checks"]=checks, ["layouts"]=results }.ToString());
    }

    // Exhaust ball front per layout from the curve lab (AirLineJoiner decides the tandem pump on it).
    static float ExhaustFront(int id)
    {
        switch (id)
        {
            case 50: return 9.10f; case 31: return 9.49f; case 55: return 9.61f;
            case 32: case 38: case 40: case 47: return 9.66f;
            case 37: case 42: case 43: case 45: case 46: return 9.81f;
            case 41: case 52: return 9.86f;
            default: return float.PositiveInfinity;
        }
    }

    static void ExportAirScene(TrainCar car, int id, float advance, List<(Vector3, Quaternion)> poses, string folder)
    {
        object result = null;
        try
        {
            var args = new object[] { car, 0, true, advance, ExhaustFront(id), id };
            result = Call(T("AirLineJoiner"), "Apply", null, args);
            Mark("Air export " + id + " tubes " + args[1]);
        }
        catch (Exception ex) { Mark("Air export " + id + " apply failed " + ex.Message); }
        try
        {
            var parts = new JArray();
            var level = car.transform.Find("LocoS282A_Body/Static_LOD0");
            var filters = level.GetComponentsInChildren<MeshFilter>(true)
                .Concat(car.transform.Find("LocoS282A_Body/MovingParts_LOD0").GetComponentsInChildren<MeshFilter>(true))
                .Concat(car.transform.Find("LocoS282A_Body/Static_LOD1").GetComponentsInChildren<MeshFilter>(true).Where(m => m.name == "s282a_body"));
            foreach (var f in filters)
            {
                var r = f.GetComponent<MeshRenderer>();
                if (f.sharedMesh == null || r == null) continue;
                var m = f.sharedMesh;
                if (!m.isReadable) { Mark("Air export unreadable " + f.name); continue; }
                var w = car.transform.worldToLocalMatrix * f.transform.localToWorldMatrix;
                var v = m.vertices.Select(q => w.MultiplyPoint3x4(q)).ToArray();
                var keep = new List<int>();
                var tr = m.triangles;
                for (int k = 0; k + 2 < tr.Length; k += 3)
                {
                    var c = (v[tr[k]] + v[tr[k + 1]] + v[tr[k + 2]]) / 3f;
                    if (c.z > 5.5f + advance && c.z < 11.3f + advance && c.y > .5f && c.y < 2.5f && Mathf.Abs(c.x) < 1.15f)
                    { keep.Add(tr[k]); keep.Add(tr[k + 1]); keep.Add(tr[k + 2]); }
                }
                if (keep.Count == 0) continue;
                var used = keep.Distinct().ToList();
                var index = used.Select((i, n) => (i, n)).ToDictionary(t => t.i, t => t.n);
                string path = f.name; for (var t = f.transform.parent; t != null && t != car.transform; t = t.parent) path = t.name + "/" + path;
                // Texture channel 0 and the material's main texture, to check where new faces sit in the atlas.
                var uv = new List<Vector2>(); m.GetUVs(0, uv);
                var tex = r.sharedMaterial != null && r.sharedMaterial.mainTexture != null ? r.sharedMaterial.mainTexture.name : "";
                parts.Add(new JObject { ["name"] = path, ["shown"] = r.enabled && f.gameObject.activeInHierarchy, ["tex"] = tex,
                    ["v"] = new JArray(used.SelectMany(i => new[] { Math.Round(v[i].x, 4), Math.Round(v[i].y, 4), Math.Round(v[i].z, 4) })),
                    ["uv"] = new JArray(uv.Count == v.Length ? used.SelectMany(i => new[] { Math.Round(uv[i].x, 5), Math.Round(uv[i].y, 5) }) : Enumerable.Empty<double>()),
                    ["t"] = new JArray(keep.Select(i => index[i])) });
            }
            var poseArray = new JArray(poses.Select(p => new JArray(p.Item1.x, p.Item1.y, p.Item1.z, p.Item2.x, p.Item2.y, p.Item2.z, p.Item2.w)));
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "air-" + id + ".json"), new JObject { ["id"] = id, ["advance"] = advance, ["parts"] = parts, ["poses"] = poseArray }.ToString(Newtonsoft.Json.Formatting.None));
        }
        catch (Exception ex) { Mark("Air export " + id + " write failed " + ex.Message); }
        finally { if (result != null) Call(result.GetType(), "Restore", result); }
    }
}
