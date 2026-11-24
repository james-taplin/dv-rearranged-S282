"""Build the original Stirling 2-2-2 mesh kit and offline modelling previews.

Run with Blender 5.2 --background --python this-file. Coordinates exported in
Unity metres (X across, Y up, Z forward); Blender previews use (Z,-X,Y).
Only authored geometry is exported. Native figures are measured datums, not
copied geometry. Preview body/cab/fittings are explicitly context-only.
"""
import bpy, bmesh, math, json, sys
from pathlib import Path
from mathutils import Vector

ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'Stirling/models'
PREVIEW=ROOT/'build/stirling-single/previews'
OUT.mkdir(parents=True,exist_ok=True)
PREVIEW.mkdir(parents=True,exist_ok=True)
UV_CONTRACT=json.loads((OUT/'native_uv_contract.json').read_text())
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)

# Native shell ring z6.41022: Y1.77341..3.445827 -> axis2.6096185.
# Existing 222 body map is Delta=-2, rear translation+2, fixed front.
AXIS=2.6096185
BR=.65
RAIL=.000129354
R=(AXIS+BR-RAIL)/2
CZ=5.526031732559204
CY=RAIL+R
BOARDY=2.10
REAR=2.82867
BARREL_REAR=4.68204
BARREL_FRONT=8.88292
CARRYING_WHEELS=((2.90,.53,.529),(10.20,.4232,.4232))  # spoked trailing wheels, front at 80% (24 Nov 2026)
# Full native cup/lid swept AABB reaches radius .625572m; polygon apothem
# retains >10mm clearance. Concentric functional notch, no decorative holes.
OIL_RELIEF_RADIUS=.637
OIL_RELIEF_SEGMENTS=256
PALETTE={'green':(.045,.18,.115,1),'black':(.035,.043,.052,1),
         'brass':(.72,.48,.17,1),'steel':(.46,.53,.56,1),
         'red':(.38,.055,.04,1),'glass':(.08,.17,.21,1)}
MATS={}
for name,color in PALETTE.items():
    m=bpy.data.materials.new(name);m.diffuse_color=color;m.use_nodes=True
    bs=m.node_tree.nodes.get('Principled BSDF')
    bs.inputs['Base Color'].default_value=color
    bs.inputs['Metallic'].default_value=.75 if name in ('brass','steel') else .35
    bs.inputs['Roughness'].default_value=.28 if name in ('brass','steel') else .33
    MATS[name]=m
FIXED=[];MOTION=[];CONTEXT=[]

def B(v):return (v[2],-v[0],v[1])
def U(v):return (-v[1],v[2],v[0])
def mark(o,mat,group):
    o.data.materials.append(MATS[mat]);o['palette']=mat
    if group is not None:group.append(o)
    return o
def mesh(name,vertices,faces,mat='green',group=FIXED):
    d=bpy.data.meshes.new(name);d.from_pydata([B(v) for v in vertices],[],faces);d.update()
    bm=bmesh.new();bm.from_mesh(d)
    bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.0000001)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(d);bm.free()
    o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o)
    return mark(o,mat,group)
def cube(name,lo,hi,mat='green',group=FIXED,bevel=0):
    vs=[(x,y,z) for x in (lo[0],hi[0]) for y in (lo[1],hi[1]) for z in (lo[2],hi[2])]
    o=mesh(name,vs,[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)],mat,group)
    if bevel:
        mod=o.modifiers.new('Cast edge radius','BEVEL');mod.width=bevel;mod.segments=2
        apply(o,mod)
    return o
def apply(o,mod):
    bpy.context.view_layer.objects.active=o
    bpy.ops.object.modifier_apply(modifier=mod.name)
def cylinder(name,center,radius,length,axis='x',mat='steel',group=FIXED,segments=64):
    vs=[]
    for d in (-length*.5,length*.5):
        for i in range(segments):
            a=2*math.pi*i/segments
            q=(d,radius*math.cos(a),radius*math.sin(a)) if axis=='x' else ((radius*math.cos(a),d,radius*math.sin(a)) if axis=='y' else (radius*math.cos(a),radius*math.sin(a),d))
            vs.append(tuple(center[j]+q[j] for j in range(3)))
    fs=[tuple(range(segments-1,-1,-1)),tuple(range(segments,2*segments))]
    for i in range(segments):j=(i+1)%segments;fs.append((i,j,j+segments,i+segments))
    o=mesh(name,vs,fs,mat,group)
    for p in o.data.polygons:p.use_smooth=len(p.vertices)==4
    return o
