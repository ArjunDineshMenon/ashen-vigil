"""Author the Gatekeeper's original carved skull in Blender; no external model assets.
blender --background --python scripts/sculpt-gatekeeper.py -- output-directory
"""
import bpy, bmesh, math, sys, random
from pathlib import Path
from mathutils import Vector
random.seed(731)
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)

def ellipsoid(name,center,scale,segments=48,rings=32):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments,ring_count=rings,location=center)
    ob=bpy.context.object;ob.name=name;ob.scale=scale
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    return ob
def select(ob):
    bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);bpy.context.view_layer.objects.active=ob
def join(objects,name):
    bpy.ops.object.select_all(action='DESELECT')
    for ob in objects:ob.select_set(True)
    bpy.context.view_layer.objects.active=objects[0];bpy.ops.object.join();objects[0].name=name;return objects[0]
def cut(ob,cutter):
    select(ob);m=ob.modifiers.new('Carved cavity','BOOLEAN');m.operation='DIFFERENCE';m.object=cutter;m.solver='EXACT'
    bpy.ops.object.modifier_apply(modifier=m.name);bpy.data.objects.remove(cutter,do_unlink=True)
def curve(name,points,radius):
    c=bpy.data.curves.new(name,'CURVE');c.dimensions='3D';c.resolution_u=18;c.bevel_depth=radius;c.bevel_resolution=3
    sp=c.splines.new('BEZIER');sp.bezier_points.add(len(points)-1)
    for bp,p in zip(sp.bezier_points,points):bp.co=p;bp.handle_left_type=bp.handle_right_type='AUTO'
    o=bpy.data.objects.new(name,c);bpy.context.collection.objects.link(o);select(o);bpy.ops.object.convert(target='MESH');return bpy.context.object

# Fuse asymmetrical cranial plates, frontal ridge and protruding maxilla before carving.
parts=[ellipsoid('Cranium',(0,.035,.22),(.43,.40,.43)),ellipsoid('Occipital',(.025,.22,.26),(.32,.33,.32)),ellipsoid('Maxilla',(0,-.43,-.105),(.255,.29,.215))]
for sign in [-1,1]:
    parts.append(ellipsoid('Cheek arch',(sign*.32,-.255,-.005),(.115,.18,.24)))
    ridge=ellipsoid('Brow',(sign*.19,-.365,.29),(.23,.115,.08));ridge.rotation_euler.y=sign*.20;parts.append(ridge)
skull=join(parts,'Cranium');select(skull)
remesh=skull.modifiers.new('Fused cranial structure','REMESH');remesh.mode='VOXEL';remesh.voxel_size=.0105;bpy.ops.object.modifier_apply(modifier=remesh.name)
smooth=skull.modifiers.new('Eroded bone','SMOOTH');smooth.factor=.8;smooth.iterations=3;bpy.ops.object.modifier_apply(modifier=smooth.name)
for sign in [-1,1]:
    socket=ellipsoid('Socket cutter',(sign*.19,-.405,.15),(.145,.33,.15));socket.rotation_euler.y=sign*.18;cut(skull,socket)
    # Hollow temporal recesses make the cheekbone silhouette read as a skull, not a mask.
    cut(skull,ellipsoid('Temporal cavity',(sign*.355,-.10,.08),(.095,.15,.13)))
cut(skull,ellipsoid('Nasal cavity',(0,-.62,-.045),(.080,.24,.13)))
cut(skull,ellipsoid('Open palate',(0,-.33,-.28),(.19,.25,.125)))
# Fractures cut into the brow and crown rather than painted cartoon outlines.
for i in range(5):
    x=-.27+i*.13
    fissure=curve('Fracture',[(x,-.28,.69),(x+.035,-.36,.53),(x-.018,-.39,.43)],.006)
    cut(skull,fissure)
select(skull);texture=bpy.data.textures.new('Mineral pitting',type='CLOUDS');texture.noise_scale=.042;texture.noise_depth=2
displace=skull.modifiers.new('Pitted burial bone','DISPLACE');displace.texture=texture;displace.strength=.008;displace.mid_level=.5;bpy.ops.object.modifier_apply(modifier=displace.name)
dec=skull.modifiers.new('Runtime surface','DECIMATE');dec.ratio=.64;bpy.ops.object.modifier_apply(modifier=dec.name)
for p in skull.data.polygons:p.use_smooth=True

jawparts=[curve('Mandible',[(-.29,-.02,-.12),(-.29,-.20,-.38),(-.17,-.59,-.49),(0,-.64,-.52),(.17,-.59,-.49),(.29,-.20,-.38),(.29,-.02,-.12)],.057)]
teeth=[]
for lower in [False,True]:
    for i in range(11):
        x=(i-5)*.037;length=.08+random.random()*.07
        if i in [1,9]:length*=1.55
        y=-.62+abs(x)*.20;z=-.245 if not lower else -.47
        bpy.ops.mesh.primitive_cone_add(vertices=12,radius1=.006 if lower else .020,radius2=.020 if lower else .006,depth=length,location=(x,y,z+(length/2 if lower else -length/2)))
        ob=bpy.context.object;ob.name='Mandible tooth' if lower else 'Fang';ob.rotation_euler.y=random.uniform(-.15,.15)
        (jawparts if lower else teeth).append(ob)
jaw=join(jawparts,'Mandible');upper=join(teeth,'Fangs')
for sign in [-1,1]:
    # Deep sockets remain hollow; tiny recessed embers are separate emissive pieces.
    ellipsoid('Eye'+str(sign),(sign*.19,-.235,.14),(.025,.019,.038),24,16)

# UVs are kept for later artist texture painting; runtime uses object-space triplanar detail.
for ob in list(bpy.context.scene.objects):
    if ob.type!='MESH':continue
    select(ob);bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=1.15,island_margin=.015);bpy.ops.object.mode_set(mode='OBJECT')
    for p in ob.data.polygons:p.use_smooth=True
    # Export facing camera -Z after Unity's FBX coordinate conversion.
    for v in ob.data.vertices:v.co.y=-v.co.y
    bm=bmesh.new();bm.from_mesh(ob.data);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(ob.data);bm.free()
# Bake real cavity occlusion into the skull UVs so sockets and fractures have depth in Unity.
select(skull);mat=bpy.data.materials.new('SkullCavity');mat.use_nodes=True;skull.data.materials.clear();skull.data.materials.append(mat)
image=bpy.data.images.new('GatekeeperCavity',width=1024,height=1024,alpha=False);image.colorspace_settings.name='Non-Color'
node=mat.node_tree.nodes.new('ShaderNodeTexImage');node.image=image;mat.node_tree.nodes.active=node
bpy.context.scene.render.engine='CYCLES';bpy.context.scene.cycles.samples=32;bpy.context.scene.render.bake.margin=8
bpy.ops.object.bake(type='AO');image.filepath_raw=str(out/'GatekeeperCavity.png');image.file_format='PNG';image.save();image.pack()
bpy.ops.wm.save_as_mainfile(filepath=str(out/'GatekeeperSkull.blend'))
bpy.ops.export_scene.fbx(filepath=str(out/'GatekeeperSkull.fbx'),use_selection=False,object_types={'MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',bake_anim=False)
print('GATEKEEPER_SKULL_COMPLETE',sum(len(o.data.polygons) for o in bpy.context.scene.objects if o.type=='MESH'))
