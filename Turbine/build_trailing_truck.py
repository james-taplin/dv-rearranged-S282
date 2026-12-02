"""Author the rear three-axle truck around locally available S282 parts."""

import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))
from build_leading_truck import (block, blender_point, checked_mesh_points, collection,
                                 extrusion, fit_native, marker, material, preview, revolved)


RADIUS = 0.44
AXLES = (1.30, 0.0, -1.30)
PIVOT_Z = -0.68
SEAT_SHIFT = 0.383
TRAVEL = 0.05
DRIVER_BACK = 1.0
BODY_DELTA = 2.4
CAB_BOTTOM = 1.252
ASH_PAN_TARGET = 1.15
BUILD = ROOT.parent / 'build' / 'turbine-trailing-truck'


def structure(group, guides, cast, steel):
    profile = [(0.61, -1.56), (0.568, -1.44), (0.568, -1.13), (0.66, -0.94),
               (0.72, -0.45), (0.568, -0.19), (0.568, 0.19), (0.72, 0.45),
               (0.66, 0.94), (0.568, 1.13), (0.568, 1.44), (0.61, 1.56),
               (0.76, 1.56), (0.868, 1.25), (0.90, 0.47), (0.935, 0.22),
               (0.935, -0.22), (0.90, -0.47), (0.868, -1.25), (0.76, -1.56)]
    for side, label in ((-1, 'Left'), (1, 'Right')):
        lateral = tuple(sorted((side * 0.887, side * 1.143)))
        extrusion(f'{label} deep side frame', profile, *lateral, cast, group, 0.024)
        block(f'{label} bolster riser', lateral, (0.89, 1.034), (-0.26, 0.26), cast, group)
    block('Raised pivot bolster', (-1.095, 1.095), (0.980, 1.042), (-0.255, 0.255), cast, group, 0.023)
    for z, label in ((0.65, 'Forward'), (-0.65, 'Rear')):
        block(f'{label} transverse frame tie', (-1.078, 1.078), (0.656, 0.79),
              (z - 0.063, z + 0.063), cast, group)

    marker(guides, 'Native trailing bogie pivot datum', (0, 0, 0), PIVOT_Z)
    marker(guides, 'Bolster bearing face', (0, 1.075, 0), PIVOT_Z)
    for index, z in enumerate(AXLES, 1):
        axle = marker(guides, f'Native wheelset {index} datum', (0, RADIUS, z), PIVOT_Z)
        shaft = revolved(f'Wheelset {index} journal shaft', (0, 0, 0), 0,
                         [(-0.998, 0.065), (-0.966, 0.085), (-0.782, 0.085), (-0.742, 0.073),
                          (0.742, 0.073), (0.782, 0.085), (0.966, 0.085), (0.998, 0.065)],
                         steel, group, sides=24)
        shaft.parent = axle
        for side, label in ((-1, 'left'), (1, 'right')):
            brake_z = z + 0.438
            block(f'Wheelset {index} {label} brake hanger', tuple(sorted((side * 0.844, side * 0.946))),
                  (0.272, 0.73), (brake_z - 0.023, brake_z + 0.023), cast, group)
            block(f'Wheelset {index} {label} shoe pin', tuple(sorted((side * 0.782, side * 0.849))),
                  (0.262, 0.286), (brake_z - 0.009, brake_z + 0.009), steel, group, 0.004)


def measure(group, fitted, flange):
    points, triangles = checked_mesh_points(group, fitted)
    sin_yaw = math.sin(math.radians(6))
    front = PIVOT_Z + max(z + abs(x) * sin_yaw for x, _, z in points)
    rear = PIVOT_Z + min(z - abs(x) * sin_yaw for x, _, z in points)
    swept_top = max(y for _, y, _ in points) + TRAVEL
    cab_gap = CAB_BOTTOM - swept_top
    pan_gap = ASH_PAN_TARGET - swept_top
    driver_gap = 3.1960 - DRIVER_BACK - 0.75858 - front
    coupling_gap = rear - (-1.335 - BODY_DELTA)
    assert 0.469 < flange < 0.475
    assert 0.980 - (RADIUS + flange + TRAVEL) > 0.015
    assert min(cab_gap, pan_gap, driver_gap, coupling_gap) > 0
    print(f'{len(group.objects)} closed authored parts, {triangles} authored triangles, '
          f'{len(fitted.objects)} reused meshes. Flange radius {flange:.4f} m.')
    print(f'Conservative ±6° yaw: Z {rear:.3f} to {front:.3f} m, '
          f'last driver margin {driver_gap:.3f} m, rear coupling-plane margin {coupling_gap:.3f} m.')
    print(f'At +{TRAVEL:.2f} m vertical travel: swept top {swept_top:.3f} m, '
          f'cab margin {cab_gap:.3f} m, proposed ashpan margin {pan_gap:.3f} m.')


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = 'METRIC'
    scene['S282 car-space origin z (m)'] = PIVOT_Z
    scene['Reuse'] = 'Native S282 trailing spoked wheels and brake shoes, S282B axleboxes, springs and pivot ring'
    group = collection('Authored three-axle trailing structure')
    guides = collection('Native mounting and axle datums')
    cast = material('Painted cast steel', (0.071, 0.087, 0.091), 0.4, 0.41)
    steel = material('Dark machined steel', (0.124, 0.139, 0.146), 0.60, 0.36)
    structure(group, guides, cast, steel)
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == 'VIEW_3D':
                space = area.spaces.active
                space.region_3d.view_location = blender_point((0, 0.5, 0))
                space.region_3d.view_distance = 4.65
                space.region_3d.view_rotation = Vector((-3.1, 5.3, -2.17)).to_track_quat('-Z', 'Y')
                space.overlay.show_floor = False
    bpy.context.preferences.filepaths.save_version = 0
    output = ROOT / 'models' / 's282_turbine_trailing_truck.blend'
    bpy.ops.wm.save_as_mainfile(filepath=str(output), compress=True)
    if '--fit' not in sys.argv:
        return
    native = Path(sys.argv[sys.argv.index('--fit') + 1]).resolve()
    wheels = material('Native wheel and tread preview', (0.16, 0.176, 0.181), 0.7, 0.36)
    for lod in (0, 1):
        fitted = collection(f'Local native S282 fit LOD{lod}')
        flange = fit_native(fitted, guides, native, lod, cast, wheels, steel, axles=AXLES, radius=RADIUS,
                            wheel_name='s282_wheels_rear', native_radius=0.575, seat_shift=SEAT_SHIFT,
                            spring_shift=0.319)
        measure(group, fitted, flange)
        if lod == 0:
            preview(BUILD / 'trailing-truck.png', scale=4.55)
            bpy.ops.wm.save_as_mainfile(filepath=str(BUILD / 'trailing-truck-native-fit.blend'), compress=True)
        for obj in list(fitted.objects):
            bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.collections.remove(fitted)


if __name__ == '__main__':
    main()
