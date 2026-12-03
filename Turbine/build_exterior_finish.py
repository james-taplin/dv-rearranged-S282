"""Finish the raised ashpan and fit a low hood over the existing four outlets."""

import sys
from pathlib import Path

import bpy

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))
from build_drive import block, collection, extrusion, material, revolved
from build_front_saddle import verify_meshes

ASHPAN = 'Ashpan access and seams'
STACK = 'Low four-outlet hood'
OUTLETS = [(x, z) for x in (-.106, .106) for z in (9.654, 9.846)]


def ashpan(group, paint, dark, steel):
    # Keep the service bay ahead of the native cab-side pipe and fittings.
    service_bay = 1.15
    step_bay = 1.29
    for sign, label in ((-1, 'Left'), (1, 'Right')):
        def side(inner, outer):
            return tuple(sorted((inner*sign, outer*sign)))

        block(label + ' ashpan opening flange', side(.579, .676), (1.350, 1.789),
              (-1.658+service_bay, -.552+service_bay), dark, group, .027)
        block(label + ' pressed ashpan service cover', side(.667, .710), (1.371, 1.768),
              (-1.631+service_bay, -.579+service_bay), paint, group, .023)
        block(label + ' lower folded seam', side(.586, .614), (1.248, 1.290),
              (-1.24, .79), dark, group, .008)
        block(label + ' upper ashpan seam', side(.586, .611), (1.797, 1.826),
              (-1.24, .79), dark, group, .006)
        for z in (-1.528+service_bay, -1.104+service_bay, -.681+service_bay):
            for y in (1.405, 1.733):
                revolved(f'{label} cover bolt {z:.3f} {y:.3f}', (sign*.707, y, z), 0,
                         [(0, .014), (sign*.011, .014), (sign*.015, .011)], steel, group, sides=6)
        for z in (-1.236+service_bay, -.977+service_bay):
            block(f'{label} cover handle foot {z:.3f}', side(.705, .757), (1.537, 1.579),
                  (z-.020, z+.020), dark, group, .006)
        block(label + ' recessed cover pull', side(.747, .776), (1.545, 1.572),
              (-1.249+service_bay, -.963+service_bay), steel, group, .009)
        for z in (-1.793+step_bay, -1.368+step_bay):
            # This maintenance foothold is fixed to the ashpan, above the
            # trailing truck's swept envelope.
            extrusion(f'{label} step bracket {z:.3f}',
                      [(1.273, z-.026), (1.273, z+.026), (1.468, z+.024), (1.495, z-.024)],
                      *side(.566, .835), paint, group, .008)
        block(label + ' ashpan service step', side(.717, 1.016), (1.261, 1.304),
              (-1.843+step_bay, -1.313+step_bay), paint, group, .012)
        block(label + ' step wear lip', side(.979, 1.024), (1.299, 1.320),
              (-1.801+step_bay, -1.354+step_bay), steel, group, .006)


def hood(group, paint, steel):
    deck = revolved('Circular four-port hood deck', (0, 0, 9.75), 1,
                    [(3.510, .288), (3.522, .302), (3.556, .299), (3.568, .283)],
                    paint, group, sides=80)
    bpy.context.view_layer.objects.active = deck
    for x, z in OUTLETS:
        label = f'{x:+.3f} {z:.3f}'
        cutter = revolved('Temporary outlet bore', (x, 0, z), 1,
                          [(3.487, .061), (3.600, .061)], steel, group, sides=32)
        bore = deck.modifiers.new('Through bore', 'BOOLEAN')
        bore.operation = 'DIFFERENCE'
        bore.object = cutter
        bpy.ops.object.modifier_apply(modifier=bore.name)
        bpy.data.objects.remove(cutter, do_unlink=True)
        revolved('Outlet rim ' + label, (x, 0, z), 1,
                 [(3.558, .079), (3.632, .076), (3.650, .084), (3.658, .079),
                  (3.658, .060), (3.625, .059), (3.558, .0615)], steel, group, sides=32, bore=True)
    revolved('Circular shield around the four outlets', (0, 0, 9.75), 1,
             [(3.550, .284), (3.60, .274), (3.649, .253), (3.656, .245),
              (3.653, .238), (3.641, .238), (3.564, .260), (3.550, .260)],
             paint, group, sides=80, bore=True)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    paint = material('S282 frame preview steel', (.074, .082, .089), .53, .43)
    dark = material('Charcoal cast iron', (.053, .061, .068), .36, .46)
    steel = material('Dark machined steel', (.114, .124, .132), .58, .45)
    pan, stack = collection(ASHPAN), collection(STACK)
    ashpan(pan, paint, dark, steel)
    hood(stack, paint, steel)
    for group in (pan, stack):
        verify_meshes(group)
    bpy.context.scene.unit_settings.system = 'METRIC'
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / 'models/s282_turbine_exterior_finish.blend'), compress=True)


if __name__ == '__main__':
    main()
