"""Rebuild the cast in Blender 4.3. No source .blend or plug-ins are required.
blender --background --factory-startup -P Tools/model_cast.py -- Assets/Game/Actors [Cast.blend]

Units are hundredths of one Sheela. +Y faces us, +Z is up. The rig IDs,
eye line and neck height correspond to FriendModel.cs. The optional studio
file keeps named objects and separate face shapes for adjustments.
"""
import bpy, math, sys, os, struct
from math import sin, cos, pi, tau, radians, sqrt
from mathutils import Vector as V, Matrix
from collections import defaultdict
from functools import lru_cache

args = sys.argv[sys.argv.index("--")+1:]
os.makedirs(args[0], exist_ok=True)
studio = len(args)>1
if studio:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene
    paint=bpy.data.materials.new("Mayapur • Hand painted")
    paint.use_nodes=True
    bsdf=paint.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Roughness"].default_value=.65
    col=paint.node_tree.nodes.new("ShaderNodeVertexColor")
    col.layer_name="Paint"
    paint.node_tree.links.new(col.outputs[0],bsdf.inputs["Base Color"])

labels=["Outfit","Left leg","Right leg","Left arm","Right arm","Tail","Head","Expression"]
ink="391E22"
ivory="FFFFF4"
sun="FFBB27"
fur="9E482A"
tan="FFCE98"
red="F94113"
orange="FF790D"
jade="008756"
green="098454"
denim="347AC8"
batches=defaultdict(lambda:(bytearray(),[]))
part=0
eye_z=[66,55,66,68,65,65]
neck=[63,54,65,64,65,65]
slots=[-2.0,-.90,.23,1.53,2.73,3.84]

def actor(i,name):
    global current,root,colgroup,groups,part,idx,partname
    current=name
    idx=i
    part=0
    partname="Body"
    batches.clear()
    if studio:
        colgroup=bpy.data.collections.new(name)
        scene.collection.children.link(colgroup)
        groups={}
        root=bpy.data.objects.new(name,None)
        root.empty_display_size=.06
        colgroup.objects.link(root)
        root.location.x=slots[i]

def joint(i,name):
    global part,partname
    part=i
    partname=name

@lru_cache(None)
def rgb(c):
    return bytes.fromhex(c)

def emit(vertices,indices,c,name=None):
    data,ids=batches[part]
    off=len(data)//28
    base=rgb(c)
    pts=[]
    angle=radians(16 if idx!=4 else 4) if part>=6 else 0
    co,si=cos(angle),sin(angle)
    h=neck[idx]
    for p,n in vertices:
        x,y,z=p
        nx,ny,nz=n
        y,z=co*y-si*(z-h),h+si*y+co*(z-h)
        ny,nz=co*ny-si*nz,si*ny+co*nz
        data.extend(struct.pack('<6f',x*.01,z*.01,-y*.01,nx,nz,-ny)+base+b'\xff')
        if studio: pts.append((x*.01,-y*.01,z*.01))
    ids.extend([i+off for i in indices])
    if not studio:return
    if part not in groups:
        g=groups[part]=bpy.data.objects.new(labels[part],None)
        colgroup.objects.link(g)
        g.parent=root
        g.empty_display_size=.023
        g.location.z=([0,.21,.21,.397,.397,.195,neck[idx]/100,eye_z[idx]/100])[part]
    m=bpy.data.meshes.new(name or partname)
    # Choose the outward winding for Blender. The runtime uses two-sided surfaces.
    faces=[]
    for k in range(0,len(indices),3):
        a,b,d=indices[k:k+3]
        p,q,r=[V(vertices[j][0]) for j in (a,b,d)]
        normal=(q-p).cross(r-p)
        if normal.length_squared < .0000000001:continue
        faces.append((a,d,b) if normal.dot(V(vertices[b][1]))>=0 else (a,b,d))
    m.from_pydata(pts,[],faces)
    m.update()
    ob=bpy.data.objects.new(name or partname,m)
    colgroup.objects.link(ob)
    ob.parent=groups[part]
    ob.location=-groups[part].location
    m.materials.append(paint)
    cp=m.color_attributes.new(name="Paint",type="BYTE_COLOR",domain="POINT")
    cp.data.foreach_set("color_srgb",[*(x/255 for x in base),1.0]*len(pts))
    m.polygons.foreach_set('use_smooth',[True]*len(m.polygons))

