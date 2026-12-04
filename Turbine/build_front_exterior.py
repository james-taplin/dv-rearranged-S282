"""Author the S282 turbine nose around its existing door, pilot beam and steps."""

import sys
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))
from build_drive import blender_point, block, collection, extrusion, material, mesh, revolved
from build_front_saddle import verify_meshes
from build_steam_route import rounded, tube

GROUP = 'Original turbine front exterior'


def make(group, paint, metal, screen, enamel):
    def box(name, x, y, z, finish=paint, edge=.008):
        return block(name, x, y, z, finish, group, edge)

    # Grow the service chest upward and forward from its rear lower edge.
    # Keep the grille width between the native grab rails.
    def chest_y(y):
        return 1.235 + (y - 1.235) * 1.30

    def chest_z(z):
        return 10.968 + (z - 10.968) * 1.19

    def chest_panel(name, x, y, z, finish=paint, edge=.008):
        return box(name, x, tuple(map(chest_y, y)), tuple(map(chest_z, z)), finish, edge)

    chest_panel('Grille housing back', (-.704, .704), (1.236, 1.656), (10.968, 11.359), edge=.046)
    chest_panel('Recessed grille backing', (-.599, .599), (1.289, 1.605), (11.34, 11.367), screen)
    for label, side in (('Left', -1), ('Right', 1)):
        across = lambda inside, outside: tuple(sorted((side*inside, side*outside)))
        chest_panel(label + ' grille jamb', across(.593, .707), (1.236, 1.657), (11.326, 11.438), edge=.026)
        # The sole sits into the native deck at Y 1.0387, forward of its rear cut-out.
        foot = [(1.032, 11.121), (1.032, 11.412), (1.066, 11.412), (1.066, 11.385),
                (1.263, 11.346), (1.263, 11.151), (1.066, 11.141), (1.066, 11.121)]
        extrusion(label + ' chest foot', foot, *across(.36, .63), paint, group, .010)
        for y in (1.286, 1.606):
            revolved(label + f' grille fastener {y:.2f}', (side*.632, chest_y(y), chest_z(11.431)), 2,
                     [(0, .015), (.013, .015), (.018, .011)], metal, group, sides=8)

        # Use the native step centres and heights so the footholds continue
        # to match their existing contacts. Angle the plate stringers forward.
        profile = [(1.037, 10.794), (1.037, 10.861), (2.192, 10.441), (2.192, 10.366)]
        for name, width in (('inner', across(.845, .874)), ('outer', across(1.136, 1.165))):
            extrusion(f'{label} {name} stair stringer', profile, *width, paint, group, .006)
        for i, (top, z) in enumerate(((1.322, 10.699), (1.600, 10.612), (1.910, 10.516)), 1):
            box(f'{label} step {i}', across(.865, 1.144), (top-.025, top),
                (z-.068, z+.068), metal, .006)
        hand = [(side*1.076, 2.164, 10.390), (side*1.135, 2.267, 10.426),
                (side*1.135, 2.360, 10.491), (side*1.135, 1.463, 10.818),
                (side*1.135, 1.389, 10.811), (side*1.135, 1.359, 10.749)]
        tube(label + ' stair grab iron', rounded([Vector(p) for p in hand], .037), .014, .006,
             group, metal, sides=12)

        # Fold each pilot wing forward toward the centre. Leave the central
        # drawhook and both hose paths open and keep the native buffer seats.
        profile = [(.438, .269), (.986, .301), (1.105, .457), (1.112, .742), (.438, .753)]
        outline = [(side*x, y, 11.803 - .38*(x-.438) - .218*(y-.269)) for x, y in profile]
        n = len(outline)
        mesh(label + ' folded pilot wing', outline + [(x, y, z-.032) for x, y, z in outline],
             [tuple(range(n)), tuple(range(n, 2*n))] +
             [(i, (i+1)%n, (i+1)%n+n, i+n) for i in range(n)], paint, group)
        box(label + ' pilot wing mounting cleat', across(.60, .79), (.711, .884),
            (11.358, 11.498), edge=.013)

    extrusion('Lower pilot bridge beneath the drawhook',
              [(.267, 11.803), (.438, 11.766), (.435, 11.727), (.270, 11.765)],
              -.449, .449, paint, group, .008)

    for name, y in (('Grille lower frame', (1.235, 1.285)), ('Grille upper frame', (1.607, 1.665))):
        chest_panel(name, (-.706, .706), y, (11.325, 11.439), edge=.021)
    for index in range(8):
        y = 1.303 + index*.040
        profile = [(y, 11.365), (y+.009, 11.393), (y+.019, 11.389), (y+.012, 11.365)]
        extrusion(f'Grille louvre {index+1}', [(chest_y(y), chest_z(z)) for y, z in profile],
                  -.597, .597, metal, group, .002)

    # Fit a blank conversion plate to the donor door. The locomotive's
    # existing side plates still carry the live in-game identity.
    revolved('Smokebox plate mount', (0, 2.598, 10.777), 2,
             [(0, .180), (.018, .180), (.026, .171)], paint, group, sides=48)
    revolved('Smokebox plate rim', (0, 2.598, 10.799), 2,
             [(0, .161), (.012, .161), (.017, .155)], metal, group, sides=48)
    revolved('Smokebox plate face', (0, 2.598, 10.814), 2,
             [(0, .145), (.007, .145), (.010, .140)], enamel, group, sides=48)
    for side in (-1, 1):
        revolved(f'Plate pin {side:+}', (side*.128, 2.598, 10.821), 2,
                 [(0, .010), (.008, .010), (.012, .008)], metal, group, sides=8)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    group = collection(GROUP)
    paint = material('S282 frame preview steel', (.074, .088, .096), .55, .38)
    metal = material('Dark machined steel', (.135, .149, .158), .67, .38)
    screen = material('Black oxide screen', (.020, .025, .029), .25, .72)
    enamel = material('Smokebox black enamel', (.033, .040, .047), .24, .38)
    make(group, paint, metal, screen, enamel)
    verify_meshes(group)
    bpy.context.scene.unit_settings.system = 'METRIC'
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == 'VIEW_3D':
                view = area.spaces.active.region_3d
                view.view_location = blender_point((0, 1.45, 11.01))
                view.view_rotation = Vector((-3.5, 5.6, -2)).to_track_quat('-Z', 'Y')
                view.view_distance = 4.6
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / 'models/s282_turbine_front_exterior.blend'), compress=True)


if __name__ == '__main__':
    main()
