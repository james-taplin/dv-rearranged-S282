"""Prepare private authoring inputs from the installed S282 and S2 trial mesh."""

import argparse
import json
import struct
from pathlib import Path

import numpy as np
import UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler

EXTENSION = 1.23
# Stretch a clear deck strip ahead of the stock hatch (Z -6.70..-6.06)
# and behind the coal load (ends at Z -4.92).
SLICE_REAR = -5.85
SLICE_FRONT = -5.25
TRUCKS = (-1.76, -7.44)
PITCH = 1.30
RADIUS = .44
SHORTENING = 2.01
SHORT_CUT = (-3.18, -1.17)
SHORT_RADIUS = .45
BOGIE_MATERIAL = 398


def xyz(value):
    return np.array((value.x, value.y, value.z))


def matrix(transform):
    x, y, z, w = (getattr(transform.m_LocalRotation, k) for k in 'xyzw')
    rotation = np.array([
        (1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)),
        (2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)),
        (2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)),
    ])
    result = np.eye(4)
    result[:3, :3] = rotation @ np.diag(xyz(transform.m_LocalScale))
    result[:3, 3] = xyz(transform.m_LocalPosition)
    return result


def parts(transform, parent, path=''):
    name = transform.m_GameObject.read().m_Name
    here = parent @ matrix(transform)
    yield path, transform, here
    for child in transform.m_Children:
        child = child.read()
        yield from parts(child, here, path + '/' + child.m_GameObject.read().m_Name)


def component(transform, kind):
    return next((p.component.deref() for p in transform.m_GameObject.read().m_Component
                 if p.component.deref().type.name == kind), None)


def clip(poly, plane, direction):
    result = []
    for a, b in zip(poly, poly[1:] + poly[:1]):
        da, db = (a[2] - plane) * direction, (b[2] - plane) * direction
        if da >= 0:
            result.append(a)
        if (da < 0 < db) or (db < 0 < da):
            v = a + (b-a) * (da / (da-db))
            v[2] = plane
            result.append(v)
    return result


def splice(vertices, sections, shortened):
    # Interpolate all vertex attributes at the cuts to keep the stock UVs.
    new_vertices, new_sections = [], []
    slope = 1 + EXTENSION / (SLICE_FRONT - SLICE_REAR)
    for triangles in sections:
        indices = []
        for triangle in triangles:
            original = list(vertices[list(triangle)])
            if shortened:
                rear = clip(original, SHORT_CUT[0], -1)
                forward = clip(original, SHORT_CUT[1], 1)
                pieces = ((forward, 0), (rear, -SHORTENING))
            else:
                forward = clip(original, SLICE_FRONT, 1)
                rear = clip(original, SLICE_REAR, -1)
                strip = clip(clip(original, SLICE_REAR, 1), SLICE_FRONT, -1)
                # Clip can return references to original vertices.
                strip = [v.copy() for v in strip]
                for v in strip:
                    v[2] = SLICE_FRONT + (v[2] - SLICE_FRONT) * slope
                    v[5] /= slope
                pieces = ((forward, 0), (rear, EXTENSION), (strip, 0))
            for polygon, shift in pieces:
                for j in range(1, len(polygon)-1):
                    tri = np.array((polygon[0], polygon[j], polygon[j+1]))
                    if np.linalg.norm(np.cross(tri[1,:3]-tri[0,:3], tri[2,:3]-tri[0,:3])) < 1e-10:
                        continue
                    tri[:, 2] -= shift
                    indices.extend(range(len(new_vertices), len(new_vertices)+3))
                    new_vertices.extend(tri)
        new_sections.append(indices)
    return np.array(new_vertices), new_sections


