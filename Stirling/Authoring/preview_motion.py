"""Render a bounded 24-pose motion study of the original modelling kit.

Blender --background --python preview_motion.py. This is an offline authoring
animation, not a native-game test or a capture of the runtime solver.
"""
import bpy, math, json, subprocess, sys
from pathlib import Path
from mathutils import Vector

ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'build/stirling-single/previews'
FRAMES=OUT/'motion-frames';FRAMES.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(ROOT/'Stirling/models/stirling_single.blend'))
d=json.loads((ROOT/'Stirling/models/dimensions.json').read_text())
CY=d['driverCenterY'];CZ=d['driverCenterZ'];R=d['driverRadius']
def B(v):return Vector((v[2],-v[0],v[1]))
def locate(name,side):return bpy.data.objects[name+('.001' if side==1 else '')]
def setrod(o,a,b,length=None):
    delta=B(b)-B(a)
    o.location=(B(a)+B(b))*.5
    o.rotation_euler=delta.to_track_quat('Z','Y').to_euler()
    if length is not None:
        native=max(v.co.z for v in o.data.vertices)-min(v.co.z for v in o.data.vertices)
        o.scale.z=length/native
    return delta.length
scene=bpy.context.scene
scene.cycles.samples=8;scene.cycles.use_denoising=True
scene.render.resolution_x=1100;scene.render.resolution_y=650
camera=scene.camera;camera.location=B((14,1.95,6))
camera.rotation_euler=(B((0,1.95,6))-camera.location).to_track_quat('-Z','Y').to_euler()
camera.data.type='ORTHO';camera.data.ortho_scale=11.5
errors=[];pinerrors=[];lengths=[];radials=[]
for f in range(24):
    for side in (-1,1):
        phase=2*math.pi*f/24+(math.pi/2 if side==-1 else 0)
        wheel=bpy.data.objects['PREVIEW driver '+str(side)]
        wheel.rotation_euler[1]=-phase
        pin=(side*1.05,CY-.34*math.cos(phase),CZ+.34*math.sin(phase))
        slide=(side*1.134,CY,pin[2]+math.sqrt(2.65**2-(pin[1]-CY)**2))
        main=locate('CONTEXT main rod',side)
        lengths.append(setrod(main,pin,slide))
        neutralphase=math.pi/2 if side==-1 else 0
        neutralpin=(side*1.05,CY-.34*math.cos(neutralphase),CZ+.34*math.sin(neutralphase))
        for name in ('CONTEXT crankpin','CONTEXT bigend'):
            locate(name,side).location=B(pin)-B(neutralpin)
        crosshead=locate('CONTEXT crosshead',side)
        # Its vertices are already in world authoring coordinates. Retain the
        # neutral mesh and translate only along its documented slide axis.
        neutralpinz=CZ+.34*math.sin(neutralphase)
        neutralslidez=neutralpinz+math.sqrt(2.65**2-(.34*math.cos(neutralphase))**2)
        crosshead.location=B((0,0,slide[2]-neutralslidez))
        # A fixed-length piston rod translates into the cylinder, never stretches.
        setrod(locate('CONTEXT piston rod',side),slide,(slide[0],CY,slide[2]+1.30),1.30)
        bpy.context.view_layer.update()
        # Measure posed mesh endpoints rather than merely recording the inputs.
        zs=[v.co.z for v in main.data.vertices]
        a=main.matrix_world@Vector((0,0,min(zs)))
        b=main.matrix_world@Vector((0,0,max(zs)))
        errors.extend(((a-B(pin)).length,(b-B(slide)).length))
        crank=locate('CONTEXT crankpin',side)
        centre=sum((crank.matrix_world@v.co for v in crank.data.vertices),Vector())/len(crank.data.vertices)
        pinerrors.append((centre-B(pin)).length)
        pinerrors.append((wheel.matrix_world@B((1.05,-.34,0))-B(pin)).length)
        radials.append(math.hypot(pin[1]-CY,pin[2]-CZ))
    if '--validate-only' not in sys.argv:
        scene.render.filepath=str(FRAMES/f'{f:03d}.png')
        bpy.ops.render.render(write_still=True)
report=dict(scope='24 posed original-model frames, 2 quartered sides; not native runtime/game acceptance',
    poses=48,maximumRodEndpointErrorM=max(errors),maximumRodLengthVariationM=max(lengths)-min(lengths),
    maximumPinToWheelErrorM=max(pinerrors),
    rod3DLengthM=lengths[0],rodProjectedLengthM=2.65,crankRadiusM=.34,
    crankRadialVariationM=max(radials)-min(radials),leftRightPhaseDegrees=90,
    nativeDriverDatumY=d['railY'],treadCrownY=CY+R,boilerCrownY=d['barrelCrownY'])
assert max(errors)<.00001,report
assert max(pinerrors)<.00001,report
assert max(lengths)-min(lengths)<.00001,report
assert abs(CY+R-d['barrelCrownY'])<.0000001,report
(OUT/'motion-study-validation.json').write_text(json.dumps(report,indent=2))
ffmpeg=Path('B:/LLW CONVERT/media-tools/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v7.1.exe')
if '--validate-only' not in sys.argv:
    subprocess.run([str(ffmpeg),'-y','-framerate','12','-i',str(FRAMES/'%03d.png'),
        '-filter_complex','[0:v]split[a][b];[a]palettegen=max_colors=128[p];[b][p]paletteuse=dither=bayer:bayer_scale=3',
        '-loop','0',str(OUT/'stirling_motion.gif')],check=True)
print(json.dumps(report,indent=2))
