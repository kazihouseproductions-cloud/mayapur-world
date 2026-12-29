"""Run Blender 4.3 in background with the original Mayapur-friends.blend from the camera study.
blender -b Mayapur-friends.blend -P Tools/export_friends.py -- Assets/Game/Actors
This does not save the study. Coordinates are relative to Sheela's measured height.
"""
import sys, math, struct, os
import bpy
from mathutils import Vector, Matrix

directory = sys.argv[sys.argv.index('--')+1]
os.makedirs(directory, exist_ok=True)
az = math.radians(31)
right = Vector((math.cos(az), math.sin(az), 0))
depth = Vector((-math.sin(az), math.cos(az), 0))
unit = .26*103/175

def swizzle(p):
    return (p.dot(right), p.z, p.dot(depth))

def make_colour(o, mesh):
    m = o.active_material
    if not m:
        return lambda i:(.7,.45,.12)
    if m.use_nodes:
        nodes = {n.type:n for n in m.node_tree.nodes}
        if 'MIX_RGB' in nodes:
            band = mesh.attributes[nodes['ATTRIBUTE'].attribute_name].data
            a,b = [nodes['MIX_RGB'].inputs[i].default_value[:] for i in [1,2]]
            lo,hi = [nodes['MAP_RANGE'].inputs[i].default_value for i in [1,2]]
            def sample(i):
                f = min(1,max(0,(band[i].value-lo)/(hi-lo)))
                return [x*(1-f)+y*f for x,y in zip(a,b)]
            return sample
    return lambda i:m.diffuse_color

def srgb(x):
    return round(255*min(1,max(0,12.92*x if x<.0031308 else 1.055*x**(1/2.4)-.055)))

def part(ob):
    n=ob.name
    if n.startswith(('Foot','Leg')): return 1+int('.001' in n)
    if n.startswith(('Paddle','Sleeve','Arm')): return 3+int('.001' in n)
    if n.startswith(('Otter tail','Tail tip')):return 5
    return 0

def export(root, filename):
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    origin = root.matrix_world.translation.copy()
    origin.z = .00039
    groups={}
    for o in root.children_recursive:
        if o.type not in ('MESH','CURVE','SURFACE') or o.hide_render: continue
        a=o.evaluated_get(dg)
        m=a.to_mesh(preserve_all_data_layers=True,depsgraph=dg)
        if len(m.vertices)==0: continue
        m.calc_loop_triangles()
        trans=a.matrix_world
        normals=trans.to_3x3().inverted().transposed()
        verts,indices=groups.setdefault(part(o) if root.name=='Visiting friend' else 0, (bytearray(),[]))
        offset=len(verts)//28
        col=make_colour(o,m)
        for v in m.vertices:
            p=swizzle((trans@v.co-origin)/unit)
            n=swizzle((normals@v.normal).normalized())
            rgb=[srgb(x) for x in col(v.index)[:3]]
            verts.extend(struct.pack('<6f4B', *p,*n,*rgb,255))
        for tri in m.loop_triangles:indices.extend(offset+i for i in tri.vertices)
        a.to_mesh_clear()
    with open(os.path.join(directory,filename+'.bytes'),'wb') as f:
        f.write(b'MW01')
        f.write(struct.pack('<i',len(groups)))
        for key,(verts,ids) in sorted(groups.items()):
            f.write(struct.pack('<iii',key,len(verts)//28,len(ids)))
            f.write(verts)
            f.write(struct.pack('<%di'%len(ids),*ids))
    print('EXPORT',filename, sum(len(x[1])//3 for x in groups.values()), 'faces')

for name in ['Sheela','Baagh','Chiku','Kumira']:
    export(bpy.data.objects[name],name)
def shape_tail(root):
    # One soft taper. The broad base grows out of the shorts just under the
    # pack and curves upwards clear of the heels. No ball on the tip.
    original=next(o for o in root.children if o.name.startswith('Otter tail'))
    cocoa=original.active_material
    for obj in root.children:
        if obj.name.startswith(('Otter tail','Tail tip')):
            obj.hide_render=True
    controls=[Vector(p) for p in [(.030,.002,.079),(.077,.000,.063),
                                   (.121,.005,.065),(.135,.018,.127)]]
    a,b,c,d=controls
    v=[];indices=[]
    rings=26;count=16
    for j in range(rings+1):
        t=j/rings;u=1-t
        center=u**3*a+3*u*u*t*b+3*u*t*t*c+t**3*d
        tangent=(u*u*(b-a)+2*u*t*(c-b)+t*t*(d-c)).normalized()
        side=tangent.cross(Vector((0,1,0))).normalized()
        other=tangent.cross(side)
        r=(.033-.015*t)*math.sqrt(max(0,1-max(0,(t-.81)/.19)**2))
        for k in range(count):
            angle=k*math.tau/count
            v.append(center+r*(side*math.cos(angle)+other*math.sin(angle)*.89))
            if j:
                prev=(j-1)*count
                i=prev+k;m=prev+(k+1)%count
                indices.append((i,m,m+count,i+count))
    mesh=bpy.data.meshes.new('Soft tapered tail')
    mesh.from_pydata(v,[],indices)
    mesh.update()
    tail=bpy.data.objects.new('Otter tail | curved',mesh)
    bpy.context.scene.collection.objects.link(tail)
    tail.parent=root
    mesh.materials.append(cocoa)

otter=bpy.data.objects['Visiting friend']
shape_tail(otter)
export(otter,'Visitor')
# The scale reference shows the visitor from behind. Add a second forward pose
# for southbound walking, keeping the nose and smile on opposite cheeks.
otter.rotation_euler.z=math.radians(121)
def dot(name,pos,scale,rgb):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=20,ring_count=12)
    o=bpy.context.object
    o.name=name
    o.parent=otter
    o.location=pos
    o.scale=scale
    mat=bpy.data.materials.new(name)
    mat.diffuse_color=(*rgb,1)
    o.data.materials.append(mat)
for y in [-.033,.033]:
    dot('White',(-.101,y,.274),(.011,.029,.034),(.99,.94,.84))
    dot('Eye',(-.110,y-.002,.274),(.009,.019,.023),(.037,.013,.006))
    dot('Catchlight',(-.118,y+.003,.283),(.003,.004,.004),(1,1,1))
nose=bpy.data.objects['Nose at the edge']
nose.location=(-.076,-.101,.232)
for i in range(12):
    t=i/11
    y=.037+.036*t
    z=.213+.006*(t-.25)**2*2
    x=-.014-.099*math.sqrt(1-(y/.129)**2-((z-.23)/.061)**2)
    dot('Grin',(x,y,z),(.0022,.0022,.0022),(.055,.019,.010))
export(otter,'VisitorFront')
