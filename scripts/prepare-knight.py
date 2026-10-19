"""Blender background script: optimize and skin the supplied static armor.
Usage: blender --background --python scripts/prepare-knight.py -- source.fbx texture.jpeg output-folder
The source FBX and original texture are never modified.
"""
import bpy, sys, math, json, hashlib
from pathlib import Path
from mathutils import Vector, Matrix

source, texture, destination=map(Path,sys.argv[sys.argv.index('--')+1:])
destination.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.ops.import_scene.fbx(filepath=str(source))
objects=[o for o in bpy.context.scene.objects if o.type=='MESH']
for o in objects:o.select_set(True)
bpy.context.view_layer.objects.active=objects[0]
if len(objects)>1:bpy.ops.object.join()
mesh=bpy.context.object
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
# Supplied scan faces +X; make it face Blender -Y, with feet at zero and unit height.
rotation=Matrix.Rotation(-math.pi/2,4,'Z')
coords=[rotation@v.co for v in mesh.data.vertices]
low=Vector([min(v[i] for v in coords) for i in range(3)]);high=Vector([max(v[i] for v in coords) for i in range(3)])
offset=Vector(((low.x+high.x)/2,(low.y+high.y)/2,low.z));height=high.z-low.z
for v,c in zip(mesh.data.vertices,coords):v.co=(c-offset)/height
before=len(mesh.data.polygons)
modifier=mesh.modifiers.new('Preserve silhouette and UV detail','DECIMATE');modifier.ratio=min(1,110000/max(1,before));modifier.use_collapse_triangulate=True
bpy.ops.object.modifier_apply(modifier=modifier.name)
mesh.name='RustySpikeArmor'
for p in mesh.data.polygons:p.use_smooth=True
mat=bpy.data.materials.new('RustyArmor');mat.use_nodes=True
nodes=mat.node_tree.nodes;image=nodes.new('ShaderNodeTexImage');image.image=bpy.data.images.load(str(texture));image.image.filepath='//armor-basecolor.jpeg'
mat.node_tree.links.new(image.outputs['Color'],nodes.get('Principled BSDF').inputs['Base Color']);nodes.get('Principled BSDF').inputs['Roughness'].default_value=.68;nodes.get('Principled BSDF').inputs['Metallic'].default_value=.65
mesh.data.materials.clear();mesh.data.materials.append(mat)

bones=[('hips',(0,0,.49),(0,0,.58),None),('spine',(0,0,.58),(0,0,.69),'hips'),('chest',(0,0,.69),(0,0,.81),'spine'),('head',(0,0,.84),(0,0,.97),'chest')]
for sign,label in [(1,'L'),(-1,'R')]:
    bones += [('upperArm.'+label,(sign*.176,0,.77),(sign*.222,0,.605),'chest'),
              ('forearm.'+label,(sign*.222,0,.605),(sign*.252,-.006,.456),'upperArm.'+label),
              ('hand.'+label,(sign*.252,-.006,.456),(sign*.267,-.025,.386),'forearm.'+label),
              ('thigh.'+label,(sign*.093,0,.485),(sign*.105,-.006,.273),'hips'),
              ('shin.'+label,(sign*.105,-.006,.273),(sign*.111,0,.065),'thigh.'+label),
              ('foot.'+label,(sign*.111,0,.065),(sign*.111,-.105,.037),'shin.'+label)]
armature=bpy.data.armatures.new('VigilSkeleton');rig=bpy.data.objects.new('KnightRig',armature);bpy.context.collection.objects.link(rig)
bpy.context.view_layer.objects.active=rig;bpy.ops.object.mode_set(mode='EDIT')
for name,head,tail,parent in bones:
    b=armature.edit_bones.new(name);b.head=head;b.tail=tail
    if parent:b.parent=armature.edit_bones[parent]
bpy.ops.object.mode_set(mode='OBJECT')
bpy.ops.object.select_all(action='DESELECT');mesh.select_set(True);rig.select_set(True);bpy.context.view_layer.objects.active=rig
bpy.ops.object.parent_set(type='ARMATURE_AUTO')
missing=sum(1 for vertex in mesh.data.vertices if not vertex.groups)
if missing:raise RuntimeError(f'Bone heat left {missing} unweighted vertices; review before exporting')
bpy.ops.export_scene.fbx(filepath=str(destination/'RustyKnight.fbx'),use_selection=True,object_types={'MESH','ARMATURE'},add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y',path_mode='STRIP',use_mesh_modifiers=True)
import shutil
shutil.copyfile(texture,destination/'armor-basecolor.jpeg')
info={'source':source.name,'source_sha256':hashlib.sha256(source.read_bytes()).hexdigest(),'original_triangles':before,'triangles':len(mesh.data.polygons),'vertices':len(mesh.data.vertices),'bones':[b[0] for b in bones]}
(destination/'preparation.json').write_text(json.dumps(info,indent=2));print('ARMOR_PREPARED',json.dumps(info))
