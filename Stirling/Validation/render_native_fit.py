"""Render actual Unity-native fixture output with its native albedo bindings.

Blender --background --python render_native_fit.py -- --input native-fit.json
  --materials native-materials.json --output preview-directory

No approximate locomotive context is constructed. Geometry and UVs are exactly
the fixture's transformed production outputs. Blender lighting/material response
is a preview, not a capture of Derail Valley or proof of gameplay acceptance.
Extracted native meshes/textures and rendered evidence stay in ignored build/.
"""
import argparse, hashlib, json, math, re, sys
from pathlib import Path
import bpy, bmesh
from mathutils import Vector

p=argparse.ArgumentParser()
p.add_argument('--input',required=True,type=Path)
p.add_argument('--materials',required=True,type=Path)
p.add_argument('--output',required=True,type=Path)
p.add_argument('--body-material',choices=('380','370'),default='380')
p.add_argument('--views',default='side,three_quarter,detail')
p.add_argument('--caption',default='Production mesh output | Native albedo | Offline Blender lighting, not gameplay')
p.add_argument('--label',default='Actual native 222 / Stirling fit')
p.add_argument('--samples',type=int,default=20)
p.add_argument('--width',type=int,default=1800)
p.add_argument('--pilot-fixture-fallback',action='store_true',help='Display only missing pilot frame/tube bindings with measured native380, labelled in image and receipt')
args=p.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
args.input=args.input.resolve();args.materials=args.materials.resolve();args.output=args.output.resolve()
args.output.mkdir(parents=True,exist_ok=True)
source=json.loads(args.input.read_text())
catalog=json.loads(args.materials.read_text())
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
def B(v):return Vector((v[2],-v[0],v[1]))
def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
palette={'green':(.045,.18,.115,1),'black':(.035,.043,.052,1),'steel':(.46,.53,.56,1),'brass':(.72,.48,.17,1)}
cache={};unknown=set();tex_used={};material_usage={}
def image_node(nodes,links,material,property,colour=True):
    item=material.get('textures',{}).get(property,{})
    tid=item.get('texture')
    if not tid:return None
    texture=catalog['textures'].get(str(tid))
    if not texture or not texture.get('file'):return None
    path=args.materials.parent/texture['file']
    if not path.is_file():raise FileNotFoundError(path)
    tex_used[str(tid)]=str(path)
    node=nodes.new('ShaderNodeTexImage');node.image=bpy.data.images.load(str(path),check_existing=True)
    if not colour:node.image.colorspace_settings.name='Non-Color'
    node.interpolation='Linear';node.extension='REPEAT'
    uv=nodes.new('ShaderNodeTexCoord')
    mapping=nodes.new('ShaderNodeVectorMath');mapping.operation='MULTIPLY_ADD'
    sx,sy=item.get('scale',(1,1));ox,oy=item.get('offset',(0,0))
    mapping.inputs[1].default_value=(sx,sy,1);mapping.inputs[2].default_value=(ox,oy,0)
    links.new(uv.outputs['UV'],mapping.inputs[0]);links.new(mapping.outputs['Vector'],node.inputs['Vector'])
    return node
