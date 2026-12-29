"""Open a static copy of the exact shipped batches in Blender, in metres.
blender --background --factory-startup -P Tools/inspect_town.py -- Assets/Game Town.blend
"""
import bpy
import gzip
import math
import os
import sys
import struct
import numpy as np
from mathutils import Vector

game,dest=sys.argv[sys.argv.index("--")+1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
scene=bpy.context.scene
scene.name="01 • Streets"
plan=bpy.data.scenes.new("02 • Miniatures")
material=bpy.data.materials.new("Dyes")
material.use_nodes=True
bsdf=material.node_tree.nodes.get('Principled BSDF')
vc=material.node_tree.nodes.new('ShaderNodeVertexColor')
vc.layer_name='Paint'
material.node_tree.links.new(vc.outputs[0],bsdf.inputs['Base Color'])
bsdf.inputs['Roughness'].default_value=.73

def collection(name,hidden=False):
    c=bpy.data.collections.new(name)
    scene.collection.children.link(c)
    c.hide_viewport=c.hide_render=hidden
    return c

street=collection('Around town')
homes=collection('Exteriors')
rooms=collection('Cutaways',True)
kitchen=collection('Loose kitchen props and residents at origin',True)

def build(name,rows,tri):
    # Unity east/up/north -> Blender east/north/up. Recover outward winding
    # from the shipping normals, including the two-sided leaf surfaces.
    xyz=rows['pos'][:,[0,2,1]].copy()*.01
    norm=rows['n'][:,[0,2,1]].copy()
    a,b,c=tri.T
    cross=np.cross(xyz[b]-xyz[a],xyz[c]-xyz[a])
    backwards=(cross*norm[a]).sum(axis=1)<0
    tri[backwards]=tri[backwards,::-1]
    m=bpy.data.meshes.new(name)
    m.vertices.add(len(rows))
    m.vertices.foreach_set('co',xyz.astype('f').ravel())
    m.loops.add(tri.size)
    m.loops.foreach_set('vertex_index',tri.ravel())
    m.polygons.add(len(tri))
    m.polygons.foreach_set('loop_start',np.arange(0,tri.size,3,dtype='i'))
    m.polygons.foreach_set('use_smooth',np.ones(len(tri),dtype=bool))
    m.update(calc_edges=True)
    m.materials.append(material)
    colors=m.color_attributes.new(name="Paint",type="BYTE_COLOR",domain="POINT")
    rgba=rows['col'].astype('f')/255.0
    rgba[:,3]=1
    colors.data.foreach_set("color_srgb",rgba.ravel())
    m.normals_split_custom_set_from_vertices(norm.tolist())
    ob=bpy.data.objects.new(name,m)
    group=street
    if name.startswith('Shell '):group=homes
    if name.startswith('Room ') or name=='Upstairs':group=rooms
    if name.startswith('Supper/'):
        group=kitchen
    if name=='Town miniatures':group=plan.collection
    group.objects.link(ob)
    if group==kitchen:ob.hide_set(True)

with gzip.open(os.path.join(game,"World","Mayapur.bytes"),'rb') as src:
    assert src.read(4)==b'MW3C'
    def count():return struct.unpack('<i',src.read(4))[0]
    for stride in [20,20,16]:src.read(stride*count())
    dtype=np.dtype([('pos','<f4',(3,)),('n','<f4',(3,)),('col','u1',(4,))])
    for i in range(count()):
        name=src.read(src.read(1)[0]).decode('ascii')
        nv,ni=count(),count()
        rows=np.frombuffer(src.read(nv*28),dtype)
        tri=np.frombuffer(src.read(ni*4),'<i4').copy().reshape((-1,3))
        build(name,rows,tri)

def camera(owner,label,target,pitch,width,main=False):
    obj=bpy.data.objects.new(label,bpy.data.cameras.new(label))
    owner.collection.objects.link(obj)
    obj.data.type='ORTHO'
    obj.data.ortho_scale=width
    obj.location=Vector(target)+Vector((0,-math.cos(pitch),math.sin(pitch)))*120
    obj.rotation_euler=(Vector(target)-obj.location).to_track_quat('-Z','Y').to_euler()
    obj.data.clip_end=400
    if main:owner.camera=obj
    return obj

for sc in [scene,plan]:
    sc.render.engine='BLENDER_WORKBENCH'
    sc.display.shading.color_type='VERTEX'
    sc.display.shading.show_cavity=True
    sc.display.shading.cavity_type='WORLD'
    sc.view_settings.view_transform='Standard'
    sc.render.resolution_x=1672
    sc.render.resolution_y=941
    sc.render.resolution_percentage=100
camera(scene,"Two Front Doors",(8.6,-14.9,1.65),math.radians(27),19,True)
camera(scene,"Walkable layout",(0,-34,1.2),math.radians(45),111)
camera(scene,"Bamboo crossing",(-22.6,6.5,1.65),math.radians(27),15.8)
camera(scene,"Art house",(20.35,-44.8,1.3),math.radians(27),12)
camera(scene,"Rose garden",(-20.45,-38.4,1.27),math.radians(27),15.3)
cam=camera(plan,"Little Town",(8.36,-4.705*10.5/5.6,0),math.asin(5.6/10.5),16.72,True)
cam.data.show_background_images=True
bg=cam.data.background_images.new()
bg.image=bpy.data.images.load(os.path.abspath(os.path.join(game,'Art','town.png')))
bg.image.pack()
bg.alpha=1
bg.display_depth='BACK'
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type!='VIEW_3D':continue
        v=area.spaces.active
        v.overlay.show_overlays=False
        v.shading.color_type='VERTEX'
        v.shading.show_cavity=True
        v.shading.cavity_type='WORLD'
        v.region_3d.view_perspective='CAMERA'
        v.region_3d.view_camera_zoom=6
print('Scenes:',[(s.name,len(s.objects)) for s in bpy.data.scenes])
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(dest),compress=True)