def ring(name,x0,x1,r0,r1,mat='steel',group=FIXED,start=0,end=2*math.pi,cy=CY,cz=CZ,n=128):
    vs=[]
    for x in (x0,x1):
      for r in (r0,r1):
       for i in range(n+1):
        a=start+(end-start)*i/n;vs.append((x,cy+r*math.sin(a),cz+r*math.cos(a)))
    k=n+1;fs=[]
    for i in range(n):
      fs.extend([(i,i+1,k+i+1,k+i),(2*k+i,3*k+i,3*k+i+1,2*k+i+1),
        (i,2*k+i,2*k+i+1,i+1),(k+i,k+i+1,3*k+i+1,3*k+i)])
    if end-start<2*math.pi-.000001:
        fs.extend([(0,k,3*k,2*k),(n,2*k+n,3*k+n,k+n)])
    return mesh(name,vs,fs,mat,group)
def extrude_profile(name,points,x0,x1,mat='green',group=FIXED):
    vs=[(x,y,z) for x in (x0,x1) for y,z in points];n=len(points)
    fs=[tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]
    fs.extend((i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n))
    return mesh(name,vs,fs,mat,group)
def boolean(target,cutter):
    mod=target.modifiers.new('True through aperture','BOOLEAN');mod.operation='DIFFERENCE';mod.solver='EXACT';mod.object=cutter
    apply(target,mod);bpy.data.objects.remove(cutter,do_unlink=True)
def rod(name,a,b,rad=.04,mat='steel',group=CONTEXT):
    v=Vector(B(b))-Vector(B(a));mid=(Vector(B(a))+Vector(B(b)))*.5
    bpy.ops.mesh.primitive_cylinder_add(vertices=16,radius=rad,depth=v.length,location=mid)
    o=bpy.context.object;o.name=name;o.rotation_euler=v.to_track_quat('Z','Y').to_euler()
    return mark(o,mat,group)

# Symmetrical solid splasher. James requested removal of the decorative
# apertures while retaining the circular crown, top-third coverage and trim.
guard_bottom=CY+R/3
ga=math.asin((guard_bottom-CY)/(R+.09))
for side in (-1,1):
    lab='left' if side<0 else 'right'
    xa,xb=sorted((side*.975,side*1.015))
    points=[(CY+(R+.09)*math.sin(ga+(math.pi-2*ga)*i/128),CZ+(R+.09)*math.cos(ga+(math.pi-2*ga)*i/128)) for i in range(129)]
    guard=extrude_profile('solid_guard_'+lab,points,xa,xb)
    boolean(guard,cylinder('oilcup swept clearance',(side*.995,CY,CZ),
        OIL_RELIEF_RADIUS,.20,'x',group=None,segments=OIL_RELIEF_SEGMENTS))
    # Broad arched top follows the rotating envelope with 65 mm clear gap.
    xinner,xouter=sorted((side*.67,side*1.035))
    ring('guard_cap_'+lab,xinner,xouter,R+.065,R+.09,'green',start=ga,end=math.pi-ga)
    ring('guard_brass_edge_'+lab,side*1.017,side*1.027,R+.066,R+.082,'brass',start=ga,end=math.pi-ga)
    for j in range(17):
        a=ga+.045+(math.pi-2*ga-.09)*j/16
        cylinder('guard_rivet_'+lab+str(j),(side*1.025,CY+(R+.035)*math.sin(a),CZ+(R+.035)*math.cos(a)),.013,.018,'x','brass',segments=10)
    # Horizontal lower lip and mounting legs, all clear of the wheel envelope.
    half=math.sqrt((R+.09)**2-(guard_bottom-CY)**2)
    bead=cube('guard_lower_bead_'+lab,(xa-.006,guard_bottom-.015,CZ-half),(xb+.006,guard_bottom+.015,CZ+half),'brass')
    boolean(bead,cylinder('oilcup bead clearance',(side*.995,CY,CZ),
        OIL_RELIEF_RADIUS,.20,'x',group=None,segments=OIL_RELIEF_SEGMENTS))
    for d in (-1,1):
        z=CZ+d*(half+.03)
        cube('guard_mount_'+lab+str(d),(xa-.03,BOARDY,z-.045),(xb+.03,guard_bottom+.025,z+.045),'black')
    # Boards interrupted by the actual driver radial envelope, with rounded
    # margins sampled from the clearance circle rather than hidden intersections.
    gap=math.sqrt((R+.105)**2-(BOARDY-CY)**2)
    for title,z0,z1 in [('rear',REAR+.07,CZ-gap),('front',CZ+gap,10.4972324)]:
        lo,hi=sorted((side*.70,side*1.172967))
        cube('runningboard_'+lab+'_'+title,(lo,BOARDY-.065,z0),(hi,BOARDY,z1),'black',bevel=.018)
        cube('runningboard_edge_'+lab+'_'+title,(side*1.17-.02,BOARDY-.09,z0),(side*1.17+.02,BOARDY-.01,z1),'green')
    # Inboard plate frames retain their structural longitudinal reach while a
    # rounded axlebox opening accepts the raised single driving axle.
    xa,xb=sorted((side*.48,side*.55))
    profile=[(.82,REAR-.10),(.82,11.3571835),(1.23,11.3571835),
        (1.23,CZ+.85),(1.96,CZ+.60),(1.96,CZ-.60),(1.23,CZ-.85),(1.23,REAR-.10)]
    frame=extrude_profile('sideframe_'+lab,profile,xa,xb,'black')
    cut=cylinder('axlebox rounded opening',(side*.515,CY,CZ),.37,.35,'x',group=None)
    boolean(frame,cut)
    cut=cube('open axlebox bottom',(xa-.1,.65,CZ-.37),(xb+.1,CY,CZ+.37),group=None)
    boolean(frame,cut)
    # Three period frame lightening apertures, kept outside axle opening.
    for z in (3.42,8.15,10.22):
        cut=cylinder('frame lightening aperture',(side*.515,1.025,z),.115,.35,'x',group=None)
        boolean(frame,cut)
    for z in (3.12,4.25,6.80,8.80,10.90):
        cylinder('frame_rivet_'+lab+str(z),(side*.562,1.13,z),.021,.025,'x','steel',segments=10)

