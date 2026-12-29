"""Build the playable town from the studio camera study and parametric scenery.
blender --factory-startup -b Mayapur-friends.blend -P Tools/build_town.py -- Assets/Game/World
No render or image planes. Horizontal layout uses east/south, height is up.
Outputs compact indexed vertex-colour meshes, navigation shapes and contact shadows.
"""
import bpy, sys, os, math, random, struct, gzip
from mathutils import Vector, Quaternion
from math import cos,sin,pi,radians,sqrt
from functools import lru_cache
from collections import defaultdict
rng=random.Random(2706)
out=sys.argv[sys.argv.index('--')+1]
os.makedirs(out,exist_ok=True)
batches=defaultdict(lambda: (bytearray(),[]))
blocks=[]
contacts=[]
sights=[]
def sight(x,y,w,h,tree=False):
    # A canopy can be seen under. For solid walls, peek above the roofline.
    sights.append((x+tx,y+ty,w,h,1 if tree else 0))
group='Village'
# Little Town is 1672 by 941. Map pixels are plan anchors, never a background.
# Longitude and latitude become metres on the same grid used by Town.cs.
SX,SY=5.6,10.5
def at(u,v):return (u-839)*SX,(v-135)*SY
def offset(dx=0,dy=0):
    global tx,ty
    tx,ty=dx,dy
offset()
def section(name):
    global group
    group=name
def block(x,y,w,d=0,a=0):
    # half dimensions, d==0 means circle. a in degrees clockwise.
    blocks.append((x+tx,y+ty,w,d,a))
def contact(x,y,w,d=0):
    contacts.append((x+tx,y+ty,w,d or w))
@lru_cache(None)
def paint(s):
    return bytes.fromhex(s if len(s)==8 else s[:6]+'ff')
def point(buffer,p,n,c):
    buffer.extend(struct.pack('<6f',p[0]+tx,p[2],-p[1]-ty,n[0],n[2],-n[1])+c)
def mesh(verts,indices,c):
    data,idx=batches[group]
    base=len(data)//28
    colour=paint(c)
    for p,n in verts:point(data,p,n,colour)
    idx.extend(base+j for j in indices)
def cs(a):return cos(radians(a)),sin(radians(a))
def rot(x,y,a):
    c,s=cs(a)
    return x*c-y*s,x*s+y*c
def ring(i,n):return (cos(2*pi*i/n),sin(2*pi*i/n))
@lru_cache(None)
def rings(n):return [ring(i,n) for i in range(n)]
@lru_cache(None)
def joins(n,m):
    ids=[]
    for j in range(m-1):
        for i in range(n):
            a=j*n+i;b=j*n+(i+1)%n
            ids.extend((a,b,b+n,a,b+n,a+n))
    return ids
def orb(x,y,z,w,d,h,c,n=12,t=0,axis=None):
    # Ellipsoid, optionally tilted along an axis.
    if t:axis=Vector((sin(radians(t)),0,cos(radians(t))))
    rotq=Vector((0,0,1)).rotation_difference(Vector(axis).normalized()) if axis else None
    v=[];m=n//2+1
    for j in range(m):
        a=pi*(j/(m-1)-.5)
        for u,b in rings(n):
            p=Vector((u*cos(a)*w,b*cos(a)*d,sin(a)*h))
            normal=Vector((p.x/w**2,p.y/d**2,p.z/h**2)).normalized()
            if rotq:p=rotq@p;normal=rotq@normal
            v.append(((p.x+x,p.y+y,p.z+z),normal))
    mesh(v,joins(n,m),c)
def vase(x,y,z,rows,c,n=24):
    v=[]
    for j,(r,h) in enumerate(rows):
        r0,h0=rows[max(0,j-1)];r1,h1=rows[min(len(rows)-1,j+1)]
        for a,b in rings(n):
            v.append(((x+a*r,y+b*r,z+h),Vector((a*(h1-h0),b*(h1-h0),r0-r1)).normalized()))
    mesh(v,joins(n,len(rows)),c)
def rod(p,q,r,c,b=None,n=8):
    p=Vector(p);q=Vector(q);d=(q-p).normalized()
    u=d.orthogonal().normalized();v=d.cross(u)
    b=r if b==None else b
    cap=[];ids=[]
    for pos,rad,sign in [(p,r,-1),(q,b,1)]:
        for a,f in rings(n):
            nor=u*a+v*f
            cap.append((pos+nor*rad,nor))
    ids=list(joins(n,2))
    for j in range(2):
        off=len(cap)
        for k in range(n):cap.append((cap[j*n+k][0],(1 if j else -1)*d))
        for k in range(2,n):ids.extend([off,off+k-1,off+k])
    mesh(cap,ids,c)
def curve(points,r,c,n=8):
    for a,b in zip(points,points[1:]):rod(a,b,r,c,n=n)
def box(x,y,z,w,d,h,c,r=0,a=0):
    # Rounded edges with per-face normals. Local south turns towards screen right at negative yaw.
    r=min(r,min(w,d,h)*.48)
    co,si=cs(a)
    ext=[w*.5,d*.5,h*.5]
    verts=[];ind=[]
    def R(p):return (p[0]*co-p[1]*si,p[0]*si+p[1]*co,p[2])
    for k in range(3):
        for side in (-1,1):
            i=(k+1)%3;j=(k+2)%3
            start=len(verts);m=4 if r else 2
            def steps(v):return [-v,-v+r,v-r,v] if r else [-v,v]
            for u in steps(ext[i]):
                for v in steps(ext[j]):
                    p=[0]*3;p[k]=side*ext[k];p[i]=u;p[j]=v
                    N=[0]*3;N[k]=side
                    if r:
                        base=[min(e-r,max(-e+r,f)) for e,f in zip(ext,p)]
                        N=(Vector(p)-Vector(base)).normalized();p=Vector(base)+N*r
                    X,Y,Z=R(p)
                    verts.append(((X+x,Y+y,Z+z),R(N)))
            for u in range(m-1):
                for v in range(m-1):
                    b=start+u*m+v
                    ind.extend((b,b+1,b+m,b+1,b+m+1,b+m))
    mesh(verts,ind,c)
def ribbon(nodes,width,c,z,closed=False):
    """Soft Catmull-Rom path with a solid colour and meandering edges."""
    v=[];ii=[]
    pts=nodes[-1:]+nodes+nodes[:2] if closed else nodes[:1]+nodes+nodes[-1:]
    for i in range(1,len(pts)-2):
        a,b,g,h=[Vector(p) for p in pts[i-1:i+3]]
        for j in range(16+(i==len(pts)-3)):
            t=j/16
            p=.5*(2*b+(g-a)*t+(2*a-5*b+4*g-h)*t*t+(3*b-a-3*g+h)*t**3)
            T=((g-a)+2*(2*a-5*b+4*g-h)*t+3*(3*b-a-3*g+h)*t*t).normalized()
            for sign in (-1,1):
                v.append(((p.x+T.y*width*sign*.5,p.y-T.x*width*sign*.5,z),(0,0,1)))
            l=len(v)-4
            if l>=0:ii.extend((l,l+1,l+2,l+1,l+3,l+2))
    mesh(v,ii,c)
def disc(x,y,w,d,z,c,n=48,wobble=0):
    v=[((x,y,z),(0,0,1))];ii=[]
    for i,(u,b) in enumerate(rings(n)):
        amt=1+wobble*(sin(i*6*pi/n)+.56*sin(i*10*pi/n))
        v.append(((x+u*w*amt,y+b*d*amt,z),(0,0,1)))
        ii.extend((0,i+1,(i+1)%n+1))
    mesh(v,ii,c)