def native_mesh(mesh, pose, operation, shortened=False):
    handler = MeshHandler(mesh)
    handler.process()
    pos = np.array(handler.m_Vertices)[:, :3] @ pose[:3, :3].T + pose[:3, 3]
    normals = np.array(handler.m_Normals)[:, :3] @ np.linalg.inv(pose[:3, :3]) if handler.m_Normals else np.zeros_like(pos)
    uv = np.array(handler.m_UV0)[:, :2] if handler.m_UV0 else np.zeros((len(pos), 2))
    vertices = np.column_stack((pos, normals, uv))
    sections = handler.get_triangles()
    if operation == 'tank':
        return splice(vertices, sections, shortened)
    if operation == 'rear':
        vertices[:, 2] += SHORTENING if shortened else -EXTENSION
    return vertices, [np.array(triangles).reshape(-1) for triangles in sections]


def write_mesh(path, vertices, sections):
    assert len(vertices) >= 3 and all(len(s) % 3 == 0 for s in sections)
    with path.open('wb') as stream:
        stream.write(struct.pack('<ii', len(vertices), len(sections)))
        stream.write(np.asarray(vertices, dtype='<f4').tobytes())
        for section in sections:
            stream.write(struct.pack('<i', len(section)))
            stream.write(np.asarray(section, dtype='<i4').tobytes())


def bogie_uv(vertices, sections, radius=None):
    # The custom frames have no source UVs. Project each face into the
    # stock bogie atlas's painted beam strip. Wheel faces use its large
    # wheel disc and the rolling surfaces use the stock steel strip.
    triangles = vertices[np.asarray(sections[0]).reshape(-1, 3)].copy()
    points = triangles[:, :, :3]
    normals = np.abs(np.cross(points[:, 1] - points[:, 0], points[:, 2] - points[:, 0]))
    side = (normals[:, 0] >= normals[:, 2])[:, None]
    horizontal = np.where(side, points[:, :, 2], points[:, :, 0])
    uv = triangles[:, :, 6:8]
    if radius is None:
        top = (normals[:, 1] > np.maximum(normals[:, 0], normals[:, 2]))[:, None]
        vertical = np.where(top, .5 + points[:, :, 0] * .4, points[:, :, 1])
        uv[:, :, 0] = .42 + .11 * np.clip(horizontal, -2.5, 2.5)
        uv[:, :, 1] = .148 + .020 * np.clip(vertical, 0, 1)
    else:
        wheel_face = (normals[:, 0] >= np.maximum(normals[:, 1], normals[:, 2]))[:, None]
        uv[:, :, 0] = np.where(wheel_face, .785 + .123 * points[:, :, 2] / radius,
                               .48 + .28 * points[:, :, 0])
        uv[:, :, 1] = np.where(wheel_face, .826 + .123 * points[:, :, 1] / radius,
                               .642 + .008 * horizontal / radius)
    result = triangles.reshape(-1, 8)
    return result, [np.arange(len(result))]


def truck_batches(path):
    with path.open('rb') as stream:
        magic, count = struct.unpack('<ii', stream.read(8))
        assert magic == 0x32543253
        for _ in range(count):
            owner, lod, painted, r, g, b, size, indices = struct.unpack('<iiifffii', stream.read(32))
            pos = np.frombuffer(stream.read(size * 12), '<f4').reshape(-1, 3)
            faces = np.frombuffer(stream.read(indices * 4), '<i4')
            if owner == 2:
                yield lod, (r, g, b), np.column_stack((pos, np.zeros((size, 5)))), faces
        assert not stream.read(1)