def join(objects,name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects:o.select_set(True)
    bpy.context.view_layer.objects.active=objects[0];bpy.ops.object.join()
    o=bpy.context.object;o.name=name;return o

# James, 23 Nov 2026 polish (a Rearranged S282 fusion, not a pure Stirling):
# tie the boards and the runtime cylinders (StirlingLayout: x1.134 y DriverY
# z8.875..9.925 r.24) to the frames and boiler, dress the cylinders, and give
# the outside Walschaerts-style gear its fixed supports and a cab reach rod.
CYL_X=1.134;CYL_Y=CY;CYL_Z0=8.875;CYL_Z1=9.925;CYL_R=.24
FRONT_BOARD_Z0=CZ+math.sqrt((R+.105)**2-(BOARDY-CY)**2)
REAR_BOARD_Z1=CZ-math.sqrt((R+.105)**2-(BOARDY-CY)**2)
LINK_Z=7.45;LINK_Y=1.80;LINK_X=1.22
def boiler_x(y,radius=BR):
    # Half-width of the barrel at height y (the smokebox is .025 m larger).
    return math.sqrt(max(radius**2-(y-AXIS)**2,0))
for side in (-1,1):
    lab='left' if side<0 else 'right'
    first=len(FIXED)
    def X(a,b):return tuple(sorted((side*a,side*b)))
    # Valve chest on the cylinder, reaching up to the board's underside.
    xa,xb=X(CYL_X-.17,CYL_X+.20)
    cube('valve_chest_'+lab,(xa,CYL_Y+.19,8.95),(xb,BOARDY-.064,9.85),'green',bevel=.02)
    xa,xb=X(CYL_X-.18,CYL_X+.21)
    for z in (8.95,9.85):
        cube('valve_chest_cover_'+lab+str(z),(xa,CYL_Y+.18,z-.018),(xb,BOARDY-.06,z+.018),'brass',bevel=.006)
    for z in (9.15,9.40,9.65):
        cylinder('valve_chest_stud_'+lab+str(z),(side*(CYL_X+.205),CYL_Y+.30,z),.016,.03,'x','steel',segments=10)
    # Cylinder casting reaching inboard to the plate frame's outer face.
    xa,xb=X(.548,CYL_X-.10)
    cube('cylinder_casting_'+lab,(xa,CYL_Y-.22,9.00),(xb,CYL_Y+.21,9.80),'green',bevel=.02)
    # Lagging bands and cover stud rings on the cylinder; front cover boss.
    for z in (9.12,9.40,9.68):
        cylinder('cylinder_band_'+lab+str(z),(side*CYL_X,CYL_Y,z),CYL_R+.012,.035,'z','brass',segments=48)
    for z,face in ((CYL_Z1+.022,1),(CYL_Z0-.022,-1)):
        for k in range(16):
            a=2*math.pi*(k+.5)/16
            cylinder('cylinder_cover_stud_'+lab+('f' if face>0 else 'r')+str(k),
                (side*CYL_X+.205*math.cos(a),CYL_Y+.205*math.sin(a),z),.013,.03,'z','steel',segments=8)
    cylinder('cylinder_front_boss_'+lab,(side*CYL_X,CYL_Y,CYL_Z1+.045),.15,.05,'z','steel',segments=40)
    cylinder('cylinder_front_nut_'+lab,(side*CYL_X,CYL_Y,CYL_Z1+.08),.06,.035,'z','steel',segments=6)
    # Boards meet the boiler: infill plates at board level inboard of each board.
    for title,z0,z1 in (('front',FRONT_BOARD_Z0,10.4972324),('rear',REAR+.07,REAR_BOARD_Z1)):
        xa,xb=X(boiler_x(BOARDY)-.03,.715)
        cube('board_infill_'+lab+'_'+title,(xa,BOARDY-.065,z0),(xb,BOARDY,z1),'black',bevel=.006)
    # Front board knee bracket down to the frame top ahead of the cylinder.
    xa,xb=X(.548,.86)
    cube('front_board_bracket_'+lab,(xa,1.23,10.30),(xb,BOARDY-.064,10.36),'black',bevel=.008)
    # Outside steam pipe from the smokebox side down to the valve chest.
    top=(side*(boiler_x(2.40,BR+.025)-.02),2.40,9.62);bend=(side*.92,2.30,9.62);foot=(side*.98,BOARDY,9.62)
    rod('steam_pipe_upper_'+lab,top,bend,.075,'green',FIXED)
    rod('steam_pipe_lower_'+lab,bend,foot,.075,'green',FIXED)
    cylinder('steam_pipe_elbow_'+lab,bend,.082,.17,'z','green',segments=24)
    cylinder('steam_pipe_flange_'+lab,(foot[0],BOARDY+.012,9.62),.11,.024,'y','steel',segments=24)
    # Expansion-link bracket hung from the front board (motion is runtime).
    xa,xb=X(LINK_X-.06,LINK_X+.06)
    cube('link_bracket_'+lab,(xa,LINK_Y-.05,LINK_Z-.035),(xb,BOARDY-.064,LINK_Z+.035),'black',bevel=.006)
    cylinder('link_trunnion_'+lab,(side*LINK_X,LINK_Y,LINK_Z),.035,.16,'x','steel',segments=16)
    # One renderer per material per side (the export splits joined materials).
    parts=FIXED[first:];del FIXED[first:]
    FIXED.append(join(parts,'cylinder_dressing_'+lab))
# James, 24 Nov 2026 (second pass: more realistic, native chassis material). Equalised
# leaf-spring suspension on each side, inboard of every wheel (x.565..655; the rear
# support copy reaches x.556, the front pony support x.373, wheels start ~x.67):
# - a spring centred on each axle: carrying springs over their axleboxes, the driving
#   spring underhung from its axlebox on a long spring pin;
# - outer spring eyes hang on links from brackets bolted to the frame face;
# - inner eyes link to fish-bellied equalising beams pivoting on frame fulcrum
#   brackets, joining rear, driving and front springs into one chain.
# Every part uses the native frame ('black') role: the same chassis material, not
# the bright tyre strip. Brackets avoid the frame lightening holes (z3.42/8.15/10.22,
# y.91..1.14) and its rivets; the frame plate runs z2.73..11.36.
SUSP_X0,SUSP_X1=.565,.640
LEAF=.016
def leaf_spring(name,side,zc,half,ytop,leaves,rise):
    # Underslung "smile": the top leaf carries an eye at each end; leaves shorten
    # downwards; a buckle band clamps the stack at the centre.
    xa,xb=sorted((side*SUSP_X0,side*SUSP_X1))
    for k in range(leaves):
        h=half*(1-.085*k);top=ytop-k*LEAF;pts_top=[];pts_bot=[]
        for i in range(33):
            t=-1+2*i/32;z=h*t;y=top+rise*(z/half)**2
            taper=.004*abs(t)**6
            pts_top.append((y-taper,zc+z));pts_bot.append((y-LEAF+.0015,zc+z))
        extrude_profile(name+'_leaf'+str(k),pts_top+pts_bot[::-1],xa,xb,'black')
    eyes=[]
    for d in (-1,1):
        ey=ytop+rise+.018
        cylinder(name+'_eye'+str(d),(side*(SUSP_X0+SUSP_X1)*.5,ey,zc+d*half),.032,SUSP_X1-SUSP_X0,'x','black',segments=16)
        eyes.append((zc+d*half,ey))
    cube(name+'_buckle',(min(xa,xb)-.008,ytop-leaves*LEAF-.025,zc-.075),(max(xa,xb)+.008,ytop+.028,zc+.075),'black',bevel=.008)
    return eyes,ytop-leaves*LEAF-.025,ytop+.028
def pin(name,side,z,y,r=.02):
    cylinder(name,(side*(SUSP_X0+SUSP_X1)*.5,y,z),r,(SUSP_X1-SUSP_X0)+.05,'x','black',segments=12)
def link(name,side,za,ya,zb,yb):
    # Forged hanger link with an adjusting block midway; pins at both ends.
    mid=((za+zb)*.5,(ya+yb)*.5)
    rod(name,(side*.6025,ya,za),(side*.6025,yb,zb),.017,'black',FIXED)
    cube(name+'_adjuster',(min(side*.58,side*.625),mid[1]-.03,mid[0]-.025),(max(side*.58,side*.625),mid[1]+.03,mid[0]+.025),'black',bevel=.004)
    pin(name+'_pin_a',side,za,ya);pin(name+'_pin_b',side,zb,yb)
def bracket(name,side,z,y0,y1):
    xa,xb=sorted((side*.548,side*.625))
    cube(name,(xa,y0,z-.055),(xb,y1,z+.055),'black',bevel=.008)
    for dz in (-.032,.032):
        cylinder(name+'_bolt'+str(dz),(side*.63,y1-.035,z+dz),.015,.02,'x','black',segments=6)
def equaliser(name,side,z0,z1,y,belly):
    xa,xb=sorted((side*(SUSP_X0+.008),side*(SUSP_X1-.008)))
    pts=[(y+.032,z0),(y+.032,z1)]
    for i in range(24,-1,-1):
        t=i/24;pts.append((y-.032-belly*math.sin(math.pi*t),z0+(z1-z0)*t))
    extrude_profile(name,pts,xa,xb,'black')
    zm=(z0+z1)*.5
    bracket(name+'_fulcrum',side,zm,y+.01,.97)
    pin(name+'_fulcrum_pin',side,zm,y,.026)
# Underhung below the frame's bottom edge (y.82) so it reads against the shadow
# beneath, as on a real engine; brackets drop from the frame face to meet it.
BEAM_Y=.67
for side in (-1,1):
    lab='left' if side<0 else 'right'
    first=len(FIXED)
    rear,rb,rt=leaf_spring('susp_rear_'+lab,side,2.90,.34,.70,6,.04)
    drive,db,dt=leaf_spring('susp_driver_'+lab,side,CZ,.62,.68,12,.05)
    front,fb,ft=leaf_spring('susp_front_'+lab,side,10.20,.40,.70,6,.04)
    # Outer eyes: hangers to frame brackets (the rear one angled to the frame end).
    bracket('susp_rear_bracket_'+lab,side,2.79,.78,.95);link('susp_rear_hanger_'+lab,side,rear[0][0],rear[0][1],2.79,.80)
    bracket('susp_front_bracket_'+lab,side,front[1][0],.78,.95);link('susp_front_hanger_'+lab,side,front[1][0],front[1][1],front[1][0],.80)
    # Inner eyes: links to the equalising beams.
    equaliser('susp_equaliser_rear_'+lab,side,rear[1][0]+.05,drive[0][0]-.05,BEAM_Y,.03)
    equaliser('susp_equaliser_front_'+lab,side,drive[1][0]+.05,front[0][0]-.05,BEAM_Y,.06)
    for (z,y),zb in ((rear[1],rear[1][0]+.05),(drive[0],drive[0][0]-.05),(drive[1],drive[1][0]+.05),(front[0],front[0][0]-.05)):
        link('susp_beam_link_'+lab+str(round(z,3)),side,z,y,zb,BEAM_Y)
    # Axleboxes: carrying boxes under their springs; the driving box in the frame
    # opening with horn guides, its long spring pin down to the underhung buckle.
    for zc,ya,yb,top in ((2.90,.43,.575,rb),(10.20,.32,.55,fb)):
        xa,xb=sorted((side*.565,side*.655))
        cube('susp_carrying_box_'+lab+str(zc),(xa,ya,zc-.12),(xb,yb,zc+.12),'black',bevel=.015)
        cube('susp_carrying_pin_'+lab+str(zc),(min(side*.588,side*.618),yb,zc-.025),(max(side*.588,side*.618),top+.01,zc+.025),'black',bevel=.004)
    xa,xb=sorted((side*.548,side*.665))
    cube('susp_axlebox_'+lab,(xa,CY-.24,CZ-.24),(xb,CY+.22,CZ+.24),'black',bevel=.02)
    for dz in (-.30,.30):
        cube('susp_horn_'+lab+str(dz),(xa,CY-.70,CZ+dz-.04),(xb,CY+.30,CZ+dz+.04),'black',bevel=.006)
    cube('susp_spring_pin_'+lab,(min(side*.585,side*.62),dt-.01,CZ-.03),(max(side*.585,side*.62),CY-.24,CZ+.03),'black',bevel=.004)
    parts=FIXED[first:];del FIXED[first:]
    FIXED.append(join(parts,'chassis_suspension_'+lab))

# Reverser (James, 24 Nov 2026: animated): the reach rod, lifting arms and lifting
# links move at runtime (StirlingMotion) with the native reverser. Fixed here: the
# right-hand cab guide bracket for the reach rod and, on both boards, the
# weighshaft stand and its shaft end the lifting arm turns on.
REACH_X,REACH_Y=1.105,2.185
for side in (-1,1):
    lab='left' if side<0 else 'right'
    first=len(FIXED)
    if side>0:
        cube('reach_rod_cab_bracket_right',(REACH_X-.05,BOARDY,REAR+.07),(REACH_X+.05,REACH_Y+.05,REAR+.16),'black',bevel=.006)
    xa,xb=sorted((side*1.06,side*1.16))
    cube('lifting_arm_stand_'+lab,(xa,BOARDY,LINK_Z-.10),(xb,2.30,LINK_Z+.02),'black',bevel=.008)
    cylinder('lifting_arm_shaft_'+lab,(side*1.18,2.24,LINK_Z-.04),.03,.16,'x','steel',segments=16)
    parts=FIXED[first:];del FIXED[first:]
    FIXED.append(join(parts,'reverser_stand_'+lab))

# Authored wheel in its own local coordinate frame, x-positive half axle.
wheelparts=[]
ring('driver_tyre',.73,.88,R-.105,R,'steel',wheelparts,cy=0,cz=0)
ring('driver_flange',.70,.737,R-.13,R+.028,'steel',wheelparts,cy=0,cz=0)
ring('driver_rim',.748,.84,R-.18,R-.095,'green',wheelparts,cy=0,cz=0)
cylinder('driver_hub',(.80,0,0),.20,.23,'x','green',wheelparts)
cylinder('driver_axle',(0.37,0,0),.095,.74,'x','black',wheelparts)
for i in range(24):
    a=2*math.pi*i/24
    points=[]
    for rr,aa in ((.15,a-.17),(R-.14,a-.024),(R-.14,a+.024),(.15,a+.17)):
        points.append((rr*math.sin(aa),rr*math.cos(aa)))
    extrude_profile('driver_spoke',points,.77,.835,'green',wheelparts)
# Balance mass opposite neutral downward crank, supported across six spokes.
ring('driver_balance',.835,.874,.72,1.20,'green',wheelparts,start=math.pi/2-.48,end=math.pi/2+.48,cy=0,cz=0,n=32)

wheel=join(wheelparts,'stirling_driver_right');MOTION=[wheel]

def export(objects,path,split_materials=False):
    data=[]
    for o in objects:
        tri=o.modifiers.new('Export triangulation','TRIANGULATE');apply(o,tri)
        o.data.calc_loop_triangles()
        points=[U(o.matrix_world@p.co) for p in o.data.vertices]
        lower=[min(p[i] for p in points) for i in range(3)]
        upper=[max(p[i] for p in points) for i in range(3)]
        layer=o.data.uv_layers.get('S282 Native Body Atlas') or o.data.uv_layers.new(name='S282 Native Body Atlas')
        # Split per face-loop to preserve deliberate flat bevel faces and UVs.
        vs=[];ns=[];uv=[];ts=[];materials=[]
        for face in o.data.polygons:
            ids=[]
            for corner,vi in enumerate(face.vertices):
                w=o.matrix_world@o.data.vertices[vi].co
                v=U(w);vs.append([round(float(x),7) for x in v])
                n=U(o.matrix_world.to_3x3()@face.normal);ns.append([round(float(x),7) for x in n])
                # Deliberate role-specific native islands, measured from the
                # installed S282, never repeating the complete body atlas.
                role=o.data.materials[face.material_index].name
                u0,v0,u1,v1=UV_CONTRACT['roles'][role]['rect']
                dominant=max(range(3),key=lambda axis:abs(n[axis]))
                ua,va={0:(2,1),1:(2,0),2:(0,1)}[dominant]
                tu=(v[ua]-lower[ua])/max(upper[ua]-lower[ua],1e-9)
                tv=(v[va]-lower[va])/max(upper[va]-lower[va],1e-9)
                mapped=[round(u0+(u1-u0)*max(0,min(1,tu)),7),round(v0+(v1-v0)*max(0,min(1,tv)),7)]
                uv.append(mapped);layer.data[face.loop_start+corner].uv=mapped;ids.append(len(vs)-1)
            # Reflection between Blender and Unity reverses handedness.
            for j in range(1,len(ids)-1):ts.extend([ids[0],ids[j+1],ids[j]])
            materials.append(face.material_index)
        # A wheel has mixed palette surfaces; preserve them as submesh ids.
        tri_mats=[]
        for face in o.data.polygons:tri_mats.extend([face.material_index]*(len(face.vertices)-2))
        raw=dict(name=o.name,material=o.get('palette','green'),materials=[m.name for m in o.data.materials],vertices=vs,normals=ns,triangles=ts,triangleMaterials=tri_mats,uv=uv)
        if split_materials:
            # CC native explosion handling swaps Renderer.sharedMaterial, so
            # fixed kit renderers each deliberately own exactly one palette.
            for slot in sorted(set(tri_mats)):
                triangles=[ts[j*3:j*3+3] for j,m in enumerate(tri_mats) if m==slot]
                ids=sorted({i for t in triangles for i in t});remap={old:new for new,old in enumerate(ids)}
                material=raw['materials'][slot]
                data.append(dict(name=o.name+('_'+material if slot else ''),material=material,materials=[material],
                    vertices=[vs[i] for i in ids],normals=[ns[i] for i in ids],uv=[uv[i] for i in ids],
                    triangles=[remap[i] for t in triangles for i in t],triangleMaterials=[0]*len(triangles)))
        else:data.append(raw)
    path.write_text(json.dumps(dict(coordinates='Unity X right Y up Z forward; metres',nativeMaterial=UV_CONTRACT['nativeMaterial'],
        uvContract='native_uv_contract.json',meshes=data),separators=(',',':')))

export(FIXED,OUT/'stirling_bodywork.json',split_materials=True)
export(MOTION,OUT/'stirling_motion.json')

# Preview context is original low-detail approximation, never exported to the
# runtime kit. It establishes shortened 222 proportions while donor is reshaped.
cylinder('CONTEXT reduced barrel',(0,AXIS,(BARREL_REAR+BARREL_FRONT)/2),BR,BARREL_FRONT-BARREL_REAR,'z','green',CONTEXT)
cylinder('CONTEXT firebox',(0,AXIS,(REAR+BARREL_REAR)/2),BR+.07,BARREL_REAR-REAR,'z','green',CONTEXT)
cylinder('CONTEXT smokebox',(0,AXIS,(BARREL_FRONT+10.5713)/2),BR+.025,10.5713-BARREL_FRONT,'z','black',CONTEXT)
for z in (BARREL_REAR+.05,6.8,8.85,10.57):
    # Cylindrical band along z, generated separately from native body.
    cylinder('CONTEXT boiler band',(0,AXIS,z),BR+.023,.035,'z','brass',CONTEXT)
    cylinder('CONTEXT band cover',(0,AXIS,z+.024),BR,.05,'z','green' if z<8.9 else 'black',CONTEXT)
cylinder('CONTEXT smokebox door',(0,AXIS,10.615),BR*.87,.06,'z','black',CONTEXT)
for x in (-.25,.25):rod('CONTEXT door latch',(x,AXIS-.06,10.66),(x,AXIS+.06,10.66),.025,'steel')
rod('CONTEXT door handle',(-.22,AXIS,10.67),(.22,AXIS,10.67),.025,'steel')
cylinder('CONTEXT chimney',(0,AXIS+BR+.45,9.8),.19,.90,'y','black',CONTEXT)
cylinder('CONTEXT chimney copper lip',(0,AXIS+BR+.90,9.8),.24,.08,'y','brass',CONTEXT)
cylinder('CONTEXT dome',(0,AXIS+BR+.15,7.70),.27,.37,'y','brass',CONTEXT)
cylinder('CONTEXT safety bonnet',(0,AXIS+BR+.18,5.0),.17,.40,'y','brass',CONTEXT)
# Reduced British-style cab outline as context, not a promise of authored cab.
cube('CONTEXT cab floor',(-1.1,1.37,1.0),(1.1,1.49,REAR+.08),'black',CONTEXT)
for side in (-1,1):
    xa,xb=sorted((side*1.0,side*1.065))
    cab=cube('CONTEXT cab side',(xa,1.49,1.12),(xb,3.63,REAR+.08),'green',CONTEXT)
    cut=cube('window opening',(xa-.05,2.65,1.40),(xb+.05,3.42,2.50),group=None);boolean(cab,cut)
cube('CONTEXT cab roof',(-1.15,3.65,1.04),(1.15,3.73,REAR+.18),'black',CONTEXT,bevel=.07)
for z,centre_y,radius in CARRYING_WHEELS:
    for side in (-1,1):
        ring('CONTEXT carrying tyre',side*.72,side*.88,radius-.055,radius,'steel',CONTEXT,cy=centre_y,cz=z,n=64)
        ring('CONTEXT carrying rim',side*.77,side*.83,radius-.09,radius-.055,'green',CONTEXT,cy=centre_y,cz=z,n=64)
        for k in range(12):
            a=k*2*math.pi/12
            rod('CONTEXT carrying spoke',(side*.80,centre_y,z),(side*.80,centre_y+(radius-.07)*math.sin(a),z+(radius-.07)*math.cos(a)),.024,'green')
        cylinder('CONTEXT carrying hub',(side*.80,centre_y,z),.09,.20,'x','green',CONTEXT)
for z in (1.0,11.40):cube('CONTEXT buffer beam',(-1.16,.85,z-.08),(1.16,1.15,z+.08),'red',CONTEXT)
for side in (-1,1):
    # right/left wheel posed with a quarter turn, matching native phase split.
    o=wheel if side==1 else wheel.copy()
    if side==-1:o.data=wheel.data.copy();bpy.context.collection.objects.link(o)
    o.name='PREVIEW driver '+str(side)
    o.scale=(1,-1 if side==-1 else 1,1)
    o.location=B((0,CY,CZ))
    theta=0 if side==1 else math.pi/2
    o.rotation_euler[1]=-theta
    pin=(side*1.05,CY-.34*math.cos(theta),CZ+.34*math.sin(theta))
    slide=(side*1.134,CY,pin[2]+math.sqrt(2.65**2-(pin[1]-CY)**2))
    rod('CONTEXT main rod',pin,slide,.055)
    cylinder('CONTEXT crankpin',pin,.095,.16,'x','steel',CONTEXT)
    cylinder('CONTEXT bigend',pin,.13,.07,'x','brass',CONTEXT)
    cube('CONTEXT crosshead',(side*1.134-.08,CY-.095,slide[2]-.11),(side*1.134+.08,CY+.095,slide[2]+.11),'steel',CONTEXT)
    rod('CONTEXT piston rod',slide,(side*1.134,CY,9.25),.035)
    cylinder('CONTEXT cylinder',(side*1.134,CY,9.4),.24,1.05,'z','green',CONTEXT)
    cylinder('CONTEXT cylinder cap',(side*1.134,CY,8.845),.255,.06,'z','steel',CONTEXT)
    for yy in (-.14,.14):rod('CONTEXT slidebar',(side*1.134,CY+yy,7.66),(side*1.134,CY+yy,8.70),.025)

# Neutral studio scene; the camera renders authored model geometry rather than
# a concept image. A separate side plate exposes the dimensional relationship.
world=bpy.data.worlds.new('Studio world') if not bpy.data.worlds else bpy.data.worlds[0]
bpy.context.scene.world=world;world.use_nodes=True
world.node_tree.nodes['Background'].inputs[0].default_value=(.075,.09,.115,1)
world.node_tree.nodes['Background'].inputs[1].default_value=.65
floor=cube('Studio floor',(-30,-.13,-20),(30,-.08,35),'black',None)
floor.data.materials.clear()
mat=bpy.data.materials.new('studio_floor');mat.diffuse_color=(.11,.13,.16,1);floor.data.materials.append(mat)
def area(name,loc,power,size):
    data=bpy.data.lights.new(name,'AREA');data.energy=power;data.shape='DISK';data.size=size
    o=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(o);o.location=B(loc)
    o.rotation_euler=(Vector(B((0,1.7,6)))-o.location).to_track_quat('-Z','Y').to_euler()
area('Key',(-5,10,7),2400,8);area('Fill',(7,6,4),1700,7);area('Rim',(1,8,13),2200,5)
scene=bpy.context.scene
scene.render.engine='CYCLES';scene.cycles.samples=32
scene.cycles.use_denoising=True
scene.render.resolution_x=1800;scene.render.resolution_y=1050;scene.render.resolution_percentage=100
scene.view_settings.view_transform='AgX'
data=bpy.data.cameras.new('Model camera');camera=bpy.data.objects.new('Model camera',data);bpy.context.collection.objects.link(camera);scene.camera=camera
def camera_at(loc,target,scale):
    camera.location=B(loc);camera.rotation_euler=(Vector(B(target))-camera.location).to_track_quat('-Z','Y').to_euler()
    data.type='ORTHO';data.ortho_scale=scale
def render(name,loc,target,scale):
    camera_at(loc,target,scale);scene.render.filepath=str(PREVIEW/(name+'.png'));bpy.ops.render.render(write_still=True)
camera_at((12,7,16),(0,1.9,6.0),12.2)
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'stirling_single.blend'))
if '--guard-preview-only' in sys.argv:
    render('stirling_solid_guard_detail',(10,3.6,8),(0,2.3,CZ),4.5)