def street():
    """Extract the original high fidelity houses with their individual material slots."""
    dg=bpy.context.evaluated_depsgraph_get()
    az=radians(31)
    def basis(p):return (cos(az)*p.x+sin(az)*p.y,sin(az)*p.x-cos(az)*p.y,p.z)
    def rgb(mat):
        if mat and len(mat.name.split('.')[0])==6:
            try:return paint(mat.name.split('.')[0])
            except ValueError:pass
        return bytes([round(255*min(1,max(0,1.055*x**(1/2.4)-.055))) for x in mat.diffuse_color[:3]]+[255])
    for collection in bpy.data.collections:
        key=collection.name[:2]
        if key not in ('01','02','03'):continue
        for o in collection.objects:
            if o.type not in ('MESH','CURVE') or o.hide_render:continue
            name=o.name.split('.')[0]
            if name in ('Sand','Lane','Path','Lawn'):continue
            ev=o.evaluated_get(dg);m=ev.to_mesh();m.calc_loop_triangles()
            tr=ev.matrix_world;norm=tr.to_3x3().inverted().transposed()
            center=tr@(sum((Vector(q) for q in ev.bound_box),Vector())/8)
            x,y,z=basis(center)
            x=1058+414*x;y=1234+414*y
            dy=0
            if name in ('Carrot','Carrot top','Garden plot','Cabbage','Cabbage leaf','Watering can','Spout','Rose','Handle') and key=='03':dy=142
            # Leave the full near row of the new kitchen garden in view.
            if key=='03' and (x+144)**2+(y-1638)**2<164**2:dy=245
            if key=='03' and name=='Tree trunk':
                sight(x,y+dy,140,281,True);block(x,y+dy,37);contact(x,y+dy,250)
            if key=='03' and name=='Hedge':contact(x,y,146)
            if name=='Lotus basin':block(x,y,134);contact(x,y,350)
            if name=='Garden plot':block(x,y+dy,105,72,31);contact(x,y+dy,300,260)
            if key=='01':section('Shell 1')
            elif key=='02':section('Shell 0')
            else:section('Two Front Doors '+str(int(x//590))+'.'+str(int(y//600)))
            data,idx=batches[group];cache={}
            colours=[rgb(slot.material) if slot.material else paint('FCE6B0') for slot in ev.material_slots] or [paint('FFCC80')]
            for tri in m.loop_triangles:
                col=colours[tri.material_index]
                for l in tri.loops:
                    loop=m.loops[l];v=m.vertices[loop.vertex_index]
                    n=basis((norm@loop.normal).normalized())
                    tag=(v.index,*[round(t,3) for t in n],col)
                    if tag not in cache:
                        cache[tag]=len(data)//28
                        X,Y,Z=basis(tr@v.co)
                        point(data,(1058+414*X,1234+414*Y+dy,414*Z),n,col)
                    idx.append(cache[tag])
            if key=='03' and name=='Fruit':
                for sign in [-1,1]:orb(x+sign*7,y+dy,z+12,6,7,12,'A1CD40' if sign==1 else '518C31',10,sign*55)
            ev.to_mesh_clear()
    # House interiors replace the shells at their actual front doors.
    contact(425,1030,1160,880);contact(1115,1260,995,760)
    block(1349,1450,52,62,31)
    block(1500,1496,14,336,31)
    for x,y,w,d in [(30,890,390,320),(869,972,199,170),(1584,966,320,620),(226,1840,205,180),(1171,2170,356,221),(1581,1665,93,101)]:
        section('Grass islets')
        disc(x,y,w,d,.2,'CADA70',wobble=.11)
    section('Shallow rainwater')
    pts=[(311,1510),(429,1498),(599,1556),(831,1604),(1115,1676),(1309,1732),(1390,1741)]
    # Layer the sides of the shallow stream. Keep the central playing surface clear.
    for i,(width,col) in enumerate([(197,'F5C88F'),(186,'FFE4A4'),(175,'B5E5CB'),(162,'8EDACD'),(143,'68D0C8'),(116,'57C6C7')]):
        ribbon(pts,width,col,.72+.121*i)
    for x,y in [(321,1510),(1389,1742)]:
        for j,c in enumerate(['F5C88F','FFE4A4','B5E5CB','8EDACD','68D0C8','57C6C7']):
            disc(x,y,85-j*7,96-j*7,.727+.121*j,c,40,.041)
    for i in range(23):
        x=rng.uniform(365,1341);y=1476+(x-316)*.25+rng.uniform(-52,52)
        disc(x,y,rng.uniform(4,22),rng.uniform(1,4),1.4,'C3F1DF',12)


cream='FFF0CE';wood='A55240';mint='63B883';gold='FFBC38'
def sprig(x,y,z,f,c=cream):
    rod((x,y,z),(x,y,z+f*62),1.65*f,c)
    for i in range(3):
        for sign in [-1,1]:
            orb(x+sign*9*f,y+1,z+(11+i*18)*f,4*f,3*f,13*f,c,8,sign*48)
    orb(x,y,z+63*f,5*f,3*f,10*f,c,8)
def flower(x,y,z,f,c):
    for u,b in rings(5):
        orb(x+u*8*f,y,z+b*8*f,5*f,3*f,6*f,c,8)
    orb(x,y+4*f,z,5*f,4*f,5*f,gold,8)
def plant(x,y,f=1,colour='6CAE47',blossom=None):
    for i in range(5):
        a=(i-2)*30
        orb(x+sin(radians(a))*f*16,y+i*2,16*f*cos(radians(a)),f*7,f*6,f*22,colour if i%2 else '9DCB45',8,t=a)
    if blossom:flower(x,y+12,41*f,f,blossom)
def bush(x,y,r,col='74B547',pattern=True):
    orb(x,y,6,r,.79*r,.92*r,col,12)
    if pattern:sprig(x,y+.779*r,6,r/100)
    contact(x,y,3.6*r,2.85*r)
def tree(x,y,h=300,col='86BE43',form=0):
    sight(x,y,h*.5,h,True)
    block(x,y,.078*h+14);contact(x,y,h*.84,h*.70)
    line3([(x,y,-4,h*.116),(x+.008*h,y,.06*h,h*.092),(x-.013*h,y,.34*h,h*.059),
          (x+.013*h,y,.52*h,h*.054),(x,y,.72*h,h*.047)],'AA5941',12,3)
    for s in (-1,1):
        rod((x,y,.38*h),(x+s*.22*h,y+4,.68*h),.047*h,'A85A43',.027*h)
    orb(x,y,h*.8,h*.5,h*.434,h*.318,col,24)
    if form in (0,3):
        for s in [-1,1]:
            orb(x+s*h*.286,y-.022*h,h*(.731+s*.047),h*.232,h*.274,h*.21,col,16)
        for i in range(4):
            X=x+h*(i-1.5)*.15; Y=y+h*(.243-.02*abs(i-1.5))
            for sign in [-1,1]:
                orb(X+.037*h*sign,Y,h*(1.016+.027*sin(i*3.1)),h*.033,h*.021,h*.069,'B7D939' if sign<0 else col,10,sign*45)
    if form==1:
        f=h/360
        for i in [-2,-1,0,1,2]:
            edge=sqrt(1-(i*.28)**2)
            sprig(x+i*.15*h,y+.428*h*edge,h*.71,h*.0037,'D1E878')
    if form==2:
        for i in range(9):
            a,b=ring(i,9)
            orb(x+.25*h*a,y+.25*h*b,h*.92,h*.13,h*.13,h*.30,'B2DB39' if i%2 else '85BD41',10,axis=(a,b,-.36))
    if form==3:
        for i in range(5):
            a,b=ring(i,5)
            orb(x+.4*h*a,y+h*.34*abs(b),h*(.71+.128*(i%2)),.046*h,.046*h,.056*h,'FF956A',8)
def pot(x,y,r,c,flowers=False,base=0):
    rows=[(0,0),(.64,0),(.88,.3),(1,.9),(.97,1.3),(.69,1.66),(.70,1.83),(.77,1.88),(.76,1.98),(.56,1.98),(.53,1.7),(0,1.59)]
    vase(x,y,base,[(a*r,b*r) for a,b in rows],c,16)
    if flowers:
        sprig(x,y+r,base+r*.33,r*.0178)
        for i in (-1,0,1):
            rod((x,y,base+r*1.68),(x+i*r*.6,y,base+r*(2.8-abs(i)*.4)),r*.085,mint)
            flower(x+i*r*.6,y+1,base+r*(2.8-abs(i)*.4),r/27,'FF5650' if not i else gold)
    if base<10:contact(x,y,r*3)
def plankbridge():
    # Continuous deck height is shared with the movement solver.
    x=lambda y:-850-(y-1180)*.26
    section('Mayabon / bamboo crossing')
    for j in range(30):
        y=900+(j+.5)*560/30
        z=5+19*sin(pi*(y-900)/560)
        box(x(y),y,z-6,171,19,12,['F4C677','FFDA8C','EFBF74'][j%3],3.8,0)
    for side in (-1,1):
        for j in range(6):
            y=900+j*112;X=x(y)+side*82;z=5+19*sin(pi*j/5)
            rod((X,y,-6),(X,y,z+76),8.3,'BD8043',n=12)
            rod((X,y,z+76),(X,y,z+78),7,'FFE5A0')
            if j<5:
                for height in (18,64):
                    rod((X,y,z+height),(x(y+112)+side*82,y+112,5+19*sin(pi*(j+1)/5)+height),5.5,'EBA64D',n=10)
            for h in [15,20,61,65]:
                rod((X,y,z+h),(X,y,z+h+3),9.8,'FFE4A8')
def line3(nodes,c,n=12,res=5):
    # Variable-radius spline, parallel transport keeps curved branches smooth.
    pts=[Vector(p) for p in nodes]
    path=[]
    for k in range(len(pts)-1):
        a,b,d,e=pts[max(0,k-1)],pts[k],pts[k+1],pts[min(len(pts)-1,k+2)]
        for j in range(res):
            t=j/res
            path.append(.5*(2*b+(d-a)*t+(2*a-5*b+4*d-e)*t*t+(3*b-a-3*d+e)*t**3))
    path.append(pts[-1]);v=[];u=None
    for k,p in enumerate(path):
        T=(path[min(len(path)-1,k+1)]-path[max(0,k-1)]).to_3d().normalized()
        u=T.orthogonal().normalized() if u==None else (u-u.dot(T)*T).normalized()
        b=T.cross(u)
        for f,g in rings(n):
            N=u*f+b*g
            v.append((p.to_3d()+N*p.w,N))
    mesh(v,joins(n,len(path)),c)

def broadleaf(x,y,z,a,d,h,w,c):
    # Curved blades, with a raised vein down their centre.
    ca,sa=cs(a);v=[];ix=[]
    for j in range(8):
        t=j/7
        l=d*t; height=h*(1-(1-1.36*t)**2)
        for i in [-1,0,1]:
            k=w*i*sin(pi*t)**.64
            slope=(2.72-3.7*t)*h/d
            N=Vector((-ca*slope-i*sa*.26,-sa*slope+i*ca*.26,1)).normalized()
            v.append(((x+l*ca-k*sa,y+l*sa+k*ca,z+height-abs(k)*.30),N))
        if j:
            for k in [0,1]:
                b=(j-1)*3+k;ix.extend([b,b+1,b+4,b,b+4,b+3])
    mesh(v,ix,c)
def fern(x,y,f):
    for i in range(9):
        broadleaf(x,y,0,i*137, f*(64 if i<6 else 34),f*(29+6*i),f*15,
            ['22654C','387C49','488936','196754','96BF36'][i%5])
    contact(x,y,148*f,113*f)

def canopy():
    # Match the uneven hem in the original Mayabon painting. Each section is
    # a complete elliptical ring with depth, including the back and the top.
    hem=[(600,18),(614,78),(638,111),(675,133),(725,145),(778,161),(841,158),(907,155),
         (1000,157),(1102,165),(1191,175),(1262,178),(1315,173),(1344,161),(1372,140),
         (1420,133),(1467,112),(1500,88),(1526,54),(1530,22)]
    rows=[];n=42
    for k,((x0,y0),(x1,y1)) in enumerate(zip(hem,hem[1:])):
        for j in range(5+(k==len(hem)-2)):
            t=j/5
            u=x0+(x1-x0)*t;bottom=y0+(y1-y0)*t
            r=sqrt(max(.00001,1-((u-1065)/465)**2))
            top=bottom*(1-r)-186*r
            mid=(top+bottom)/2
            center=((627-824)*.45399-(mid-470.5)/1.33974)/.89101
            row=[]
            for p,q in rings(n):
                h=(bottom-top)*.5*p/1.33974
                depth=(215+9*sin(u*.037))*r*q
                row.append(Vector(((u-836)/1.33974-801,627+.45399*h+.89101*depth,
                                    center-.89101*h+.45399*depth)))
            rows.append(row)
    verts=[]
    for j,row in enumerate(rows):
        for k,p in enumerate(row):
            tx=rows[min(len(rows)-1,j+1)][k]-rows[max(0,j-1)][k]
            ty=row[(k+1)%n]-row[k-1]
            verts.append((p,ty.cross(tx).normalized()))
    mesh(verts,joins(n,len(rows)),'598B2F01')
def oldtree(x,y):
    sight(x,y,345,420,True);block(x,y,84);contact(x,y,484,335)
    colour='8F494002'
    def limb(nodes):line3([(x+u,y+v,h,r) for u,v,h,r in nodes],colour,18)
    limb([(-3,0,-15,104),(13,1,16,66),(24,2,59,48),(15,0,104,40),
          (-15,5,146,39),(-27,0,203,23),(6,4,278,19)])
    for side in [-1,1]:
        limb([(side*10,0,80,32),(side*55,5,115,24),(side*107,13,141,19),
              (side*132,16,183,13),(side*190,9,245,13),(side*216,0,301,7)])
        limb([(side*50,11,110,17),(side*70,-13,173,12),(side*61,-11,250,8)])
        if side>0:limb([(0,4,79,28),(31,47,137,19),(37,53,204,12),(14,56,265,9)])
    for i,(a,b) in enumerate(rings(10)):
        d=188+42*cos(i*4)
        limb([(15,-4,65,45),(44*a,43*b,36,38),(102*a-17*b,89*b+17*a,23,25),
            (d*.84*a,d*.79*b,10,14),(d*a+13*b,d*b-9*a,-3,3)])
    canopy()
    for j,(dx,span,l,dy) in enumerate([(-234,87,78,70),(-205,65,107,50),(-157,67,72,10),
            (106,68,87,76),(131,95,125,56),(174,64,97,78)]):
        path=[]
        for i in range(32):
            u=i/31;a=x+dx+span*(.5-.5*cos(pi*u))
            b=y+dy+6*cos(pi*u*3)
            z=228-l*sin(u*pi)
            path.append((a,b,z))
            if i%2==0:
                orb(a+(-4 if i%4 else 4),b+2,z-5,4,2,9,'507F2A' if i%4 else '87AB3D',10,t=28 if i%4 else -36)
        curve(path,1.5,'455F24',6)
    for i,(a,b) in enumerate(rings(14)):
        X=x+(184+39*cos(3*i))*a;Y=y+(147+27*sin(i*4))*b
        fern(X,Y,.45+.20*(i%3))
        if i in [0,3,6,8,10]:
            for j in range(6):
                dx=26*cos(2.4*j);dy=23*sin(2.4*j);h=31+15*cos(4*j)
                rod((X,Y,0),(X+dx,Y+dy,h),1,'447132')
                orb(X+dx,Y+dy,h,6,6,6,gold,8)
    for k,(u,v,f) in enumerate([(-164,99,34),(52,134,36),(95,120,46),(188,75,29)]):
        bush(x+u,y+v,f,'EBAA24' if k%2==0 else '3B9959')
    for i in range(6):
        orb(-792+55*sin(2*i),764+i*4,78+49*cos(i),4,4,4,'FFEE55',10)
    bush(-1115,755,56,'368F53');flower(-1115,798,44,1.5,'FFF3D5')
    plant(-1144,812,1.14,'288354','FF8863')
def grove(x,y,h,i):
    s=(-1 if i%2 else 1)
    block(x,y,39);sight(x,y,143,h,True);contact(x,y,243)
    for k in (-1,1):
        line3([(x,y,-8,36),(x+s*19,y+8,h*.42,24),(x+72*k,y,h*.61,13),
               (x+103*k,y-19,h*.87,7)],'92534002')
    if i%3:
        for j in range(16):
            broadleaf(x,y,h*.8,j*137,153 if j<9 else 99,72 if j<9 else 101,38,
                      ['83B12F','B0D62F','669E32','C4D93C'][j%4])
    else:
        for j in [-1,1,0]:
            orb(x+87*j,y,h*.84+17*abs(j),96,101,95,['439454','70AD34','6B7833'][j],18)
    for j in range(3):fern(x+sin(j*8)*105,y+59+j*23,.7+.37*j)
def mayabon():
    section('Mayabon / glade')
    disc(-818,867,1100,973,.08,'6DB76903',84,.052)
    disc(-779,627,938,639,.15,'9DC85F03',64,.039)
    ribbon([(-965,908),(-1203,725),(-936,392),(-448,388),(-254,666),(-547,915)],110,'FFDBB8',.47,True)
    ribbon([(-1205,1871),(-1133,1790),(-958,1543),(-844,1181),(-783,889)],151,'FFDBAA',.56)
    section('Mayabon / lotus pond')
    for w,d,z,c in [(904,258,.66,'66B572'),(896,233,.69,'80DDD3'),(875,222,.72,'36B6B6')]:
        disc(-842,1180,w,d,z,c,100)
    for j in range(25):
        x=rng.uniform(-1570,-110)
        if abs(x+850)<145:continue
        y=1180+rng.uniform(-1,1)*187*sqrt(1-((x+842)/876)**2)
        disc(x,y,21,17,1.45,'9ADB61' if j%2 else '75C574',14)
        if j%3==1:
            for a,b in rings(8):orb(x+a*8,y+b*8,9,5,5,11,'FFB9D6' if j%2 else 'FFF2DB',8,axis=(a,b,1))
            orb(x,y,9,8,8,5,gold,8)
    for j in range(100):
        x=rng.uniform(-1630,-90)
        if abs(x+850)<115:continue
        y=1180+rng.uniform(-171,171)*sqrt(1-((x+842)/876)**2)
        disc(x,y,rng.uniform(2,17),rng.uniform(.75,3),1.12,'8AE1D8',8)
    for j in range(35):
        a,b=ring(j,35);x=-842+a*894;y=1180+b*230
        if abs(x+850+(y-1180)*.26)<175:continue
        if j%3==1:orb(x,y,0,33,25,22,'C8BBA0',10)
        else:plant(x,y,1.3,blossom=cream if j%2 else None)
    plankbridge()
    section('Mayabon / firefly tree')
    oldtree(-632,630)
    for i,(X,Y) in enumerate([(-1280,421),(-1398,834),(-1547,656),(-1174,263),(-865,196),(-494,175),(-189,284),(-106,504),(-138,869),(-1450,1786),(-233,1592)]):
        section('Mayabon / grove '+str(i//3));grove(X,Y,293+41*(i%3),i)
        bush(X-93,Y+76,63,['438852','73AA46','8070A9'][i%3])
        plant(X+81,Y+74,1.9,'1C7850',cream)
    for i in range(14):
        X=-1494+99*i
        if abs(X+920)<225:continue
        section('Mayabon / river ferns '+str(i//7))
        Y=1455+45*cos(i*3)
        fern(X,Y,1.55+.3*(i%3))
        bush(X+21,Y+24,65+(i%4)*13,['497954','317654','355F6C','895187'][i%4],i%3==0)
    for i in range(64):
        a,b=ring(i,64)
        if b>.35:continue
        X=-751+a*905;Y=657+b*723
        section('Mayabon / understory '+str(i//12))
        bush(X,Y,67+i%5*9,['44844C','235C53','418856','D8AB35'][i%4],i%4==0)
        fern(X-a*71,Y-b*81,.72+(i%4)*.25)
    for i in range(18):
        x=rng.uniform(-1470,-211);y=rng.uniform(348,909)
        if (x+647)**2+(y-603)**2<255**2:continue
        plant(x,y,rng.uniform(.65,1.3),'3B8F39',cream if i%2 else None)
def gate():
    section('Kumira / rose garden')
    disc(-772,2443,746,537,.29,'CADD62',64,.07)
    disc(-850,2475,453,349,.47,'FFE0B8',64,.05)
    ribbon([(-769,2511),(-615,2270),(-573,2117),(-505,1950)],245,'FFE1B8',.52)
    x,y=-574,2144
    for left,right in [(-1450,-692),(-456,-189)]:
        w=right-left;X=(left+right)/2
        block(X,y,w/2+13,36)
        box(X,y,92,w,28,184,'FE958C',7)
        box(X,y,180,w+8,38,15,'FFB3A1',5)
        for j in range(round(w/117)):
            a=left+(j+.5)*w/round(w/117)
            box(a,y+14,69,69,5,105,'FFB4A6',2)
            orb(a,y+15,116,34,3,41,'FFB4A6',16)
        for a in [left,right]:
            box(a,y,104,42,50,208,'FF9084',6)
            box(a,y,206,57,63,14,'FFB8A4',5)
            orb(a,y,229,19,19,19,'FFC5AA',14)
    for r,t,h,c in [(122,24,0,'FF8D83'),(106,9,20,'FFCCAA'),(108,9,-20,'FFD4A8')]:
        curve([(x+r*cos(pi*i/32),y+h,185+r*sin(pi*i/32)) for i in range(33)],t,c)
        for i in (-1,1):rod((x+i*r,y+h,0),(x+i*r,y+h,186),t,c)
    for i in [-1,1]:
        bush(x+216*i,y+68,65,'C299C7' if i==-1 else 'E9C254')
        bush(x+312*i,y+52,45,'80B043')
    x,y=-614,1821
    vase(x,y,0,[(0,0),(103,1),(110,7),(110,31),(104,36),(92,31),(90,13),(0,13)],'F98577',40)
    disc(x,y,94,94,26,'5BCFCF')
    block(x,y,124);contact(x,y,343)
    for a,b in rings(6):
        curve([(x+a*i*7,y+b*i*7,35+70*sin(i*pi/10)) for i in range(11)],3,'A7F3EA')
    tree(-1225,2384,354,'78AE39',1)
    for a in [0,1]:
        X=-1163+a*46
        rod((X,2472,293),(X,2472,174+a*28),3,'707A21')
        orb(X,2472,149+a*28,23,24,36,'C5BF24',14)
    for i,(X,Y) in enumerate([(-1421,2679),(-280,2670),(-95,2417),(-1040,2163),(-287,2341),(-1295,2717)]):
        bush(X,Y,60+i%3*9,'77B64D' if i%2 else '70AE45')
        plant(X-62,Y+46,1.35,blossom='FF867F')
    section('One more place / rose tea')
    X,Y=-805,2470
    block(X,Y,81);contact(X,Y,230)
    vase(X,Y,0,[(0,21),(61,21),(67,23),(68,30),(63,33),(0,33)],'F7AF77',32)
    for i,(a,b) in enumerate(rings(4)):
        rod((X+46*a,Y+46*b,0),(X+46*a,Y+46*b,23),6,'CC724C')
        u=X+42*a;v=Y+42*b
        vase(u,v,33,[(0,0),(10,0),(13,3),(0,3)],['8BD0A7','C99DE6','F3C648','7AC9EF'][i],16)
        vase(u,v,36,[(0,0),(7,0),(10,9),(10,11),(8,11),(7,9),(0,8)],cream,16)
        disc(u,v,8,8,45.7,'DF9244',16)
        orb(u+10,v,42,3,2,3,cream,8)
    orb(X,Y-4,51,17,17,15,'FFECD0',16)
    rod((X,Y,46),(X-24,Y,59),6,cream,3)
    orb(X,Y-4,65,12,12,4,'F18B8A',12);orb(X,Y-4,70,3,3,3,'DF614B',8)
    for a,b in rings(9):orb(X+16+a*7,Y-3,52+b*9,3,3,4,cream,8)
    flower(X,Y+12,51,.38,'F06B77')
    for dx,dy,c in [(-39,-83,'FF9384'),(-54,91,'BB92DE'),(52,85,'FFD347')]:
        contact(X+dx,Y+dy,88)
        for a,b in rings(8):orb(X+dx+a*12,Y+dy+b*12,7,12,12,8,c,10)
        orb(X+dx,Y+dy,13,9,9,4,'FFE6A0',10)

def yard():
    section('Baagh / pottery garden')
    disc(568,3334,584,423,.22,'FFDFAC',64,.115)
    disc(390,3330,98,80,.38,'CDE268',36,.075)
    pot(427,3324,25,'C75F3A',True)
    block(427,3324,39);block(575,3310,42)
    contact(492,2934,940,686)
    for x,y in [(173,2927),(826,2888),(932,3133),(245,3216),(905,3452),(709,3570),(180,3467)]:
        bush(x,y,52,'7ABE4B');plant(x+66,y+19,1.4,'6AAD36','FF6B50')
    for j in range(3):
        x=861+j*61
        for i in range(7):
            a,b=ring(i,7)
            rod((x,2952,1),(x+19*a,2952+19*b,103),6,'82B72D')
            orb(x+47*a,2952+47*b,128+12*sin(i*1.6),21,8,66,'9ECB27' if i%2 else '7EB523',10,axis=(a,b,.8))
    for j in range(13):
        box(814+j*17,2994,41,16,8,82,'D99945' if j%2 else 'E6A954',3)
    block(941,2994,147,19)
    for z in (8,77):box(941,3000,z,284,13,10,'F8BA62',4)
    for x in (280,356,620,713):pot(x,3138,26,'D998C4' if x==280 else 'FF9878',x in (280,620))
    section('Shell 2')
    box(480,2970,153,530,300,306,'74BB6C',16)
    for x in (229,731):
        box(x,2970,148,42,306,297,'EB8C79',9)
        sprig(x,3126,79,1.28)
    box(480,2970,295,578,342,31,'FF9E93',14)
    box(480,2970,318,511,292,42,'FB837E',19)
    for x in (614,692):
        box(x,3122,149,70,15,113,cream,7)
        box(x,3127,149,59,13,100,'9BD584',6)
        for i in (1,-1):
            rod((x,3138,149+40*i),(x,3138,149),.2,cream,19,4)
    box(480,3127,75,157,20,150,cream,4)
    orb(480,3127,144,78,10,78,cream,24)
    box(480,3136,78,137,10,140,'AADC8D',4)
    orb(480,3136,144,68,6,68,'AADC8D',24)
    box(480,3142,109,7,8,203,cream,2)
    flower(450,3146,154,1.45,cream);orb(498,3149,86,6,6,6,gold)
    box(480,3140,5,198,46,10,cream,4)
    box(319,3129,188,79,33,12,'FFB5A0',5)
    pot(320,3126,18,gold,False,194)
def interior(i,x,y,w,d,a):
    section('Room '+str(i))
    col=['F89D75','B795E0','81BD73','79C69D'][i]
    accent=['4AAB92','5879BE','EE8868','FB9067'][i]
    def P(dx,dy):
        u,v=rot(dx,dy,a);return x+u,y+v
    def b(dx,dy,z,W,D,H,c,r=2):
        box(*P(dx,dy),z,W,D,H,c,r,a)
    b(0,0,0,2*w+20,2*d+20,6,'D08258')
    for j in range(12):
        b(0,-d+(j+.5)*d/6,3,2*w,d/6-1,3,'FFDA9F' if j%2 else 'FFD4A0',1)
    b(0,-d,76,2*w+14,12,150,col)
    b(0,-d,151,2*w+23,17,9,cream)
    for sign in [-1,1]:
        h=126 if sign<0 else 23
        b(w*sign,0,h/2,12,2*d,h,col)
        b(w*sign,0,h,18,2*d,7,cream)
        b(sign*(w+45)/2,d,10,w-45,14,20,col)
        b(sign*(w+45)/2,d,20,w-45,16,5,cream)
        b(sign*w*.52,-d+7,83,74,8,90,cream)
        b(sign*w*.52,-d+10,83,62,9,78,'84D8E0')
        b(sign*w*.52,-d+17,83,5,6,78,cream)
        b(sign*w*.52,-d+17,83,67,6,4,cream)
    disc(x,y,w*.41,d*.45,5.2,accent,32)
    disc(x,y,w*.37,d*.39,5.4,'FFF1BE',32)
    for u,v in rings(6):disc(x+u*23,y+v*23,5.55,11,11,accent,12)
    # Reading nook, worktop and a character-specific collection.
    if i not in (1,3):
        b(-w+60,-d+45,19,92,53,33,accent,5)
        b(-w+60,-d+29,40,94,16,48,accent,6)
        for s in (-1,1):b(-w+60+20*s,-d+48,42,36,31,13,cream,6)
        block(*P(-w+60,-d+45),55,42,a)
    b(w-61,-d+41,24,87,50,43,'CC7753',6)
    b(w-61,-d+40,46,94,57,7,cream)
    if i in (2,3):
        for k in range(3):pot(*P(w-87+k*26,-d+40),50/5,[gold,mint,'ED746D'][k],k==1,50)
    elif i==1:
        for k in range(5):b(w-89+k*11,-d+38,70,9,21,37+k%2*9,[gold,mint,'FA9C85'][k%3])
        orb(*P(w-30,-d+43),62,13,13,13,'FF6557')
    else:
        for k in range(3):
            X,Y=P(w-90+k*30,-d+36)
            rod((X,Y,48),(X,Y,62+k*9),8,accent)
            orb(X,Y,65+k*9,10,10,10,[gold,'FF9272','77EBCA'][k])
    block(*P(w-61,-d+41),51,36,a)
    # Keep the stove and table clear but the crop beds walkable.
    block(*P(-150 if i==3 else 0,-d+46),51,41,a)
    if i==3:
        block(*P(5,4),111,85,a)
        # Herb shelf, painted jars, flowers and a bread board.
        b(0,-d+15,96,128,23,6,'DF9465')
        for u,c in [(-44,'FE9863'),(-15,'64BBAB'),(15,'FFCA36'),(44,'E98165')]:
            pot(*P(u,-d+17),10,c,u==-44,99)
        pot(*P(w-39,d-36),17,'EE7B5C',True,6)
        block(*P(w-39,d-36),29)
        for u in [-60,60]:
            b(u,-d+14,87,5,8,19,'BE6F44')
        b(0,-d+12,67,110,5,4,'BE6F44')
        for u in [-32,0,32]:
            rod((*P(u,-d+19),66),(*P(u,-d+19),39),2,'985634')
            orb(*P(u,-d+19),35,7,3,10,'FFCC7B')
    if i!=1:return
    # The landing is always part of the stair mesh. Keep the well open above it.
    for k in range(14):
        v=67-10*k; z=6+9*(k+1)
        b(-143,v,z/2,98,9.95,z-8,'B16A44')
        b(-143,v,z-2,99,11,4,'FFCD84' if k%2 else 'FFE1A4',1)
        if k%3==0:b(-97,v,z+14,5,5,32,cream)
    rod((*P(-97,72),37),(*P(-97,-68),165),4,'E6934D')
    b(-143,-93,123,99,50,18,'FFCB81')
    section('Upstairs')
    b(53,0,126,293,252,10,'AF6451')
    for k in range(12):
        b(53,-115+21*k,131,293,20,3,'FFE0B4' if k%2 else 'FFD4AE',1)
    b(-100,-95,131,30,52,3,'FFDEAD')
    b(-144,98,126,102,52,12,'F8C897')
    for u in [-191,-96]:
        if u==-191:b(u,0,199,12,250,134,col)
        else:
            for v in [-53,-6,37,74]:b(u,v,149,5,5,34,cream)
            b(u,12,166,7,149,7,cream)
    b(0,-d,199,406,12,134,col)
    b(0,-d,269,419,16,10,cream)
    b(-16,-117,216,114,9,84,cream)
    b(-16,-110,216,100,7,73,'84DADD')
    b(-16,-104,216,5,9,73,cream)
    b(-16,-104,216,100,8,5,cream)
    for u in [-81,49]:b(u,-104,216,21,18,98,'FFF09E',7)
    b(132,-77,151,102,81,39,'9C6286',9)
    b(132,-77,172,101,80,16,'FC99A3',8)
    b(132,-99,185,68,26,15,cream,7)
    b(139,85,155,94,45,47,'5B8ABC',4)
    b(139,85,180,96,47,7,'9ED0F2')
    for k,c in enumerate(['FEA267','FFDB5A','80DCBC']):b(110+k*23,85,193,17,17,19,c)
    disc(*P(9,13),72,60,133,'A274BE')
    disc(*P(9,13),60,49,133.5,'F5BCDA')
    for u,v in rings(6):disc(*P(9+u*25,13+v*25),14,14,134,cream,16)
    disc(*P(9,13),15,15,134.2,gold)
def road(points,w=170,z=.42):
    ribbon([at(*p) for p in points],w,'FFE7B4',z)
def river(nodes,width=236):
    pts=[at(*p) for p in nodes]
    ribbon(pts,width+45,'9CC458',.74)
    ribbon(pts,width+16,'A0E7E0',.80)
    ribbon(pts,width,'4BC8D6',.86)
    ribbon(pts,width*.86,'40BED5',.91)
    # Sample exactly the same curve as the water, omitting only the decks.
    controls=[pts[0]]+pts+[pts[-1]]
    for a,b,g,h in zip(controls,controls[1:],controls[2:],controls[3:]):
        a,b,g,h=map(Vector,[a,b,g,h])
        steps=max(8,int((g-b).length/14))
        for j in range(steps):
            t=j/steps
            p=.5*(2*b+(g-a)*t+(2*a-5*b+4*g-h)*t*t+(3*b-a-3*g+h)*t**3)
            if not any(abs(p[1]-Y)<184 and abs(p[0]-X)<246 for X,Y in crossings[:3]) and not (
                abs(p[0]-crossings[3][0])<186 and abs(p[1]-crossings[3][1])<255):
                if j%3==0:block(p.x,p.y,width*.49+11)
            if j%3==1:
                disc(p.x+rng.uniform(-54,54),p.y+rng.uniform(-34,34),rng.uniform(6,36),3,1.04,'91EEE7',8)
def crossing(x,y,vertical):
    a=90 if vertical else 0
    def P(u,v,z=0):
        X,Y=rot(u,v,a)
        return x+X,y+Y,z
    def H(u):return 4+(6 if vertical else 53)*cos(pi*.5*u/255)
    section('Canal crossing '+str(crossings.index((x,y))+1))
    for i in range(34):
        u=-247.5+15*i
        box(*P(u,0,H(u)-6),15.5,193,12,['D9824D','E99B57','F9AD61'][i%3] if not vertical else ['C76F4B','D97857'][i%2],2,a)
    for s in [-1,1]:
        block(*P(0,s*93)[:2],218,16,a)
        for k in range(7):
            u=-228+k*76;h=H(u)
            rod(P(u,90*s,-6),P(u,90*s,h+65),9,'B66836',n=10)
            orb(*P(u,90*s,h+66),12,12,12,'FFD280')
        for h in [0,23,57]:
            curve([P(u,90*s,H(u)+h) for u in range(-228,229,12)],6 if h else 15,'FFD083' if h else 'A66032')
crossings=[at(*p) for p in [(699,334),(1238,334),(938,537),(1164,719)]]
def terrain():
    section('River and banks')
    box(0,2500,-55,27000,24000,69,'44B3CF')
    box(0,1030,-42,11300,11140,83,'BADC6A',20)
    # Canal meanders from the hills through both bridges to the quay.
    river([(220,225),(430,227),(614,228),(679,235),(701,265),(699,334),
           (710,367),(766,378),(861,383),(914,405),(932,441),(938,537),
           (944,617),(959,685),(1011,715),(1164,719),(1286,715),(1331,691),
           (1339,651),(1315,562),(1281,439),(1238,334),(1231,273),(1264,241),(1373,233),(1730,233)])
    river([(805,-100),(787,61),(710,142),(707,164),(737,183),(797,169),(840,141),(930,124),(1070,127),(1174,148),(1208,194),(1236,249)],181)
    for i,p in enumerate(crossings):crossing(*p,i==3)
    section('Lanes and greens')
    for u,v,w,d in [(956,244,243,78),(1001,295,202,49),(803,437,110,89),(402,486,210,70),(374,636,209,50),(1207,665,97,23)]:
        disc(*at(u,v),w*SX,d*SY,.04,'CBE279' if u%2 else 'F7DBA2',60,.023)
    road([(330,418),(423,430),(518,425),(574,410),(638,375)],132,.44)
    road([(0,527),(163,516),(289,520),(408,519),(568,489),(634,426),(669,348),(587,323),(417,318),(310,274)],195)
    road([(371,143),(455,158),(566,178),(649,197),(699,212),(735,223),(742,268),(755,327)],149,.41)
    road([(601,338),(643,339),(699,334),(782,330),(852,294),(1003,293),(1141,294),(1190,334),(1238,334),(1295,333)],178,.46)
    road([(321,519),(410,490),(509,487),(577,452),(639,394)],139,.49)
    road([(661,338),(625,458),(612,537),(594,619),(582,696)],174,.48)
    road([(610,521),(741,528),(842,531),(938,537),(1047,536),(1145,532)],146,.49)
    road([(1153,296),(1180,337),(1194,404),(1227,474),(1240,503)],140,.51)
    road([(66,696),(258,696),(603,696),(789,696),(855,700),(916,743),(1165,743),(1374,743),(1723,743)],173,.52)
    road([(1302,235),(1271,283),(1295,363),(1355,551),(1416,742)],159,.53)
    road([(1164,682),(1164,719),(1164,780)],167,.57)
    road([(464,698),(464,773)],131,.58)
    road([(782,325),(776,351),(740,349),(699,334)],118,.56)
    road([(773,387),(770,421),(751,451),(769,489),(799,527)],110,.31)
    road([(501,511),(535,529),(584,535),(621,524)],139,.48)
    road([(355,554),(387,592),(529,610),(589,613)],107,.41)
    road([(953,531),(962,506),(964,467),(962,431)],128,.46)
    for j,(u,v) in enumerate([(660,321),(743,346),(884,519),(964,520),(1175,686),(1118,743),(1217,370),(1261,302),
              (631,376),(538,488),(1022,365),(1210,439),(642,487),(718,489),(802,476),(1001,685),(903,615),(420,594),(199,570),(1105,301),(651,711),(1257,683),(1299,682),(1328,455)]):
        section('Beside the road '+str(j//6))
        x,y=at(u,v)
        for k in range(4):
            bush(x+19*k,y+32*sin(4*k),24+6*k,['5FA04A','9AC438','AA83BE','81AE45'][k],k==3)
        for k in range(4):plant(x-15+k*23,y+53+6*cos(2*k),.61+.22*(k%2),'62A82B',cream if k%2 else 'FC8774')
    for i,(u,v) in enumerate([(122,47),(230,61),(185,90),(649,125),(768,136),(854,94),(1070,62),(1148,85),(1430,174),(1540,86),(1618,155),(297,58),(321,15),(401,9),(482,11),(600,62),(674,75),(880,82),(983,99),(1076,87),(1290,68),(1383,127),(1470,90),(1565,142),(1621,81),(1247,167),(521,275),(431,272),(622,270),(976,401),(682,438),(1079,499),(1198,407),(1229,452),(1266,556),(1382,644),(237,534),(70,671),(114,669),(279,376),(93,481),(182,439),(211,240)]):
        section('Orchard '+str(i//4))
        x,y=at(u,v)
        tree(x,y,252+27*(i%4),['8BC234','A3C83F','F4B636','59B255'][i%4],(i+1)%4)
        bush(x+92,y+74,49,'79B845');plant(x-87,y+46,1.15,'4FA452',cream)
    section('Western hills')
    for u,v,r,h in [(93,246,618,980),(32,375,491,722),(215,253,409,627),(185,441,427,601)]:
        x,y=at(u,v);orb(x,y,-143,r,r*1.52,h,'51A85F' if u%2 else '64B14E',28)
        block(x,y,r+11,r*1.5);sight(x,y,r,h)
    for j in range(7):
        section('Far shore '+str(j))
        for i in range(6):
            x=-5400+(j*6+i)*270
            orb(x,-2139,-57,386,360,rng.randint(351,689),['5FB36E','69BB63','98C954'][i%3],16)
            tree(x+79,-1500,256+28*(i%3),'73AF3F',2 if i%3 else 1)
    section('Nanu garden / paddy')
    for u,v,w,d,c in [(1374,312,122,98,'FBE04F'),(1560,312,218,98,'A1D167'),
                       (1435,423,150,94,'97C656'),(1596,423,158,94,'FFDA41'),(1468,543,92,139,'F4A28E'),
                       (1596,543,153,139,'85BF5A'),(1487,676,83,89,'B2D966'),(1604,683,132,103,'FEDA3C')]:
        x,y=at(u,v)
        box(x,y,-5,w*SX,d*SY,13,c,6)
        for i in range(7):
            for j in range(8):
                X=x+(i-3)*w*.72+8*sin(j);Y=y+(j-3.5)*d*1.18+5*cos(i)
                for s in [-1,0,1]:orb(X+s*11,Y,16,6,4,21,'F8EF89' if c[0]=='F' else '64A442',6,t=s*34)
def building(u,v,w,d,stories,front,roof,style=0,label='Home'):
    x,y=at(u,v)
    if u==1051 and v==408:
        section('Shell 3')
        w,d=464,334
    else:
        section(label+' '+str(u))
        block(x,y,w/2+13,d/2+15)
    contact(x,y,w*1.68,d*1.63)
    H=stories*119+42
    sight(x,y,w*.56,H+80)
    for i in range(stories):
        z=i*119
        if i==0:
            for s in [-1,1]:
                X=x+s*w*.31; Y=y+d*.5+10
                box(X,Y,57,51,16,14,'D9714B',3)
                for k in [-1,0,1]:
                    orb(X+15*k,Y,66,11,11,10,'7DB54D',10)
                    if u<1000 or k==0:flower(X+15*k,Y+9,73,.46,gold if k else 'F65B68')
        box(x,y,z+78,w,d,156,front,10)
        box(x,y,z+13,w+7,d+7,23,cream,6)
        for s in [-1,1]:
            # Recessed shutters and lintels on three sides.
            for r in [0,1]:
                X=x+s*(w*.5+3 if r else w*.31);Y=y+(0 if r else d*.5+4)
                for j,c in enumerate([cream,'71B8CE']):
                    box(X+s*j*5*r,Y+5*j*(1-r),z+93,38-10*j if not r else 9,9 if not r else 51-11*j,51-10*j,c,3)
                box(X,Y,z+64,48 if not r else 12,12 if not r else 61,8,cream,3)
        box(x,y,z+152,w+26,d+26,18,roof,7)
        if i+1<stories:
            box(x,y+d*.54,z+165,w+13,8,8,cream,3)
            for n in range(8):box(x+(n-3.5)*w/7,y+d*.54,z+150,4,6,32,cream)
    if style==0:
        for sign in [-1,1]:
            co=sign*w*.25
            a=Vector((x,y,H+66));b=Vector((x+co*2+sign*17,y,H-1))
            # Pitched front gable with a solid triangular face.
            for dy in [d*.5,-d*.5]:
                mesh([((x,y+dy,H+63),(0,1,0)),((x-w*.5,y+dy,H-12),(0,1,0)),((x+w*.5,y+dy,H-12),(0,1,0))],[0,1,2],front)
            rod(a+Vector((0,d*.53,0)),b+Vector((0,d*.53,0)),8,roof)
            A=a+Vector((0,d*.56,0));B=b+Vector((0,d*.56,0))
            N=(.4*sign,0,.82)
            mesh([(p,N) for p in [A,B,A-Vector((0,1.12*d,0)),B-Vector((0,1.12*d,0))]],[0,1,2,1,2,3],roof)
    else:
        box(x,y,H+8,w+22,d+23,28,roof,13)
        box(x,y,H+29,w-27,d-23,21,roof,10)
    Y=y+d/2
    for j,c in enumerate([cream,'39A9B1' if u%3 else 'E67B37']):
        box(x,Y+4+5*j,41,72-15*j,12,82,c,4)
        orb(x,Y+4+5*j,81,36-7.5*j,6,36-7.5*j,c,18)
    orb(x+18,Y+17,52,4,4,4,gold,8)
    box(x,Y+21,4,93,47,8,'F0C892',3)
    if u==775:
        for i in range(3):box(x,Y+7,H+5+i*21,235-72*i,22,37,'FFCC35',6)
        box(x,Y+19,141,149,21,38,'F67358',6)
        orb(x,Y+27,188,24,9,24,'74BCD6',16)
        for i in range(9):orb(x+(i-4)*16,Y+31,140,4,4,4,'FFF5B1',8)
    if u==1159:
        for w,h in [(15,51),(51,15)]:box(x,Y+12,165,w,17,h,'E96951',4)
    if label=='Bazar':
        for i in range(9):box(x+(i-4)*w/9,Y+24,127,w/9,56,19,roof if i%2 else cream,6)
        for s in [1,-1]:
            box(x+s*w*.35,Y+35,31,w*.26,48,60,'9D543D',6)
            for j in range(3):orb(x+s*w*.35+(j-1)*15,Y+35,67,9,8,9,[gold,'8CB53C','FF7851'][j],10)
def village():
    colors=['F96755','67C1D4','6BBE86','FFCD49','EB85BC','7278C7','AC99DB','FFD68B']
    # Measured centres and silhouettes of the little town neighbourhoods.
    plots=[
        (841,351,168,157,1,6,1),(905,348,245,164,1,7,0),(987,348,177,151,1,7,1),
        (1047,352,165,146,1,2,3),(1110,332,238,142,1,1,1),
        (989,429,157,153,1,2,3),(1051,408,249,165,2,2,4),(1130,427,264,194,3,6,5),
        (1015,489,329,186,2,3,0),(1140,494,183,122,1,7,0),
        (1051,558,171,163,1,1,3),(1121,560,268,139,1,2,1),
        (1017,595,167,151,1,0,0),(1063,654,306,258,3,4,1),
        (1159,657,296,243,1,2,2),(1249,664,302,224,2,5,3),
        (1270,594,119,117,1,0,5),(1275,617,128,106,1,5,0),
        (796,552,298,151,1,7,0),(689,548,253,158,1,0,5),
        (664,584,153,118,1,6,5),(666,610,205,162,1,7,0),
        (692,654,253,196,1,1,5),(775,650,336,237,1,3,3),
        (859,585,186,212,1,4,0),(855,649,184,193,1,1,5),
        (293,565,202,181,1,1,0),(353,570,286,191,1,6,5),
        (460,580,168,118,1,7,5),(554,582,228,153,1,1,5),
        (195,651,395,180,1,7,3),(281,652,261,171,1,2,0),(360,654,277,191,1,6,4),
        (463,648,548,209,1,4,3)]
    for u,v,w,d,n,f,r in plots:
        label={775:'Mayapur theatre',1159:'Dr Fox clinic',1063:'Library',195:'Monkeymia shop'}.get(u,'Bazar' if v>640 and u<550 else 'Home')
        building(u,v,w,d,n,colors[f],colors[r],int((n>1 and u!=905) or label=='Bazar' or u in (1110,775,195,360)),label)
    x,y=at(558,656)
    section('Letter box')
    box(x,y,44,56,53,89,'E79123',8)
    box(x,y,88,68,61,15,gold,7)
    box(x,y+25,61,36,6,8,'AB4135')
    block(x,y,42)
def fair():
    x,y=at(798,441)
    section('Mayapur Mela / frame')
    for s in (-1,1):
        for dx in (-110,110):
            rod((x+dx,y+s*55,1),(x,y+s*55,244),12,'287892')
        rod((x-123,y+s*55,6),(x+123,y+s*55,6),10,'C27636')
    rod((x,y-68,244),(x,y+76,244),21,'FFA554')
    block(x,y,139,77);contact(x,y,492,192)
    section('Wheel')
    for r in [180,200]:
        curve([(x+r*cos(i*pi/32),y,244+r*sin(i*pi/32)) for i in range(65)],6,'479BCC')
    for i,(a,b) in enumerate(rings(8)):
        rod((x,y,244),(x+200*a,y,244+b*200),5,'4BA1C5')
    orb(x,y+64,244,33,19,33,'FB886A')
    for i,(a,b) in enumerate(rings(8)):
        section('Gondola '+str(i))
        X=x+200*a;Z=244+200*b
        c=['FFCB31','F887A9','FF955C','5AD2BD'][i%4]
        orb(X,y,Z-18,36,26,17,c,14)
        box(X,y,Z+20,70,49,10,c,5)
        for dx in (-28,28):rod((X+dx,y,Z-17),(X+dx,y,Z+20),2,cream)
    for i,(u,v) in enumerate([(721,438),(760,464),(871,444),(688,502),(746,497),(870,493)]):
        x,y=at(u,v);section('Mela stall '+str(i))
        c=['EB88AD','FFB923','FBB937','F4BC36','64BECE','ED8BBF'][i]
        block(x,y,101,76);contact(x,y,298,216)
        if i==5:
            vase(x,y,0,[(79,0),(92,12),(96,28),(94,39),(76,43)],gold)
            for j in range(12):
                a,b=ring(j,12);f,g=ring(j+1,12)
                mesh([((x+a*94,y+b*94,109),(a,b,.6)),((x+f*94,y+g*94,109),(f,g,.6)),((x,y,192),(a,b,.6))],[0,1,2],cream if j%2 else c)
                if j%2:rod((x+a*69,y+b*69,33),(x+a*69,y+b*69,122),3,gold)
            orb(x,y,193,8,8,8,gold)
        else:
            box(x,y,31,179,110,63,c,7)
            box(x,y,63,192,123,9,cream,3)
            for dx in (-78,78):rod((x+dx,y,64),(x+dx,y,153),5,'BD6E41')
            for j in range(9):
                box(x+(j-4)*22,y,151,22,127,24,cream if j%2 else c,6)
                orb(x+(j-4)*22,y+57,142,11,8,17,cream if j%2 else c,10)
            for j in range(5):orb(x+(j-2)*27,y+35,81,13,13,14,['EB5145','8DC446','FFBC3B'][(i+j)%3],10)
            if not i:
                for j in range(5):
                    rod((x-81,y,91),(x-149+j*26,y,190+j%3*28),1,cream)
                    orb(x-149+j*26,y,190+j%3*28,17,17,24,['FE9A7E','6BCAC8','FDA343'][j%3])
def palace():
    section('Kumira / palace')
    x,y=at(415,357);block(x,y,677,482);contact(x,y,1642,1241);sight(x,y,615,724)
    wall='F78473';tile='F96457'
    box(x,y,205,1190,813,411,wall,39)
    for s in [-1,0,1]:
        X=x+s*370
        z=415 if s else 527
        r=185 if s else 244
        box(X,y,z*.5,r*1.95,795,z,wall,19)
        vase(X,y,z,[(r*.8,-14),(r+3,3),(r*1.05,33),(r,88),(r*.87,140),(r*.60,191),(r*.18,231),(9,254)],tile,32)
        vase(X,y,z,[(r,4),(r*1.1,9),(r*1.1,17),(r,24)],'FFB597')
        orb(X,y,z+267,14,14,21,cream)
        for k in [-1,0,1]:
            dx=X+85*k
            box(dx,y+409,312,51,12,71,'FFBAA9',5)
            orb(dx,y+409,345,25,7,33,'FFBAA9')
    for i in (-1,1):
        X=x+i*610
        vase(X,y-143,0,[(77,0),(76,597),(97,612),(97,625),(75,645),(99,661),(94,717),(66,757),(11,807)],tile)
        orb(X,y-143,814,14,14,21,cream)
    for k,c in enumerate(['FFC5AE','D9544D','FFADA0']):
        box(x,y+418+k*8,87,283-42*k,19,174,c,6)
        orb(x,y+418+k*8,170,141-21*k,9,121-18*k,c,22)
    for i in [-3,-2,2,3]:bush(x+i*135,y+435,83,'69AE52')
def dock():
    section('Quay')
    # The boardwalk, school boat and two rowboats occupy the painted river edge.
    for u,v,w,d in [(836,776,1850,44),(946,816,355,91)]:
        x,y=at(u,v)
        box(x,y,-10,w*SX,d*SY,29,'CB7453',9)
        for k in range(int(w/6)):
            X=x-w*SX/2+k*33.6
            box(X,y,3,32.9,d*SY-2,4,['E6976D','E68E65','E18861'][k%3],1)
    for u in range(0,1700,44):
        x,y=at(u,860 if 771<u<1124 else 798)
        rod((x,y,-75),(x,y,28),12,'9C5540');orb(x,y,28,12,12,5,'FFE2AB',8)
    for u in [874,940]:
        x,y=at(u,814);block(x,y,67,36)
        box(x,y,31,119,52,8,'FFB56D',3)
        for s in [-1,1]:box(x+s*48,y,18,9,47,32,'945439')
    building(1047,814,218,202,1,'FCA981','E85950',0,'Ticket booth')
    section('Sampan / boat school')
    x,y=at(471,824)
    orb(x,y,14,441,137,92,'FFBC2C',32)
    for s in [-1,1]:
        line3([(x+s*244,y,5,75),(x+s*361,y,64,54),(x+s*412,y,149,29),(x+s*394,y,203,5)],'FFD23B')
    box(x,y,140,394,166,112,'4CAED4',15)
    box(x,y,199,438,174,19,'F99764',7)
    for dx in [-122,0,122]:
        orb(x+dx,y+84,149,36,12,36,'F17669',20)
        orb(x+dx,y+93,149,26,9,26,'A1F0E4',20)
    rod((x,y,199),(x,y,694),9,'BF6940')
    orb(x,y,451,179,15,209,'FFD3D7',30)
    for j in [-1,1]:rod((x,y+18,404),(x+140*j,y+18,522),4,'EF92AF')
    rod((x,y+17,191),(x,y+17,667),5,'F98286')
    # Upper school deck, handrail, pennant and window awnings.
    for dx in [-153,-93,93,153]:
        rod((x+dx,y+48,196),(x+dx,y+48,269),7,'B36446',n=10)
        orb(x+dx,y+48,269,9,9,9,cream,10)
    box(x,y+48,239,368,12,10,'F7D07B',4)
    box(x,y+47,263,373,15,14,'FFA95B',5)
    box(x,y-14,220,244,54,40,'FFCB6D',12)
    rod((x-159,y,196),(x-159,y,415),5,'AD5F3E')
    mesh([((x-159,y,415),(0,1,0)),((x-244,y+19,392),(0,1,0)),((x-159,y,368),(0,1,0))],[0,1,2],'F35E53')
    for X in [-167,0,166]:
        rod((x+X,y+103,176),(x+X,y+103,197),6,'B96B41')
    for u in [1226,1344]:
        X,Y=at(u,817)
        orb(X,Y,-12,158,69,39,'B95C39',18)
        orb(X,Y,1,141,56,35,'FFAF68',18)
        for a in [-1,1]:box(X+a*64,Y,36,22,102,9,cream,4)
    for i in range(275):
        x=rng.uniform(-5640,5500);y=rng.uniform(7000,8860)
        disc(x,y,rng.uniform(13,77),rng.uniform(3,7),-19,'92E5EA',10)

# Reusable props have local origins. Town loads one mesh per shape, and
# SupperView shares them across beds, kitchens and place settings.
def supper():
    def prop(name): section('Supper/'+name)
    def leaves(x,y,z,size=1):
        for j,(dx,dy) in enumerate(rings(5)):
            orb(x+dx*8*size,y+dy*8*size,z+7*size,6*size,5*size,13*size,
                ['A7D62A','539F3F','97CE3F','63B53C','B7DF4E'][j],12,axis=(dx,dy,1.25))
    wood='C27947'
    section('Kitchen garden')
    disc(-302,1185,450,318,1.9,'BDD85F',60,.026)
    disc(-302,1178,416,286,2.1,'ECDC88',60,.03)
    for x in [-437,-167]:
        box(x,1254,6,229,181,11,wood,5)
        box(x,1254,12,223,174,8,'F6AE69',4)
        box(x,1254,15,211,161,6,'A75E39',3)
    for x in [-490,-114]:
        y=1045
        block(x,y,36);contact(x,y,197,143)
        rod((x,y,0),(x,y,136),21,'95482D',12,14)
        for s in [-1,1]:
            rod((x,y,56),(x+s*54,y,126),12,'95482D',8)
            orb(x+s*41,y,141,71,65,65,'68AD37' if s<0 else '84C231',22)
        orb(x-8,y,172,86,70,62,'93C939',22)
        leaves(x+48,y+5,5,1.26);leaves(x-42,y+18,5,.96)
    for i in range(12):
        x=-620+i*57
        box(x,918,32,13,13,64,'CF8949',4)
        orb(x,918,64,8,8,8,'F2AE60')
    for z in [26,51]:box(-306,918,z,646,8,9,'EBAC62',3)
    block(-306,918,334,16)
    for x,y in [(-610,1394),(-46,1397),(-323,1002),(-589,1095),(29,1081)]:
        leaves(x,y,4,1.4)
        for i in range(3):
            X=x+i*14-15
            rod((X,y,2),(X,y,34+i%2*9),2,'79A942')
            orb(X,y,34+i%2*9,7,7,7,['FFF7D2','FFD33B','FF8A69'][i])
    for x in [-606,2]:
        block(x,1240,48,45);contact(x,1240,124)
    # Seed crate with six individually removable beans.
    box(-606,1240,23,87,64,43,'B3653B',5)
    for z in [11,35]:
        box(-606,1240,z,93,69,15,'F2A259',2)
    box(-606,1240,44,80,56,5,'8A4931',2)
    orb(-606,1276,24,15,3,15,cream)
    orb(-606,1279,24,5,3,10,'AC5A26',10,t=32)
    # Stone well with a dip bucket.
    vase(2,1240,0,[(0,3),(44,3),(44,42),(47,46),(47,52),(35,52),(34,34),(0,32)],'E99B68')
    vase(2,1240,0,[(44.55,39),(49.6,42),(49.6,54),(33.9,54),(33.9,45)],'FFE1A8')
    for x in [-33,37]:rod((x,1232,0),(x,1232,103),5,wood)
    rod((-42,1232,100),(46,1232,100),5,'D88440')
    rod((2,1232,99),(2,1232,81),2,'A26040')
    vase(2,1232,59,[(0,0),(12,0),(16,24),(13,24),(11,4),(0,4)],'45ACBA')
    prop('Water')
    orb(0,0,0,34,34,4,'29CCE6',22)
    orb(8,12,3,12,3,1,'B7FFFF')
    prop('Bean')
    orb(0,0,0,9,8,13,'FFE37E',14,t=40)
    orb(2,6,1,3,3,8,'DD8D2D',10,t=40)
    prop('Apple')
    for s in [-1,1]:orb(s*6,0,0,14,17,18,'FF4438',16)
    rod((0,0,10),(4,0,25),2,wood)
    orb(10,1,22,5,5,10,'C7ED45',12,t=62)
    orb(-8,14,9,4,3,5,'FFBB98')
    for j,name in enumerate(['Soil','Sown','Growing','Ripe']):
        prop(name)
        orb(0,0,0,30,32,7,['D08352','C37244','683B2C','7D4831'][j],16)
        if j==0:orb(0,0,6,12,13,2,'985536')
        if j==1:
            for x in [-9,9]:orb(x,1,7,6,7,8,'FFE079',12,t=34)
        if j==2:leaves(0,0,6,.78)
        if j==3:
            vase(0,0,3,[(3,0),(11,8),(17,24),(16,29),(10,32),(0,33)],'FF8028',18)
            leaves(0,0,34,1.12)
            for z in [15,24]:orb(2,15,z,7,2,1.3,'FFB442')
    prop('Stove')
    box(0,0,24,84,62,47,'287D81',6)
    box(0,0,50,90,69,9,'FFF2D0',4)
    box(0,32,21,59,4,28,'173E4A',4)
    for s in [-1,1]:orb(s*34,32,35,5,4,5,'FFB142')
    rod((0,0,54),(0,0,58),27,'3B5151',n=24)
    vase(0,0,58,[(0,0),(20,0),(26,7),(26,22),(28,24),(28,26),(22,26),(22,6),(0,6)],'F05A36')
    for s in [-1,1]:box(s*29,0,77,17,8,6,'8A3825',3)
    prop('Cooking')
    orb(0,0,84,27,27,6,'FFAA49',18)
    orb(0,0,92,7,7,6,'994739')
    for x in range(-2,3):orb(x*10,36,20,6,3,10-abs(x)*2,'FFB12F')
    prop('Steam')
    for x in [-10,9]:
        for j in range(3):orb(x+3*sin(j*3+x),0,j*11,4+j,4+j,6,'FFF9E7',10)
    prop('Soup')
    orb(0,0,82,23,23,5,'FFD14D',16)
    for x in range(-1,2):orb(x*12,5,86,5,5,4,['FF7A19','84C437','FF4636'][x+1])
    prop('Table')
    for x in [-54,54]:
        for y in [-30,30]:rod((x,y,0),(x,y,29),6,wood)
    box(0,0,28,150,94,11,'CC7647',5)
    box(0,0,33,151,95,7,'FFBF71',3)
    box(0,0,37,27,93,2,'E95A43',1)
    for i in range(5):orb(0,15*i-30,38,5,5,1,cream)
    for x in [-37,37]:
        for y in [-24,24]:
            vase(x,y,36,[(0,0),(14,0),(19,5),(18,6),(13,3),(0,3)],'FFFAE4')
    prop('Meal')
    vase(0,0,0,[(0,0),(10,0),(15,10),(15,12),(0,12)],'51B9BC')
    orb(0,0,12,14,14,4,'FFCE49')
    for j,(a,b) in enumerate(rings(5)):
        orb(8*a,8*b,15,4,4,4,['B4CA33','FB5D39'][j%2],8)
    prop('Seat')
    for x in [-16,16]:
        for y in [-12,12]:rod((x,y,0),(x,y,14),4,wood)
    box(0,0,15,47,39,8,'F4A259',4)
    box(0,0,21,44,38,8,'FF896B',4)
    # Rotate the facial features around their own centre together. The same
    # expression works at the doorway and at the steeper supper camera.
    for i,(fur,shirt) in enumerate([('B889CA','0C9382'),('E78351','EA3C46'),('60BFC2','8251BA')]):
        for sit in [False,True]:
            prop(['Nani','Friend1','Friend2'][i]+('Sitting' if sit else ''))
            ink='452426'
            for s in [-1,1]:
                if sit:
                    orb(s*8,13,10,7,11,7,shirt,16)
                    orb(s*8,21,4,6,6,8,'683947',16)
                else:
                    orb(s*8,0,10,5.4,5.6,10,fur,16)
                    orb(s*8,2,4,6.4,7.7,5,'6C3D47',16)
                line3([(11*s,0,36,5),(17*s,1,31,4.9),(20*s,4,25,4.7),
                      (21*s,10,24 if sit else 20,4.5)],fur)
                orb(s*21,10,24 if sit else 20,4.55,4.6,4.6,fur,14)
                orb(s*16,1,32,6.4,6.8,8,shirt,16,t=-26*s)
            if i==0:
                vase(0,0,0,[(0,8),(19,8),(19.6,10),(15.7,23),(14.9,35),(12,42),(0,42)],shirt,28)
                vase(0,0,0,[(19.4,9),(19.8,10),(19.1,12)],'FFD76E',28)
                for j in range(9):
                    a=j/8
                    orb(-13+a*26,9+sin(pi*a)*7.1,16+a*23.8,5.7,2.46,7,'43BB9C',16,t=41)
                curve([(-14,8,12),(-10,15,16),(-2,17.8,22),(7,15,30),(13,12,37)],1.23,'FFDA70')
                for j in range(7):
                    a=(j-3)/3
                    orb(a*10,15-3*a*a,30+4*a*a,2,2,2,'FFBD26')
            else:
                orb(0,0,15,14,11,6,'294367',18)
                vase(0,0,0,[(0,16),(15,16),(15.6,18),(14.7,33),(12,41),(0,41)],shirt,24)
                flower(0,15,25,.45,'FFCA45' if i==1 else 'FBA8A1')
            data=batches[group][0]
            head_start=len(data)
            for s in [-1,1]:
                if i==2:
                    orb(s*14,-3,83,7,6,16,fur,18,t=s*13)
                    orb(s*14,1,83,3,2.5,11,'FFAFA6',14,t=s*13)
                else:
                    orb(s*21,-3,77,8.6,7.6,9.6,fur,18)
                    orb(s*21,1,77,5.3,4.2,6.5,'F5A287',16)
            # Rounded profile and cream lower band, drawn as adjoining rings.
            rows=[(38,.1),(39,14),(41,21.5),(44,27),(47,29.8),(51,31.5),(55,32),
                (60,31.8),(67,30.4),(72,28.4),(76,25),(79,20),(81,13),(82,.2)]
            for stripe,c in [(rows[:7],'FFDBA1'),(rows[6:],fur)]:
                pts=[]
                for j,(h,r) in enumerate(stripe):
                    H,R=stripe[min(j+1,len(stripe)-1)]
                    h0,r0=stripe[max(0,j-1)]
                    for a,b in rings(48):
                        normal=Vector((a*(H-h0),1.42*b*(H-h0),r0-R)).normalized()
                        pts.append(((a*r,.70*b*r,h),normal))
                mesh(pts,joins(48,len(stripe)),c)
            if i==0:
                orb(0,-6,84,14,12,11,'FFF4DF',24)
                orb(0,-5,79,15,12,4,'FBB538',20)
                for s in [-1,1]:
                    orb(s*13,7,78,14,7,5,'FFF8EA',20,t=16*s)
            for s in [-1,1]:
                ex=s*9-.6
                if i==0:orb(ex,20,63,9.7,3.8,9.9,'653645',28)
                orb(ex,21,63,8.25,3.76,8.75,'FFF9ED',26)
                orb(ex+.7,24.2,62.4,5.23,1.73,5.8,ink,22)
                orb(ex-.93,25.95,64.8,1.15,.45,1.2,'FFFFFF',12)
                curve([(ex-3,19,73),(ex,19.2,73.75),(ex+3,19,73)],.59,ink)
            if i==0:rod((-2.5,23.4,63),(1.4,23.4,63),.85,'653645')
            orb(31.6,3,55,3,3.2,3,ink,18)
            curve([(-17,16.6,50),(-14,18.9,48),(-11,19.7,48),(-8,20.3,49.5)],.72,ink)
            co,si=cs(24)
            for k in range(head_start,len(data),28):
                X,H,Z,nx,nh,nz=struct.unpack_from('<6f',data,k)
                struct.pack_into('<6f',data,k,X,60+(H-60)*co-Z*si,(H-60)*si+Z*co,nx,nh*co-nz*si,nh*si+nz*co)

def handwork():
    offset()
    # Shade gardens around the two doors. Shared shell IDs make the additions
    # lift with their respective buildings when the player crosses a threshold.
    for number,x,y in [(0,434,994),(1,1154,1250)]:
        section('Shell '+str(number))
        def at_home(u,v):
            dx,dy=rot(u,v,31)
            return x+dx,y+dy
        def flowerbox(u,v,z,w,body):
            X,Y=at_home(u,v)
            box(X,Y,z,w,21,15,body,3,31)
            box(X,Y,z+6,w+5,23,5,'FFE9B1',2,31)
            for j in range(7):
                dx=(j-3)*w*.136
                X,Y=at_home(u+dx,v+4*sin(j))
                orb(X,Y,z+11,9.6,9.5,8+3*(j%2),'66AD3C' if j%2 else '98C244',12)
                if j%2==1:
                    flower(X,Y+6,z+19+4*sin(j),.57,'FFD227' if j==3 else 'FF4261')
                if j in (0,5):
                    for k in range(3):orb(X+2*(-1)**k,Y+11,z+7-k*6,5,3,7,'6CAA44',10,25*(-1)**k)
        for s in [-1,1]:
            if number==0:
                flowerbox(133*s,168,85,61,'E57E44')
                flowerbox(78*s,132,271,61,'D7603C')
                X,Y=at_home(s*201,196)
                pot(X,Y,14,'65ABAC',True,51)
                # A small brass bell with a terracotta bead on the veranda.
                X,Y=at_home(s*62,216)
                rod((X,Y,182),(X,Y,153),1.4,'D09028')
                vase(X,Y,140,[(10,0),(10,3),(8,5),(7,12),(3,15),(0,15)],'FFB526')
                orb(X,Y,138,3,3,4,'C4622E',8)
            else:
                flowerbox(s*89+6,80,239,55,'9680C8')
                flowerbox(s*108+9,249,52,74,'C27862')
                X,Y=at_home(9+s*87,265)
                pot(X,Y,16,'FA9370',True)
                X,Y=at_home(9+s*72,245)
                rod((X,Y,151),(X,Y,125),1.6,'A86A36')
                orb(X,Y,123,9.6,9.6,12,'FFC644',16)
                orb(X,Y,111,4,4,4,'D67B26',10)
        if not number:
            X,Y=at_home(0,229)
            flower(X,Y,194,1.18,'F05D5D')
        # A short string of leaves at the end of each rail.
        for s in [-1,1]:
            left,v,z=(s*232,227,102) if number==0 else (s*144,247,63)
            points=[]
            for j in range(11):
                X,Y=at_home(left-s*j*7,v+5)
                Z=z-13*sin(pi*j/10)
                points.append((X,Y,Z))
                orb(X,Y+3,Z-3,5.7,2.8,8.3,'4D9B50' if j%2 else 'ACCA3E',10,t=35*(-1)**j)
                if j in [0,5,10]:flower(X,Y+5,Z+2,.47,'FF6A7C')
            curve(points,1.4,'539549',6)
    section('Little lane / moorings')
    # Pebbles and short reeds flank the pads without changing navigation.
    for j,(x,y) in enumerate([(334,1437),(387,1442),(464,1589),(531,1610),
            (692,1655),(785,1517),(973,1726),(1030,1738),(1192,1604),(1290,1808),(1375,1817)]):
        for k in range(3):
            u=x+k*14;v=y+sin(2.9*k+j)*5+k*4
            orb(u,v,3,10+k%2*5,9.8,4.1+2*(k%2),['F2CF98','D9AC82','FFF2CC'][(j+k)%3],12)
        if j not in (3,5,6,7):
            for k in range(6):broadleaf(x,y,3,18+k*55,18+k*3,13+k*3,6,'93C639' if k%2 else '68AA3C')
            for k in range(2):
                z=34+10*k
                line3([(x+5*k,y,2,1.5),(x-4+7*k,y,17,1.3),(x-6+11*k,y,z,1.1)],'5E9543',6,3)
                orb(x-6+11*k,y,z,3.4,3.5,7.4,'DD8550',10,t=-10+10*k)
    for x,y in [(345,1508),(658,1598),(754,1554),(1039,1717),(1308,1704),(1352,1733)]:
        for k in range(2):
            disc(x+15*k,y-13*k,13-3*k,11-2*k,1.78,'70BF71' if k else 'A4D853',16)
    for j in range(16):
        u=313+j*69
        X=u;Y=1476+(u-316)*.25+(-1)**j*106
        disc(X,Y,18+j%4*3,9+j%3,.69,'F9DE9F',12,.06)
        disc(X+24,Y+4,5,4,.74,'F6C887',10)
    section('Kitchen garden')
    for X in [-437,-167]:
        for s in [-1,1]:
            for p in range(8):box(X+s*109,1177+p*22,15,9,4,10,'BB6E39',1)
        for dx in [-73,0,73]:
            for dy in [-33,33]:
                for i in range(4):
                    orb(X+dx+15*cos(i*1.72),1254+dy+16*sin(i*1.72),18.1,4.5,3,1.8,'C5804A',8)
    for X in [-490,-114]:
        for j in range(7):
            angle=j*pi*2/7
            line3([(X,1045,21,14),(X+17*cos(angle),1045+12*sin(angle),8,7),
                (X+36*cos(angle),1045+27*sin(angle),4,.85)],'93553A',9,3)
        for i in range(5):
            xx=X+(i-2)*33
            yy=1045+45+13*sin(i)
            z=190+8*cos(i)
            for sign in [-1,1]:
                orb(xx+sign*7,yy,z,6,7,14,'C2DA3C' if sign<0 else '599E35',12,sign*55)
        for j in range(3):
            flower(X-54+j*38,1108-j%2*12,158+j*12,.5,'FFE8B2')

    # Nani's front path, hanging mango leaves and decorated supper doorway.
    section('Shell 3')
    X,Y=at(1051,408)
    Y+=167
    for s in [-1,1]:
        pot(X+s*92,Y+26,21,'EA8953' if s<0 else 'AB77AB',True)
        sprig(X+s*198,Y+12,42,.86)
        box(X+s*61,Y+10,68,8,17,109,'FFEABE',3)
        rod((X+s*88,Y+18,130),(X+s*88,Y+18,108),1.9,'864622')
        orb(X+s*88,Y+18,104,10,9,15,'FFB722',16)
        orb(X+s*88,Y+18,87,3,3,4,'CA5934',12)
        for i in range(12):
            u=X+s*(189+13*sin(i*.6))
            v=Y+16
            z=165-6*i
            orb(u,v,z,8,5,12,'80A22E' if i%2 else 'A4CC41',12,s*(-1)**i*43)
            if i%4==0:flower(u,v+5,z,.57,'FFB646' if i==0 else 'FF6762')
    flower(X,Y+18,115,1.12,'FFFFC5')
    for j in range(7):
        orb(X+(j-3)*21,Y+17,138-8*sin(pi*j/6),5,4,9,'B9D939' if j%2 else '6DA83C',10,(j-3)*8)
    section("Supper path")
    for j in range(5):
        disc(X+8*sin(j*1.5),Y+59+38*j,31+4*cos(j),14,.64,'FFDB99' if j%2 else 'EEC780',26,.045)
    section('Shell 2')
    offset(1486,1260)
    box(328,3130,165,126,24,11,'EE7271',5)
    pot(298,3131,19,'F8AA48',False,171)
    pot(355,3131,13,'AB77AF',False,171)
    section('Kumira / rose garden')
    offset(-1240,1480)
    for i in [-1,1]:
        X=-574+122*i
        for j in range(8):
            orb(X+9*i*sin(j),2183,195-j*14,10,5,16,'6DBD54' if j%2 else '4C9341',12,(-1)**j*43)
            if j in [0,3,6]:
                flower(X+8*i,2194,194-j*14,1,'FF5A77' if j!=3 else 'FFF5BC')
    for X,Y in [(-1106,2215),(-976,2235),(-811,2276),(-391,2220),(-326,2207)]:
        for a in [0,45,90,135,180]:
            broadleaf(X,Y,0,a,37,32,11,'7AAC34' if a%2 else 'AACB3F')
        flower(X,Y,30,.9,'F6646C')
    offset()

def miniatures():
    # Cartographic pieces use the plan's original two axes, in units of SX.
    # sin(pitch) = SX/SY. A front door at (u,v) therefore stays on (u,v).
    offset()
    section('Town miniatures')
    def M(v): return v*SY/SX
    def moss(x,y,w,h,c):
        disc(x,M(y),w,M(h),1,c,40,.052)
    def roof(x,y,z,w,d,h,c):
        # Unbroken ellipsoidal domes, with a narrow scalloped cream lip.
        orb(x,M(y),z,w,M(d),h,c,48)
    def bloom(x,v,z,col,r):
        for a,b in rings(5):
            orb(x+r*.6*a,M(v)+r*.63*b,z+1,r*.55,r*.55,r*.5,col,10)
        orb(x,M(v),z+2.1,.52*r,.52*r,.52*r,gold,10)
    def mark(x,v,size=1):
        for off in [-3,2]:
            disc(x+off,M(v+off*.55),size*(7 if off==2 else 4),1.7,2,'B2F2F4',12)
    def lily(x,v,size=1):
        disc(x,M(v),8*size,9*size,2,'81B839',18)
        disc(x-6,M(v+4),4.7*size,5*size,2,'B1D341',14)
        bloom(x-1,v,4,'FFACBF',4.95*size)
    def tuft(x,y,z,c,h=8):
        for i in [-1,0,1]:
            orb(x+2*i,y,z+h*.25,1.7,1.9,h*.54,c,8,i*43)
    def bushlet(x,v,w,c='72A940'):
        y=M(v)
        orb(x,y,.9,w,w,w,c,14)
        orb(x-w*.75,y+1,1,w*.54,w*.59,w*.66,'ABD546',12)
        for i in range(3):
            orb(x+(i-1)*.56*w,y+w*.52,w*(.65 if i==1 else .35),2.3,2.3,2.5,cream if i==1 else 'FF8F86',8)

    # Sheela's jade roof belongs to the same house at both zoom levels.
    # The shallow domes meet the existing cream eaves, leaving the facade clear.
    roof(913,222,36,67,24,12,'63A88A')
    x=915
    y=M(219)
    vase(x,y,50,[(44,0),(46,4),(46,27),(42,31),(0,31)],'FD9B79',48)
    vase(x,y,49,[(0,0),(47,0),(48,3),(48,4),(0,5)],'FFE0B2',48)
    for i in range(-6,7):
        a=i*.232
        X=x+47*sin(a);Y=y+47*cos(a)
        if i%2:
            box(X,Y,66,12,2,13,'FFE6B4',.66,-i*13.3)
            box(X+sin(a),Y+cos(a),66,7,1.9,9,'D65344',.67,-i*13.3)
        rod((X,Y,52),(X,Y,59),.86,cream)
        if i>-6:
            rod(last,(X,Y,59),.95,cream)
            rod((last[0],last[1],52),(X,Y,59),.61,cream)
        last=(X,Y,59)
    roof(915,219,82,49,18.7,18,'5FA787')
    for i in range(-10,11):
        orb(915+47*sin(i*.15),y+34*cos(i*.15),78,3.36,2,2.72,cream,10)
    orb(915,y,100,6,6,3.4,cream)
    orb(915,y,105,3.5,3.5,4.5,'F76553')
    # Pond, pads, paper boats on the lane.
    ribbon([(849,M(256)),(908,M(263)),(1038,M(276)),(1096,M(274))],19,'86DAD1',1)
    for x,v in [(850,256),(1096,274)]:orb(x,M(v),.7,8,9,1.6,'92DCCF')
    for x,v,c in [(881,260,'FF6180'),(952,266,'FFD231'),(1042,275,'B47AFA')]:
        orb(x,M(v),1.6,8.5,8,1.8,'90BE30',16)
        bloom(x,v,4,c,5.8)
    for x,v,c in [(855,257,cream),(913,264,'FF514A'),(986,272,'FFA800')]:
        y=M(v)
        for s in [-1,1]:rod((x,y,4),(x+s*8,y,7),3.6,c,1)
        mesh([((x+q,y,5+h),(0,1,0)) for q,h in [(-4,0),(-1,8),(5,0)]],[0,1,2],cream)
    # Tiny kitchen garden, two bearing trees, raised beds and a tiled well.
    moss(784,252,37,40,'D1E772')
    for x in (755,805):
        y=M(234)
        rod((x,y,1),(x,y,26),3.7,'A55639')
        orb(x,y,31,19,16,16,'64A737',18)
        orb(x-8,y,36,13,12,10,'86BF2A',16)
        for i in range(5):
            u,v=ring(i,5)
            orb(x+u*12,y+10,34+v*9,3.3,3.4,3.4,'FF7640' if i%2 else gold,10)
    for x in [771,797]:
        y=M(257)
        box(x,y,4,24,36,6,'E99E52',1.6)
        box(x,y,7,21,32,3,'AC593D',1)
        for dx in [-5,5]:
            for k in [-10,0,10]:
                orb(x+dx,y+k,9,3.2,3.4,4,'F88F16' if x<775 else '83AF3C',10)
                tuft(x+dx,y+k,12,'83CE45',5)
    x=814;y=M(252)
    vase(x,y,1,[(8,0),(8,10),(9,11),(9,13),(6,13),(6,10)],'DF8847',16)
    disc(x,y,6,6,11,'2CA9D0',16)
    for i in range(9):
        x=746+i*9
        box(x,M(281),7,4,4,15,'E9AC59',1)
    box(782,M(280),10,77,3,3,'FFCC76',.7)
    # Mayabon, its sweeping roots and hanging vines make a distinct silhouette.
    moss(461,123,115,61,'8BBB42')
    moss(460,142,101,38,'B3D348')
    for x,v,w in [(359,96,23),(384,71,35),(405,131,21),(500,74,24),(527,98,31),(539,144,16)]:
        y=M(v)
        rod((x,y,0),(x,y,w),w*.14,'985437')
        orb(x,y,w,w,w*.87,w*.9,'61964A',18)
        orb(x-w*.35,y+w*.37,w*.84,w*.72,w*.6,w*.49,'98C132',14)
    x=446;y=M(125)
    for i in [-1,1]:
        line3([(x+40*i,y+16,3,2),(x+18*i,y+8,8,7),(x,y,18,12),
            (x-i*5,y,37,8),(x+i*25,y,61,5),(x+i*35,y,69,2)],'8D4735',12)
    for i in [-1,1]:orb(x+i*42,y-5,72,39,30,32,'5BA137',24)
    orb(x,y,79,67,38,35,'679F29',28)
    for i in range(-3,4):
        q=x+i*19
        d=37*sqrt(1-(i*.24)**2)
        for k in range(3):
            for sign in [-1,1]:
                orb(q+sign*3,y+d-2*(k-1)**2,72+k*9,1.92,1.4,5.3,'BEE36C',10,sign*41)
        rod((q,y+d,68),(q,y+d,94),.68,'AFD655')
        if i%2==0:curve([(q-5,y+8,58),(q-6,y+10,33),(q-2,y+10,29),(q+3,y+11,31),(q+5,y+8,51)],.95,'50893A',6)
    ribbon([(342,M(147)),(404,M(157)),(467,M(152)),(536,M(160)),(577,M(154))],28,'5FC6CA',2)
    for i in range(10):
        box(438+i*.96,M(138)+i*6,6,34,5.7,4.3,'F7BF59',1.1,-8)
    for i in [-1,1]:
        for j in [0,1,2]:
            u=439+i*15+j*4;v=M(138)+j*27
            rod((u,v,6),(u,v,19),1.4,'D48031')
        rod((u-8,v-54,18),(u,v,18),1.1,'FFE193')
    for x,v in [(410,152),(478,156),(189,879),(927,587),(1352,686),(941,461),(1306,236),(1305,511),(541,231)]:
        lily(x,v,1.1)
    for x,v in [(371,126),(352,130),(512,124),(491,119),(394,164),(522,170),(407,131)]:
        bushlet(x,v,13,'1D8B65' if x%2 else 'ECAC1F')
    # Fields. Leave wide, quiet patches of colour between rows.
    for x,v,n,m,c in [(1342,296,5,4,'E9A123'),(1526,289,5,4,'74B042'),(1442,411,5,4,'7BB242'),
                      (1557,493,3,4,'679940'),(1473,638,3,4,'D8A836'),(1596,669,3,4,'71A435')]:
        for j in range(m):
            for i in range(n):
                xx=x+i*24+j*6+sin(j*3+i)*2.1
                yy=M(v+j*18)
                if xx>1664 or j==3 and i==0 or x==1342 and i==4:continue
                disc(xx,yy,8,6,1,c,12)
                tuft(xx,yy,3,'FFF48E' if c[0] in 'DE' else '448947',8+(i+j)%3*1.7)
    for x,v in [(1633,353),(1523,591),(1435,568)]:
        y=M(v)
        vase(x,y,2,[(19,0),(25,6),(22,20),(13,34),(2,44),(0,45)],'FFB731')
        for k in [-1,1]:orb(x+k*10,y+19,15,3,3,14,'FFDB57',12,k*-12)
    # Frontages use the same roof colours and shapes as the walkable blocks.
    for x,v,w,c in [(905,337,54,'E07F46'),(1131,439,52,'9160A5'),(1015,504,60,'D65232'),
                    (1065,681,55,'8C6CA9'),(294,577,37,'34968C'),(354,584,54,'874E9A'),
                    (474,575,33,'DC7843'),(554,586,44,'206CA3'),(796,567,48,'2D9BA6')]:
        y=M(v)
        box(x,y,8,16,3,17,cream,1.3)
        box(x,y+2,8,12,3,16,c,1.25)
        orb(x+3,y+4,11,1,1,1,gold,8)
        if w>42:
            for s in [-1,1]:
                box(x+s*w*.33,y,11,10,3,11,cream,1)
                box(x+s*w*.33,y+2,11,7,3,8,'73CCDB',1)
        if x==1065:
            for j in range(-3,4):
                box(x+j*8,y+1,22,8,13,5,'FE7171' if j%2 else 'FFF2BC',1.5)
    for x,v in [(159,679),(319,686),(557,719),(661,676),(804,683),(1187,684),(1306,693),(1204,556),(957,510),
                (661,502),(754,487),(560,313),(327,501),(562,489),(1032,287),(1137,289),(827,250)]:
        bushlet(x,v,11)
    # The Mela stage and booths.
    for x,v in [(717,447),(785,494),(678,501),(879,470)]:
        for i in range(-2,3):
            box(x+i*7,M(v),17,7,12,7,'FB744B' if i%2 else 'FFF2C3',2)
        box(x,M(v),7,29,6,8,'D4683A',1)
    for a,b in [(651,766),(826,899)]:
        y=M(461)
        for x in (a,b):rod((x,y,2),(x,y,70),1.6,'BC6933')
        def node(t):return (a+(b-a)*t,y,69-14*sin(pi*t))
        curve([node(t/12) for t in range(13)],.75,'A26B48',6)
        for i in range(7):
            p,q,z=node((i+.5)/7)
            mesh([((p+dx,q,z+dz),(0,1,.1)) for dx,dz in [(-5,0),(5,0),(1,-12)]],
                 [0,1,2],['FF614F','FFF3CC','00B4C5','FFE322'][i%4])
    for x,v in [(91,864),(177,830),(306,873),(593,829),(647,880),(722,818),(792,899),
                (1092,917),(1234,913),(1274,819),(1367,890),(1421,866),(1521,837),(1622,897),
                (675,237),(1265,438),(1331,679),(927,630),(1352,239)]:
        mark(x,v,1.7)
    for x,v in [(288,847),(687,895),(720,882),(1156,882),(1510,829)]:
        mark(x,v+9,1.6)
        orb(x,M(v),7,10,6,6,'FFFCDF',14)
        orb(x-6,M(v),13,5.4,5.4,5.8,'FFF9DF',14)
        orb(x-11,M(v)+1,12,4,3,2,'FF8933',10)
        orb(x-7,M(v)+5,14,1,1,1,'432027',8)

street()
terrain()
offset(-1470,-1580)
mayabon()
offset(1486,1260)
yard()
offset(-1240,1480)
gate()
offset()
village()
fair()
palace()
dock()
supper()
for i,(x,y,w,d,a) in enumerate([(434,994,218,154,31),(1154,1250,201,125,31),(1966,4230,261,150,0),(1187.2,2866.5,232,167,0)]):
    sight(x,y,w+58,[418,399,326,317][i])
    interior(i,x,y,w,d,a)
handwork()
miniatures()
# Split batches by landmark so Unity frustum-culls them independently.
with open(os.path.join(out,'Mayapur.bytes'),'wb') as raw, gzip.GzipFile(filename='',mode='wb',fileobj=raw,mtime=0,compresslevel=3) as f:
    f.write(b'MW3C')
    for rows in [blocks,sights,contacts]:
        f.write(struct.pack('<i',len(rows)))
        for row in rows:f.write(struct.pack('<%df'%len(row),*row))
    f.write(struct.pack('<i',len(batches)))
    for name,(verts,idx) in batches.items():
        f.write(struct.pack('<B',len(name)));f.write(name.encode('ascii'))
        f.write(struct.pack('<ii',len(verts)//28,len(idx)))
        f.write(verts);f.write(struct.pack('<%di'%len(idx),*idx))
print('Exported',len(batches),'town meshes,',sum(len(v[1])//3 for v in batches.values()),'triangles,',len(blocks),'obstacles')