def single_axle_hangers():
    """Outside axleboxes, pedestals and laminated springs in axle space."""
    vertices, faces = [], []

    def block(x, y, z):
        corners = [(a, b, c, 0, 0, 0, 0, 0) for c in z for b in y for a in x]
        for face in ((0, 2, 3, 1), (4, 5, 7, 6), (0, 1, 5, 4),
                     (2, 6, 7, 3), (0, 4, 6, 2), (1, 3, 7, 5)):
            base = len(vertices)
            vertices.extend(corners[i] for i in face)
            faces.extend(base + i for i in (0, 1, 2, 0, 2, 3))

    for side in (-1, 1):
        def lateral(a, b):
            return tuple(sorted((side*a, side*b)))

        block(lateral(.82, 1.07), (.345, .575), (-.145, .145))
        block(lateral(1.07, 1.10), (.37, .55), (-.11, .11))
        for z in ((-.27, -.16), (.16, .27)):
            block(lateral(.88, 1.06), (.335, .95), z)
        block(lateral(.86, 1.15), (.91, .97), (-.39, .39))
        block(lateral(.90, 1.05), (.575, .625), (-.13, .13))
        for layer in range(4):
            half = .17 + .055*layer
            y = .625 + .028*layer
            block(lateral(.89, 1.075), (y, y+.027), (-half, half))
    return np.array(vertices), np.array(faces)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('resources', type=Path)
    parser.add_argument('trial', type=Path, nargs='?')
    parser.add_argument('output', type=Path)
    parser.add_argument('--shortened', action='store_true')
    args = parser.parse_args()
    if (args.trial is None) != args.shortened:
        parser.error('Supply the turbine trial mesh for the extended tender only.')
    extension = -SHORTENING if args.shortened else EXTENSION
    out = args.output
    out.mkdir(parents=True, exist_ok=True)
    source = next(iter(UnityPy.load(str(args.resources)).files.values()))
    stock = next(o.read() for o in source.objects.values()
                 if o.type.name == 'GameObject' and o.read().m_Name == 'LocoS282B')
    root = next(p.component.read() for p in stock.m_Component if p.component.deref().type.name == 'Transform')
    tree = {path: (t, pose) for path, t, pose in parts(root, np.linalg.inv(matrix(root)))}
    meshes, materials = [], {}

    def add_material(pointer):
        if pointer.m_PathID in materials:
            return
        record = dict(id=pointer.m_PathID)
        for key, tex in pointer.read().m_SavedProperties.m_TexEnvs:
            if key in ('_MainTex', '_MetallicGlossMap') and tex.m_Texture.m_PathID:
                texture = tex.m_Texture.read()
                file = f'{texture.m_Name}.png'
                texture.image.save(out / file)
                record['main' if key == '_MainTex' else 'metal'] = file
        materials[pointer.m_PathID] = record

    def save(vertices, sections, name, group, lod, ids):
        file = f'part-{len(meshes)}.bin'
        write_mesh(out / file, vertices, sections)
        meshes.append(dict(file=file, name=name, group=group, lod=lod, materials=ids))

    for path, (t, pose) in tree.items():
        body = path.startswith('/LocoS282B_Body/LOD')
        lamp = path.endswith('/ext headlights_glass_R')
        buffer = path in ('/[buffers]/Buffer_RL', '/[buffers]/Buffer_RR')
        chain = path.startswith('/[buffers]/BuffersAndChainRig/ChainCoupler/')
        if not body and not lamp and not buffer and not chain:
            continue
        filt = component(t, 'MeshFilter')
        if not filt:
            continue
        mesh = filt.read().m_Mesh.read()
        name = mesh.m_Name
        lod = int(path.split('/')[2][-1]) if body else -1
        operation = 'tank' if body and name.split('_LOD')[0] == 's282_tender' else 'rear' if lamp or buffer or chain or 'buffer_stems' in name else None
        if body and lod >= 2:  # These native shells combine the rear hardware with the tank.
            operation = 'tank'
        vertices, sections = native_mesh(mesh, pose, operation, args.shortened)
        renderer = component(t, 'MeshRenderer').read()
        ids = [p.m_PathID for p in renderer.m_Materials]
        group = 'buffer' if buffer and args.shortened else 'preview' if buffer or chain else 'body'
        save(vertices, sections, t.m_GameObject.read().m_Name if group == 'buffer' else name, group, lod, ids)
        for pointer in renderer.m_Materials:
            add_material(pointer)

    collision_boxes = []
    for kind in ('collision', 'walkable', 'items', 'camera dampening'):
        prefix = '/[colliders]/[' + kind + ']/'
        for path, (t, pose) in tree.items():
            if not path.startswith(prefix):
                continue
            # Stock B99 uses the player and item meshes. Its retired boxes
            # must stay retired, and ladder triggers are not solid walkable
            # surfaces when exported without their native ladder controller.
            if path[len(prefix):].startswith(('[old]/', 'Ladders/')):
                continue
            filt = component(t, 'MeshCollider')
            if filt:
                mesh = filt.read().m_Mesh.read()
                vertices, sections = native_mesh(mesh, pose, 'tank', args.shortened)
                save(vertices, sections, kind, 'contact', 0, [])
            box = component(t, 'BoxCollider')
            if box:
                obj = box.read()
                center = pose[:3, :3] @ xyz(obj.m_Center) + pose[:3, 3]
                size = np.abs(pose[:3, :3]) @ xyz(obj.m_Size)
                center[2] -= extension / 2
                size[2] += extension
                collision_boxes.append(dict(name=kind, center=center.tolist(), size=size.tolist()))

    stock_bogie = tree['/BogieF/bogie_car/bogie2/bogie2_LOD0'][0]
    bogie_material, = component(stock_bogie, 'MeshRenderer').read().m_Materials
    assert bogie_material.m_PathID == BOGIE_MATERIAL and bogie_material.read().m_Name == 'bogie2'
    add_material(bogie_material)
    if args.shortened:
        vertices, faces = single_axle_hangers()
        vertices, sections = bogie_uv(vertices, [faces])
        save(vertices, sections, 'Single axle suspension', 'truck', -1, [BOGIE_MATERIAL])
    else:
        for lod, _, vertices, faces in truck_batches(args.trial):
            vertices, sections = bogie_uv(vertices, [faces])
            save(vertices, sections, 'Turbine trailing truck frame', 'truck', lod, [BOGIE_MATERIAL])
    radius = SHORT_RADIUS if args.shortened else RADIUS
    for lod, ident in enumerate((5080, 3415)):
        mesh = source.objects[ident].read()
        scale = np.diag((1, radius/.575, radius/.575, 1))
        vertices, sections = native_mesh(mesh, scale, None)
        vertices, sections = bogie_uv(vertices, sections, radius)
        save(vertices, sections, mesh.m_Name, 'wheel', lod, [BOGIE_MATERIAL])

    def anchor(path):
        return tree[path][1][:3, 3].tolist()

    controls = next(o.read() for o in source.objects.values() if o.type.name == 'GameObject'
                    and o.read().m_Name == 'LocoS282B_ExternalInteractables')
    control_root = next(p.component.read() for p in controls.m_Component
                        if p.component.deref().type.name == 'Transform')
    control_children = {c.read().m_GameObject.read().m_Name: c.read() for c in control_root.m_Children}
    external = {path: (t, pose) for path, t, pose in parts(control_root, np.linalg.inv(matrix(control_root)))}
    hatch_path = '/TenderShaft/C_TenderShaft'
    hatch_transform, hatch_pose = external[hatch_path]
    water_path = '/Coal&Water/I_TenderWater/tender_water_scaler'
    _, water_pose = external[water_path]
    water_origin = water_pose[:3, 3].copy()
    water_origin[2] -= extension

    def external_mesh(path, name, group, pose, lod=0):
        transform = external[path][0]
        mesh = component(transform, 'MeshFilter').read().m_Mesh.read()
        vertices, sections = native_mesh(mesh, pose, None)
        materials = component(transform, 'MeshRenderer').read().m_Materials
        save(vertices, sections, name, group, lod, [p.m_PathID for p in materials])
        for p in materials:
            add_material(p)

    for stage in range(1, 6):
        path = f'/Coal&Water/I_TenderCoal/coal{stage}'
        pose = external[path][1].copy()
        if args.shortened:
            # Contract the native five pile meshes between the unchanged
            # shovel end and the shortened rear of the bunker.
            face, rear = -.455, -4.9183
            ratio = 1 - SHORTENING / (face - rear)
            fit = np.diag((1, 1, ratio, 1))
            fit[2, 3] = face * (1 - ratio)
            pose = fit @ pose
        external_mesh(path, f'coal{stage}', 'coal', pose, stage)

    # The donor scaler is collapsed at rest. Export the actual water mesh
    # in scaler space and let the native indicator control its Y scale.
    water_model = external[water_path + '/tender_water'][0]
    water_fit = matrix(water_model)
    if not args.shortened:
        water_fit[2, 2] *= (2.55 + EXTENSION) / 2.55
        water_origin[2] += EXTENSION / 2
    external_mesh(water_path + '/tender_water', 'tender_water', 'water', water_fit)
    for lod, path in enumerate((hatch_path + '/model', hatch_path + '/model/s282_tender_shaft_LOD1')):
        external_mesh(path, 'Water hatch LOD' + str(lod), 'hatch', np.linalg.inv(hatch_pose) @ external[path][1], lod)

    def box_pose(path):
        transform = external[path][0]
        box = component(transform, 'BoxCollider').read()
        return dict(name=path.rsplit('/', 1)[1], position=xyz(transform.m_LocalPosition).tolist(),
                    rotation=[getattr(transform.m_LocalRotation, axis) for axis in 'xyzw'],
                    center=xyz(box.m_Center).tolist(), size=xyz(box.m_Size).tolist())

    hatch_position = hatch_pose[:3, 3].copy()
    hatch_position[2] -= extension

    # Both cuts leave the cab-facing coal opening intact. Keep the stock
    # trigger at that opening, including its tilted collider and local offset.
    shovel_path = '/Coal&Water/coal pile trigger'
    shovel_trigger = box_pose(shovel_path)
    shovel_pose = external[shovel_path][1]
    shovel_center = shovel_pose @ np.r_[shovel_trigger['center'], 1]
    shovel_rear = shovel_center[2] - np.abs(shovel_pose[2, :3]) @ (np.array(shovel_trigger['size']) / 2)
    if shovel_rear < (SHORT_CUT[1] if args.shortened else SLICE_FRONT):
        raise ValueError('The shovel trigger overlaps the tender body cut')
    shovel_trigger['position'] = shovel_pose[:3, 3].tolist()

    def control_pose(name):
        transform = control_children[name]
        position = xyz(transform.m_LocalPosition)
        if position[2] < (SHORT_CUT[0] if args.shortened else SLICE_REAR):
            position[2] -= extension
        return dict(position=position.tolist(),
                    rotation=[getattr(transform.m_LocalRotation, axis) for axis in 'xyzw'])

    anchors = {p: anchor(p) for p in ('/[coupler front]', '/[coupler rear]', '/[buffers]',
                                     '/LocoS282B_Headlights/RearSide/LightHigh', '/BogieF', '/BogieR')}
    front_truck, rear_truck = (-1.05, -4.95) if args.shortened else TRUCKS
    (out / 'geometry.json').write_text(json.dumps(dict(
        shortened=args.shortened, front=anchors['/[coupler front]'][2],
        rear=anchors['/[coupler rear]'][2]-extension, frontTruck=front_truck, rearTruck=rear_truck,
        radius=radius, pitch=0 if args.shortened else PITCH, meshes=meshes, materials=list(materials.values()),
        lamp=list(np.array(anchors['/LocoS282B_Headlights/RearSide/LightHigh'])-[0,0,extension]),
        handbrake=control_pose('HandbrakeEU3-TenderOverride'),
        brakeRelease=control_pose('BrakeCylinderRelease'),
        leftBufferAnchor=xyz(tree['/[buffers]/BuffersAndChainRig/buffer anchor left'][0].m_LocalPosition).tolist(),
        rightBufferAnchor=xyz(tree['/[buffers]/BuffersAndChainRig/buffer anchor right'][0].m_LocalPosition).tolist(),
        waterTarget=-6.384 - extension, waterOrigin=water_origin.tolist(),
        hatchPosition=hatch_position.tolist(),
        hatchRotation=[getattr(hatch_transform.m_LocalRotation, axis) for axis in 'xyzw'],
        hatchBoxes=[box_pose(path) for path in external if path.startswith(hatch_path + '/colliders/')
                    and component(external[path][0], 'BoxCollider')],
        hatchBlocker=box_pose(hatch_path + '/WaterRefillBlocker'),
        shovelTrigger=shovel_trigger,
        collisionBoxes=collision_boxes,
    ), indent=2))
    print(anchors)
    print(f'{len(meshes)} meshes, {len(materials)} materials')


if __name__ == '__main__':
    main()