elif '--skip-render' not in sys.argv:
    render('stirling_side',(14,2.1,6),(0,2.1,6),11.5)
    render('stirling_three_quarter',(12,7,16),(0,1.9,6.0),12.2)
    render('stirling_guard_detail',(10,3.6,8),(0,2.3,CZ),4.5)
manifest=dict(design='Stirling-inspired 2-2-2 modelling checkpoint',
    coordinates='Unity metres X right Y up Z forward',
    barrelAxisY=AXIS,barrelRadius=BR,barrelCrownY=AXIS+BR,
    retained222BarrelRearZ=BARREL_REAR,retained222BarrelFrontZ=BARREL_FRONT,
    driverRadius=R,driverCenterY=CY,driverCenterZ=CZ,railY=RAIL,
    carryingWheelContext=[dict(centerZ=z,centerY=y,treadRadius=r) for z,y,r in CARRYING_WHEELS],
    guardBottomY=guard_bottom,guardWheelRadialClearance=.065,
    guardDecorativeApertures=0,
    oilcupRelief=dict(centerY=CY,centerZ=CZ,radius=OIL_RELIEF_RADIUS,segments=OIL_RELIEF_SEGMENTS,
        minimumRunningClearance=.010,scope='Native body and continuous closed-to-open lid envelope; functional open-edge notch per side'),
    fixedObjects=len(FIXED),motionObjects=1,
    nativeGeometryIncluded=False,
    previewContext='Original approximate body/cab/fittings/carrying wheels only; runtime uses measured existing 222 donor. Context excluded from mesh kit.',
    measurements='LMS actual transformed LOD0 shell ring z6.41022 Y1.77341..3.445827; native driver2/3 centres averaged; existing rear-anchored Delta=-2 body map.')
(OUT/'dimensions.json').write_text(json.dumps(manifest,indent=2))
print('STIRLING MODEL COMPLETE '+str(OUT))