def material_for(name):
    if name in cache:return cache[name]
    match=re.search(r'native:(\d+)',name)
    mid=match.group(1) if match else next((key for key,m in catalog['materials'].items() if name.replace(' (Instance)','')==m['name']),None)
    if mid=='380':mid=args.body_material
    m=bpy.data.materials.new(name);m.use_nodes=True
    nodes=m.node_tree.nodes;links=m.node_tree.links;bs=nodes.get('Principled BSDF')
    bs.inputs['Roughness'].default_value=.45
    if mid is not None:
        native=catalog['materials'][mid]
        props=native['raw'].get('m_SavedProperties',{})
        floats=dict(props.get('m_Floats',[]));colors=dict(props.get('m_Colors',[]))
        col=colors.get('_Color',dict(r=1,g=1,b=1,a=1))
        rgba=tuple(col[x] for x in ('r','g','b','a'))
        bs.inputs['Base Color'].default_value=rgba
        albedo=image_node(nodes,links,native,'_MainTex')
        if albedo:
            multiply=nodes.new('ShaderNodeMixRGB');multiply.blend_type='MULTIPLY';multiply.inputs[0].default_value=1
            multiply.inputs[2].default_value=rgba;links.new(albedo.outputs['Color'],multiply.inputs[1]);links.new(multiply.outputs[0],bs.inputs['Base Color'])
        metal=image_node(nodes,links,native,'_MetallicGlossMap',False)
        if metal:
            sep=nodes.new('ShaderNodeSeparateColor');links.new(metal.outputs['Color'],sep.inputs[0]);links.new(sep.outputs['Red'],bs.inputs['Metallic'])
            scale=nodes.new('ShaderNodeMath');scale.operation='MULTIPLY';scale.inputs[1].default_value=floats.get('_GlossMapScale',1)
            rough=nodes.new('ShaderNodeMath');rough.operation='SUBTRACT';rough.inputs[0].default_value=1
            links.new(metal.outputs['Alpha'],scale.inputs[0]);links.new(scale.outputs[0],rough.inputs[1]);links.new(rough.outputs[0],bs.inputs['Roughness'])
        else:
            bs.inputs['Metallic'].default_value=floats.get('_Metallic',0)
            bs.inputs['Roughness'].default_value=1-floats.get('_Glossiness',.45)
        if 'glass' in native['name'].lower() or mid=='384':
            bs.inputs['Alpha'].default_value=.22;bs.inputs['Roughness'].default_value=.18
            bs.inputs['Transmission Weight'].default_value=.50
            m.surface_render_method='DITHERED'
        if mid=='403' and albedo:links.new(albedo.outputs['Alpha'],bs.inputs['Alpha'])
        if mid in ('542','651'):
            # Native camera grab-pass and selection highlight quads are shader
            # effects, not opaque locomotive panels in an unselected preview.
            bs.inputs['Alpha'].default_value=0
        material_usage[name]=dict(nativeID=mid,name=native['name'])
    else:
        key=next((key for key in palette if key in name.lower()),None)
        if key:
            bs.inputs['Base Color'].default_value=palette[key]
            bs.inputs['Metallic'].default_value=.75 if key in ('steel','brass') else .3
            material_usage[name]=dict(palette=key)
        else:
            unknown.add(name);bs.inputs['Base Color'].default_value=(1,0,1,1)
            material_usage[name]=dict(unresolved=True)
    cache[name]=m;return m

total=0;all_points=[];normal_modes={};fixture_fallbacks=[]
for entry in source['meshes']:
    vertices=[B(v) for v in entry['vertices']]
    if not all(name in ('native:542','native:651') for name in entry.get('materials',[])):
        used={i for submesh in entry['submeshes'] for i in submesh}
        all_points.extend(vertices[i] for i in used)
    normals=[B(v) for v in entry.get('normals',[])]
    has_normals=len(normals)==len(vertices)
    faces=[];slots=[]
    for slot,indices in enumerate(entry['submeshes']):
        assert len(indices)%3==0,entry['name']
        for i in range(0,len(indices),3):
            a,b,c=indices[i:i+3]
            # Unity-to-Blender conversion changes handedness. With exported
            # normals, also account for native mirrored drivetrain transforms.
            flip=True
            if has_normals:
                face_normal=(vertices[b]-vertices[a]).cross(vertices[c]-vertices[a])
                flip=face_normal.dot(normals[a]+normals[b]+normals[c])<0
            faces.append((a,c,b) if flip else (a,b,c));slots.append(slot)
    mesh=bpy.data.meshes.new(entry['name']);mesh.from_pydata(vertices,[],faces);mesh.update()
    obj=bpy.data.objects.new(entry['name'],mesh);bpy.context.collection.objects.link(obj)
    names=entry.get('materials',[]) or ['missing']
    if args.pilot_fixture_fallback and entry['name'] in ('s282a_pilot_frame','s282a_pilot_tubes') and names==['missing']:
        names=['native:380'];fixture_fallbacks.append(entry['name'])
    for name in names:mesh.materials.append(material_for(name))
    for poly,slot in zip(mesh.polygons,slots):poly.material_index=min(slot,len(names)-1);poly.use_smooth=True
    uv=entry.get('uv',[])
    if len(uv)==len(vertices):
        layer=mesh.uv_layers.new(name='Exact Unity UV')
        for poly in mesh.polygons:
            for loop in poly.loop_indices:layer.data[loop].uv=uv[mesh.loops[loop].vertex_index]
    if has_normals:
        mesh.normals_split_custom_set_from_vertices(normals)
        normal_modes[entry['name']]='exported native normals'
    else:
        bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free()
        normal_modes[entry['name']]='recomputed on source split vertices'
    total+=len(faces)

scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=args.samples;scene.cycles.use_denoising=True
scene.render.resolution_x=args.width;scene.render.resolution_y=round(args.width*1050/1800);scene.render.resolution_percentage=100
scene.view_settings.view_transform='AgX';scene.view_settings.look='AgX - Medium High Contrast'
world=bpy.data.worlds.new('Native fit studio');world.use_nodes=True;scene.world=world
world.node_tree.nodes['Background'].inputs[0].default_value=(.22,.25,.28,1)
world.node_tree.nodes['Background'].inputs[1].default_value=.7
zlo=min(v.x for v in all_points);zhi=max(v.x for v in all_points)
ylo=min(v.z for v in all_points);yhi=max(v.z for v in all_points)
zc=(zlo+zhi)/2;yc=(ylo+yhi)/2
floor_mat=bpy.data.materials.new('Studio background');floor_mat.diffuse_color=(.16,.18,.21,1)
bpy.ops.mesh.primitive_plane_add(size=100,location=(zc,0,min(-.07,ylo-.03)))
floor=bpy.context.object;floor.name='Offline studio floor';floor.data.materials.append(floor_mat)
def area(name,loc,power,size):
    data=bpy.data.lights.new(name,'AREA');data.energy=power;data.shape='DISK';data.size=size
    obj=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(obj);obj.location=B(loc)
    obj.rotation_euler=(B((0,1.7,zc))-obj.location).to_track_quat('-Z','Y').to_euler()
area('Studio key',(6,11,zc+1),2700,8);area('Studio fill',(-6,6,zc-2),1900,7);area('Studio rim',(1,9,zhi+3),2500,6)
data=bpy.data.cameras.new('Native fit camera');camera=bpy.data.objects.new('Native fit camera',data);bpy.context.collection.objects.link(camera);scene.camera=camera
data.type='ORTHO'
def emission(name,colour):
    m=bpy.data.materials.new(name);m.use_nodes=True;n=m.node_tree.nodes;n.clear();e=n.new('ShaderNodeEmission');e.inputs[0].default_value=colour;o=n.new('ShaderNodeOutputMaterial');m.node_tree.links.new(e.outputs[0],o.inputs[0]);return m
labelmat=emission('Evidence label',(0.88,.93,.97,1));panelmat=emission('Evidence label background',(.035,.045,.055,1))
def overlay(text,name):
    font=bpy.data.curves.new(name,'FONT');font.body=text;font.size=.135;font.extrude=0
    o=bpy.data.objects.new(name,font);bpy.context.collection.objects.link(o);o.parent=camera;o.data.materials.append(labelmat);return o
label=args.label+('\nFixture-only fallback: two missing pilot bindings shown with native 380' if fixture_fallbacks else '')
heading=overlay(label,'Evidence heading')
footer=overlay(args.caption,'Evidence scope')
def panel(name):
    mesh=bpy.data.meshes.new(name);mesh.from_pydata([(-.5,-.5,0),(.5,-.5,0),(.5,.5,0),(-.5,.5,0)],[],[(0,1,2,3)])
    obj=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(obj);obj.parent=camera;obj.data.materials.append(panelmat);return obj