def finish():
    with open(os.path.join(args[0],current+".bytes"),'wb') as f:
        f.write(b'MW01'+struct.pack('<i',len(batches)))
        for k,(buf,ix) in sorted(batches.items()):
            f.write(struct.pack('<iii',k,len(buf)//28,len(ix)))
            f.write(buf)
            f.write(struct.pack('<%di'%len(ix),*ix))
    print(current, sum(len(i)//3 for _,i in batches.values()),'faces')

def sp(x,e):
    return math.copysign(abs(x)**e,x)

def grid(rows,c,label=None,invert=False):
    n=len(rows[0])
    verts=[];ids=[]
    for j,row in enumerate(rows):
        for k,v in enumerate(row):
            slope=rows[min(len(rows)-1,j+1)][k]-rows[max(j-1,0)][k]
            across=row[(k+1)%n]-row[k-1]
            normal=across.cross(slope).normalized()
            if invert:normal=-normal
            verts.append((v,normal))
            if j:
                a=(j-1)*n+k;b=(j-1)*n+((k+1)%n)
                ids.extend((a,b,b+n,a,b+n,a+n))
    emit(verts,ids,c,label)

def blob(p,s,c,angle=0,n=16,ex=1,axis=None,name=None):
    tr=Matrix.Rotation(radians(angle),3,'Y') if not axis else V((0,0,1)).rotation_difference(V(axis).normalized()).to_matrix()
    cen=V(p); rows=[]
    x,y,z=s
    for j in range(n//2+1):
        a=(j/(n//2)-.5)*(pi-.001)
        r=sp(cos(a),ex)
        row=[cen+tr@V((x*r*sp(cos(b*tau/n),ex),y*r*sp(sin(b*tau/n),ex),z*sp(sin(a),ex))) for b in range(n)]
        rows.append(row)
    grid(rows,c,name)

def profile(rows,c,n=32,ex=1,name=None):
    rings=[]
    for z,w,d,*center in rows:
        x,y=center if center else (0,0)
        rings.append([V((x+w*sp(cos(i*tau/n),ex),y+d*sp(sin(i*tau/n),ex),z)) for i in range(n)])
    grid(rings,c,name)

def stem(points,c,n=12,steps=3,name=None):
    # Variable-width Catmull-Rom sweep, also used for the otter's tail.
    rows=[];pts=[V(p) for p in points]
    pts=[pts[0]]+pts+[pts[-1]]
    u=None
    for j in range(len(pts)-3):
        a,b,d,e=pts[j:j+4]
        for k in range(steps+int(j==len(pts)-4)):
            t=k/steps
            l=d-a; m=2*a-5*b+4*d-e; o=3*b-a-3*d+e
            p=b+.5*t*(l+t*(m+o*t))
            v=(l+2*t*m+3*t*t*o).xyz.normalized()
            u=v.orthogonal().normalized() if u is None else (u-v*u.dot(v)).normalized()
            w=v.cross(u)
            rows.append([p.xyz+max(.015,p.w)*(u*cos(i*tau/n)+w*sin(i*tau/n)) for i in range(n)])
    grid(rows,c,name)

def stroke(points,c=ink,width=.52):
    p=[(x,y,z,width) for x,y,z in points]
    stem(p,c,8,3)
    for pt in [points[0],points[-1]]:blob(pt,[width]*3,c,n=8)

def smooth(rows):
    # Subdivide the sculpted cheek through each authored section without
    # moving the horizontal colour break or introducing a lip at the join.
    more=[]
    for i in range(len(rows)-1):
        a,b,c,d=[rows[min(len(rows)-1,max(0,k))] for k in [i-1,i,i+1,i+2]]
        more.append(b)
        more.append(tuple((9*(v+w)-u-t)/16 for u,v,w,t in zip(a,b,c,d)))
    return more+[rows[-1]]

class Face:
    def __init__(self,rows,c,ex=.90,n=60):
        rows=smooth(rows)
        self.rows,self.ex=rows,ex
        profile(rows,c,n,ex)
    def depth(self,x,z):
        for a,b in zip(self.rows,self.rows[1:]):
            if z<=b[0]:
                t=max(0,(z-a[0])/(b[0]-a[0]))
                _,w,d,cx,cy=[s+(e-s)*t for s,e in zip(a,b)]
                return cy+d*max(.004,1-abs((x-cx)/w)**(2/self.ex))**(self.ex/2)
        return 0
    def disc(self,x,z,w,h,c,y=.24,a=0,dome=.3,n=26,ex=1,name=None):
        # Bend a painted shape over the changing cheek radius.
        rows=[]
        for r in [.002,.36,.71,.95,1]:
            row=[]
            for i in range(n):
                u=w*r*sp(cos(i*tau/n),ex);v=h*r*sp(sin(i*tau/n),ex)
                X=x+u*cos(a)-v*sin(a); Z=z+u*sin(a)+v*cos(a)
                row.append(V((X,self.depth(X,Z)+y+dome*(1-r*r),Z)))
            rows.append(row)
        grid(rows,c,name)
    def arc(self,x,z,w,h,rad=.5,offset=.58):
        stroke([(x+w*(u-2)/2,self.depth(x+w*(u-2)/2,z+h*(u-2)**2/4)+offset,z+h*(u-2)**2/4) for u in range(5)],width=rad)
    def eye(self,x,z,r,pupil=.64,dx=0,lashes=False):
        joint(7,"Eyes")
        self.disc(x,z,r*1.025,r*1.08,"773D2B",.27,dome=.25,name='Eye rim')
        self.disc(x,z,r,r*1.035,ivory,.48,dome=.95,name='Eye white')
        self.disc(x+dx,z-.26,r*pupil,r*pupil*1.065,'321C19',1.28,dome=.94,name='Pupil')
        self.disc(x+dx-r*.21,z+r*.18,.125*r,.137*r,ivory,2.28,n=14,dome=.1,name="Catchlight")
        if lashes:
            s=1 if x>0 else -1
            for j in (0,1):
                x0=x+s*r*(.87-j*.12);z0=z+r*(.3+j*.29)
                self.disc(x0,z0,r*.28,.39,ink,.44,s*(.41+.24*j),n=14)
        joint(6,"Brows")
        self.arc(x,z+1.37*r,r*.38,-.49,.42,.55)

def legs(c,trouser=None,striped=False,back=False):
    for i,s in enumerate([-1,1]):
        joint(1+i,'Feet')
        x=s*7.35
        blob((x,0,11.4),(5.2,5.2,9.9),c,n=18,ex=.73)
        blob((x,-1 if back else 1,4.2),(5.34,6.32,4.4),c,n=18,ex=.75)
        if trouser:
            blob((x,0,13.8),(6.32,6.42,7.44),trouser,n=18,ex=.58)
            blob((x,0,8.05),(6.5,6.4,1.22),'427ECE',n=16,ex=.58)
        if striped:
            for z in [6.9,11]:
                blob((x+s*2.5,4.73,z),(2.14,.73,.78),'7A2D13',s*7,n=12)
def arm(s,points,c,sleeve,width=4.45):
    joint(3+(s==1),'Mitten')
    pts=[(x*s,y,z,r*width) for x,y,z,r in points]
    stem(pts,c,n=16,steps=4)
    x,y,z,r=pts[-1]
    blob((x,y,z),(r,r,r),c,n=16)
    if sleeve:
        p=V(pts[0][:3]);v=(V(pts[1][:3])-p).normalized()
        blob(p+v*3.25,(width*1.25,width*1.28,5.6),sleeve,axis=v,n=18,ex=.57,name="Sleeve")
def standard_arm(s,c,sleeve,wave=False):
    if wave:arm(s,[(11,0,38,1),(18.5,4,34,.92),(30,9,34,.86),(41,12,37,.94)],c,sleeve)
    else:arm(s,[(11,0,38,1),(15.5,1,31,.96),(17.2,3,26,.86),(18,4,22,.93)],c,sleeve)
def shirt(c):
    profile([(16,.1,.1),(16,14,11),(17,16,12.6),(20,16.1,12.9),(29,15.5,12.7),
        (37,14,10),(40,12,8),(43,7,7),(43,.1,.1)],c)
def flower(p,r,c):
    x,y,z=p
    for k in range(5):
        t=k*tau/5
        blob((x+r*sin(t)*.6,y,z+r*cos(t)*.6),(.34*r,.17*r,.46*r),c,math.degrees(t),12)
    blob((x,y+r*.12,z),(.28*r,.14*r,.28*r),sun,n=12)

def sheela():
    actor(0,'Sheela')
    legs(red,denim)
    joint(5,'Fox tail')
    stem([(-5,-6,18,4),(-16,-9,19,6.1),(-27,-9,24,6.9),(-34,-9,28,6.1)],red,20,5)
    stem([(-33.65,-9,27.9,6.14),(-38,-9,31,5.6),(-41,-9,34,3.7),(-42,-9,35.6,.15)],'FFE4BF',18)
    joint(0,'Dungarees')
    blob((0,0,34),(14.8,10.6,10.1),'FFB716',n=24)
    profile([(14,.1,.1),(14.5,9,9),(16,13,11),(20,15,12.0),(24,15.5,12.2),
        (30,14,11.7),(34,12.7,10.7),(34,.3,.2)],denim)
    for s in [-1,1]:
        stem([(10*s,-8,33,2),(9.6*s,0,42,2),(9*s,8.6,38,2),(8.1*s,9,32,2)],denim)
        blob((s*8.2,11,33),(1.18,.6,1.18),sun,n=12)
        standard_arm(s,red,'FFBB1F',s>0)
    joint(0,'Pocket')
    for dx,dy,c in [(0,0,'1D518F'),(-.61,.45,'4E93DC')]:
        blob((0,12+dy,26),(5+dx,1.1,4.15+dx),c,ex=.49)
    joint(6,'Ears')
    for s in [-1,1]:
        profile([(69,7,4,s*16,-3),(78,8.6,5.5,s*16,-3),(87,6.9,4.8,s*16.5,-3),
            (96,3.5,3.2,s*17.8,-3),(99,2,2,s*18,-3),(100,.45,.5,s*18,-3)],red,24)
        profile([(76,4.8,1,s*16,2.2),(85,4.6,1.34,s*16.6,1.7),(91,2.4,1,s*17.25,1.4),
            (95,.25,.2,s*17.8,1.1)],'A4291D',20)
    joint(6,'Peach cheeks')
    # One continuous shape, with the sloping colour seam following the snout.
    # Above and below use the same ring at the seam, preventing detached cheeks.
    head=[(41,.2,.3,-.5,0),(41.9,14,10,0,0),(44,27,16,0,0),(48,34,19,.5,0),
          (52,36,19.9,1,0),(55.8,36,20.6,1,0),(59,34.9,21.2,.6,0),
          (65,32.1,22,.1,0),(72,28.7,20,-1,0),(77,24.9,17.8,-1,0),
          (80.8,19.5,14.6,-1,0),(83.4,11,9,-1,0),(84.2,.2,.2,-1,0)]
    head=smooth(head)
    f=Face.__new__(Face)
    f.rows=head;f.ex=.91
    def contour(j):
        z,w,d,cx,cy=head[j];ring=[]
        for i in range(72):
            a=i*tau/72
            x=w*sp(cos(a),f.ex)+cx
            zz=z-3.15*sin(x*.062)*max(0,1-abs(z-55.8)/8)
            ring.append(V((x,d*sp(sin(a),f.ex)+cy,zz)))
        return ring
    rows=[contour(j) for j in range(len(head))]
    grid(rows[:11],'FFD0B8')
    grid(rows[10:],red)
    for s in [-1,1]:f.eye(10.45*s-1,66,9.32,.70,.73,True)
    f.disc(-.9,76.5,.99,1.04,ink)
    blob((36.55,4,53),(2.38,2.5,2.48),ink,n=18,name="Nose on right cheek")
    f.arc(-19.4,50.7,4,1.95,.63,.8)
    finish()

def chiku():
    actor(1,'Chiku')
    for i,s in enumerate([-1,1]):
        joint(1+i,"Feet")
        x=6.1*s
        stem([(x,0,4,1.05),(x,0,16,1.17)],ink,10)
        for h in [-1,1]:
            stroke([(x,0,3.1),(x+2*h,1.4,2),(x+3.5*h,3.6,.96)],width=.97)
        arm(s,[(12,0,27,1),(15,1,22,1),(17,2,17,.91),(17.6,3.7,15,.96)],'FFB322','90A43D',4)
    joint(0,"Explorer shirt")
    blob((0,0,13),(14,11.5,5),'6A3641',n=20,ex=.75)
    profile([(13,.1,.1),(13,13,10.5),(15.3,16.3,12.4),(24,16,12.3),
             (29,15.5,11),(34,12,10),(35,.2,.2)],'7B9134')
    stroke([(1,12.3,15),(1,12.5,27)],'48612A',.45)
    for s in [-1,1]:blob((s*7.2,11,28.6),(6.43,1.85,3.5),'A8B646',-s*24,16,.5)
    for z in [17.7,22.9,27]:blob((2,12.7,z),(.86,.9,.86),'F9D76F',n=12)
    joint(6,"Comb")
    for x in [-13.2,0,13.2]:
        blob((x,0,69.6-abs(x)*.11),(7.2,7.7,14.7),'DC1732',x*.39,n=20,ex=.90)
    f=Face([(29,.2,.2,0,0),(30,10,9,0,0),(32,16.9,13,0,0),(35,19.6,15,0,0),
        (42,20.7,15.9,0,0),(62,20.5,16,0,0),(65,20.0,15.3,0,0),(66,18.2,14.6,0,0),
        (66.3,.2,.2,0,0)],'FFBB21',.78,48)
    # The two separate amber halves always meet at the outer contour.
    for a in [1,-1]:
        stem([(18,2,49+a*1.95,3.25),(21.6,2,49+a*1.85,2.4),(26,2,49+a*.15,.18)],'F77A12' if a>0 else 'E55A16',12)
    stroke([(20,5.1,49),(23,4,49),(25.8,2.1,49)],'9F3E0E',.34)
    for s in [-1,1]:
        cx=s*9.43
        f.disc(cx,52.3,8.9,9,'6E321D',.51,dome=.46)
        f.disc(cx,52.3,8.03,8.03,ivory,.78,dome=.64)
        joint(7,"Eyes")
        f.disc(cx+.95,52.1,3.56,4.03,ink,1.44,dome=.93)
        f.disc(cx+.1,53.56,.79,.79,ivory,2.35,n=14)
        joint(6,"Spectacles")
        f.arc(cx,63.2,2.55,-.54,.47,.74)
        stroke([(s*17.6,f.depth(17.6,52)+1,52),(s*20.7,6,52)],'4E2919',.65)
    stroke([(-1.6,16.48,52.4),(0,16.9,52.7),(1.6,16.5,52.4)],'55291C',.65)
    finish()

def baagh():
    actor(2,'Baagh')
    legs(orange,striped=True)
    joint(5,'Striped tail')
    for i,c in enumerate([orange,'60230E',orange,'61230E',orange,'FFE1BB']):
        pts=[]
        for j in range(4):
            a=(i+j/3)/6
            r=4.9*sqrt(max(.003,1-max(0,(a-.87)/.13)**2))
            pts.append((-7-a*35,-9-2*a,20-7*sin(a*2.55)+10*a**3,r))
        stem(pts,c,14,2)
    joint(0,'Shirt')
    blob((0,0,15.3),(13.6,10.2,5.1),'16345C',n=24,ex=.58)
    shirt('D32227')
    flower((3,12.6,25),4.96,'FF7964')
    for s in [-1,1]:
        if s>0:
            arm(s,[(11,1,33,1),(16,6,29,1),(21,12,26,.92),(26,17,26,.94)],orange,'DA252B')
            for x,y,z in [(19,14.7,26.3),(22.5,18.5,26)]:
                blob((x,y,z),(1.09,1.1,2.2),'70311B',14,n=12)
            continue
        arm(s,[(12,1,37,1),(16.4,2,32,1),(18.8,4,26,.91),(19.1,6,22.8,.91)],orange,'DA252B')
        for x,y,z in [(18,7.1,28.5),(19.9,9.1,24.6)]:
            blob((x*s,y,z),(2.45,1.06,.91),'742C10',-s*12,n=12)
    joint(6,'Round ears')
    for s in [-1,1]:
        for r,y,c in [(6.8,-3,'6C260D'),(5.43,-1,orange),(3.81,.6,'FFB583')]:
            blob((29*s,y,87.6),(r,2.86,r),c,n=20)
    upper=[(58.7,42.5,24.6,0,0),(64,42.1,24.8,0,0),(73,40.8,23,0,0),
        (81,37.6,20.6,0,0),(85.7,33.8,17.9,0,0),(87.9,28,16,0,0),
        (89.5,17.2,11.9,0,0),(89.95,.22,.2,0,0)]
    low=[(36,.2,.2,0,0),(36.7,20,14,0,0),(38.3,33.5,19,0,0),(41,38.2,21.3,0,0),
         (46,41.4,23.4,0,0),(52,42.4,24.6,0,0),upper[0]]
    f=Face(low,'FFDBB3',.80,76)
    Face(upper,orange,.80,76)
    f.rows=smooth(low)+smooth(upper)[1:]
    for s in [-1,1]:
        for x,z,r in [(35,64,6.35),(33.35,72.2,6.6),(31.3,79.3,5.9)]:
            f.disc(x*s,z,r,1.92,'6C290F',.23,-s*.12,.2,n=29,ex=.79)
        f.eye(s*7.8,66.1,4.68,.66,.19,True)
    for i in [-1,0,1]:
        f.disc(6.54*i,85.26,2.63,4.29,'70260C',.4,.28,.4,28,.72)
    f.disc(0,73.4,1.02,1.02,'622416')
    f.arc(-17.5,50.32,4.6,2.05,.6)
    blob((42.65,3,56.64),(3.24,3.1,3.38),'512319',n=20)
    for dx,dz in [(7,5.2),(8,.78),(6.98,-4.79),(-2,-6.9)]:
        stroke([(42.7,4.1,57),(42.7+dx,5 if dx>0 else 11,57+dz)],'5D2A19',.43)
    finish()

def kumira():
    actor(3,'Kumira')
    legs(jade)
    joint(5,'Crocodile tail')
    stem([(9,-7,24,9),(19,-10,17,7.45),(31,-9,15,5.4),(43,-9,19,.22)],jade,18,5)
    stem([(13,-5,17,3.4),(22,-6.1,12.7,2.2),(33,-7,11.8,1.26),(42,-9,18,.22)],'98CF89',12)
    for x,z,r in [(17,23,3.62),(23,21,3.1),(29,20,2.5),(35,19,2)]:
        blob((x,-9,z),(r,r,r*1.33),sun,16,n=14)
    joint(0,'Dress')
    profile([(10,.1,.1),(10,14.9,12),(11,16.4,13.5),(13,16.3,13.5),(26,13.4,11.4),
        (31,13.6,11.4),(38,15,10),(42,11,9),(42,.1,.2)],'AE61CC')
    profile([(25,13.55,11.48),(25.4,14.35,12.26),(28.1,14.3,12.2),(28.3,13.4,11.3)],'F34E87')
    stroke([(-9.2,7.9,39),(-4.8,10.1,34.8),(0,12,31),(5.1,10.2,35.3),(9.2,8.1,40)],'692634',.55)
    blob((0,12,31.6),(2.37,1.65,2.43),'FFAF13',n=20)
    standard_arm(1,jade,'B975DE')
    arm(-1,[(10,0,37,1),(19,3,32,.98),(29,7,31,.9),(41,11,33,1.01)],jade,'B975DE')
    joint(6,'Smile and snout')
    head=[(39,.22,.22,-1,0),(39.8,13.7,11,-1.2,0),(42,24.35,16,-3.45,0),(46,31,19,-5.6,0),
          (52,34.4,20.1,-6.35,0),(57,35,20.48,-6.64,0),(61,34.54,20.7,-6.29,0),
          (64.5,32.7,20,-4.54,0),(67,27.85,19,0,0),(70,24.92,18,1.35,0),(76,22.8,16,2,0),
          (81,20.6,13.3,2,0),(83.53,17.24,11,2,0),(84.7,10.5,8.33,2,0),(85,.3,.2,2,0)]
    head=smooth(head)
    f=Face.__new__(Face)
    f.rows=head;f.ex=.83
    def contour(j):
        z,w,d,cx,cy=head[j];row=[]
        for i in range(80):
            a=i*tau/80
            x=w*sp(cos(a),.83)+cx
            zz=z+4.97*sin((x+5)*.054)*max(0,1-abs(z-52)/13)
            row.append(V((x,d*sp(sin(a),.83)+cy,zz)))
        return row
    rows=[contour(j) for j in range(len(head))]
    grid(rows[:9],'83C991')
    grid(rows[8:],green)
    for x in [-33.9,-28.85]:f.disc(x,59.6,1.18,1.56,'163A22',.7,n=16)
    for s in [-1,1]:f.eye(s*10.2+2,67.6,8.44,.60,-1,True)
    f.arc(13.36,47.9,4.56,2.1,.68,1.55)
    joint(6,'Crown')
    profile([(83,11,6,1,-.5),(84,12,6.65,1,-.5),(86.6,12,6.7,1,-.5)],'FFAA09')
    for x,h in [(-6.5,11),(1,13.6),(8.5,11)]:
        profile([(85,4.9,6,x,0),(87.5,4.85,5,x,0),(84+h,.68,1.05,x,0),(84.5+h,.11,.17,x,0)],'FFC219',20)
    blob((1,6.3,87),(1.6,.8,1.98),'FF7A22',ex=.67)
    finish()

def visitor(front):
    actor(5 if front else 4,'VisitorFront' if front else 'Visitor')
    d=1 if front else -1
    joint(5,'Curled otter tail')
    stem([(2,-d*5.2,15,3.5),(10,-d*9,14,6.9),(20,-d*10.2,14.7,6.65),
          (28,-d*8.8,20,5.48),(31,-d*8.6,25,4.45),(31.4,-d*8.5,27.4,3.1),
          (31.6,-d*8.5,28.9,1.35),(31.6,-d*8.5,29,.05)],fur,20,5)
    legs(fur,back=not front)
    joint(0,'Twill shorts')
    for s in [-1,1]:
        blob((7*s,0,15.3),(7.55,8.56,6.55),'273A50',ex=.48)
        standard_arm(s,fur,'008378')
    joint(0,'Lagoon tee')
    shirt('008577')
    joint(0,'Satchel')
    for s in [-1,1]:
        stem([(7*s,-d*10,21,1.53),(13.7*s,-d*1,23,1.6),(10*s,8.7*d,35,1.5),
            (10*s,5*d,40.5,1.6),(9*s,-d*6.9,40.7,1.51),(7*s,-d*10,33,1.6)],'FFAD0A')
    if not front:
        blob((0,12.2,29),(13.35,5.7,13.1),'D88108',ex=.49,n=24)
        blob((0,13.3,28.8),(13.45,5.76,12.45),'FFB502',ex=.5,n=24)
        blob((0,16.5,35.3),(13.62,4.2,6.72),'E48804',ex=.56,n=24)
        blob((0,16.8,35.7),(13.6,4.18,6.33),'FFBC0C',ex=.53,n=24)
        blob((0,21.1,29.7),(2.53,.89,2.61),'FFEAB7',ex=.47)
    joint(6,'Ears')
    for s in [-1,1]:
        blob((s*16,0,83.5),(6.9,4.7,7.1),fur,angle=12*s,n=24)
        if front: blob((s*16,3,83.5),(4.7,2.2,5.2),'78321E',n=18)
    joint(6,'Cream bib')
    head=[(42,.2,.2,0,0),(42.68,14,11,0,0),(45.4,23,16,0,0),(50,28,18.6,0,0),
          (56,30.8,20,0,0),(62,31,20.4,0,0),(69,29.3,19.6,0,0),(77,24,17,0,0),
          (82.5,17,13.3,0,0),(85,9,8.1,0,0),(86,.2,.2,0,0)]
    profile(smooth(head[:5]),tan,60,.97)
    f=Face(head[4:],fur,.97)
    f.rows=smooth(head[:5])+f.rows[1:]
    blob((-d*31,2,59),(2.81,2.75,2.92),ink,n=20)
    if front:
        for s in [-1,1]:f.eye(-1.1+s*10.1,66,8.14,.69,-.72)
        f.arc(13,50.4,4.65,1.67,.6,1.35)
    finish()

sheela()
chiku()
baagh()
kumira()
visitor(False)
visitor(True)

if studio:
    def point(ob):
        ob.rotation_euler=(V((.92,0,.5))-ob.location).to_track_quat('-Z','Y').to_euler()
        scene.collection.objects.link(ob)
    cam=bpy.data.objects.new('Lineup',bpy.data.cameras.new('Lineup'))
    cam.data.type='ORTHO'
    cam.data.ortho_scale=7.16
    cam.location=(.92,-8,2.75)
    point(cam)
    scene.camera=cam
    scene.render.resolution_x=2880
    scene.render.resolution_y=980
    scene.render.engine='CYCLES'
    scene.cycles.samples=12
    scene.view_settings.view_transform='Standard'
    scene.world=bpy.data.worlds.new('Warm background')
    scene.world.color=(.65,.76,.8)
    for loc,power,size in [((-3,-4,6),470,6),((4,2,5),350,4)]:
        ob=bpy.data.objects.new('Softbox',bpy.data.lights.new('Softbox','AREA'))
        ob.location=loc; ob.data.energy=power; ob.data.size=size; point(ob)
    for screen in bpy.data.screens:
        for a in screen.areas:
            if a.type=='VIEW_3D':
                v=a.spaces.active
                v.overlay.show_overlays=False
                v.shading.color_type='VERTEX'
                v.region_3d.view_perspective='CAMERA'
                v.region_3d.view_camera_zoom=12
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args[1]),compress=True)