top_panel=panel('Evidence heading panel');bottom_panel=panel('Evidence scope panel')
def position_labels(scale):
    height=scale*scene.render.resolution_y/scene.render.resolution_x
    heading.location=(-scale/2+scale*.014,height/2-scale*.022,-1)
    footer.location=(-scale/2+scale*.014,-height/2+scale*.009,-1)
    heading.data.size=scale/100;footer.data.size=scale/117
    top_height=scale*(.044 if fixture_fallbacks else .030)
    top_panel.location=(0,height/2-top_height/2,-1.04);top_panel.scale=(scale,top_height,1)
    bottom_height=scale*.026
    bottom_panel.location=(0,-height/2+bottom_height/2,-1.04);bottom_panel.scale=(scale,bottom_height,1)
renders=[]
def render(view,loc,target,scale):
    camera.location=B(loc);camera.rotation_euler=(B(target)-camera.location).to_track_quat('-Z','Y').to_euler();data.ortho_scale=scale
    position_labels(scale)
    scene.render.filepath=str(args.output/('native_fit_'+view+('_370' if args.body_material=='370' else '')+'.png'))
    bpy.ops.render.render(write_still=True);renders.append(scene.render.filepath)
scale=max((zhi-zlo)*1.10,(yhi-ylo)*scene.render.resolution_x/scene.render.resolution_y*1.24)
for view in args.views.split(','):
    if view=='side':render(view,(16,yc,zc),(0,yc,zc),scale)
    elif view=='three_quarter':render(view,(13,yc+6,zc+11),(0,yc,zc),scale*1.02)
    elif view in ('front','rear'):render(view,(0,yc,zc+(20 if view=='front' else -20)),(0,yc,zc),(yhi-ylo)*2.16)
    elif view=='rear_quarter':render(view,(-13,yc+6,zc-13),(0,yc,zc),scale)
    elif view=='nose':render(view,(16,2.0,8.7),(0,2.0,8.7),8.45)
    elif view=='cab_detail':render(view,(12,3.15,-4.6),(0,2,-2.1),7.9)
    elif view=='detail':render(view,(10,4.2,8.0),(0,2.1,5.52603173),5.0)
    # Front cylinder / running-board / smokebox junction (James, 23 Nov 2026 polish).
    elif view=='front_detail':render(view,(7.5,3.6,14.5),(.9,1.8,9.4),4.2)
    elif view=='motion_detail':render(view,(8.5,2.2,6.0),(.9,1.7,7.4),4.6)
    # Chassis underside between the carrying trucks (24 Nov 2026).
    elif view=='chassis_detail':render(view,(9.0,1.0,6.4),(.6,.9,6.4),9.0)
    elif view=='suspension_detail':render(view,(5.5,.35,3.2),(.6,.7,7.2),4.6)
    else:raise ValueError('Unknown view '+view)
report=dict(scope='Actual Unity fixture geometry/UV/material bindings, rendered in Blender; no gameplay acceptance',
    sourceScope=source.get('scope'),input=str(args.input),inputSHA256=sha(args.input),
    materials=str(args.materials),materialsSHA256=sha(args.materials),nativeBodyMaterial=args.body_material,
    meshCount=len(source['meshes']),triangles=total,materialsUsed=material_usage,texturesRead=tex_used,
    unresolvedMaterials=sorted(unknown),normalModes=normal_modes,renders=renders,
    fixtureMaterialFallbacks=fixture_fallbacks,
    transparentNativeEffectMaterials=['542 camera grab-pass','651 selection highlight'],
    limits='Native albedo/tint and metallic-smoothness maps are used. Unity packed normal/detail layers, wetness, wear and shader response are not reproduced. No native geometry or texture is written to source assets.')
(args.output/('render_receipt_370.json' if args.body_material=='370' else 'render_receipt.json')).write_text(json.dumps(report,indent=2))
print(json.dumps({key:report[key] for key in ('meshCount','triangles','unresolvedMaterials','renders')},indent=2))
