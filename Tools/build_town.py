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
group='Village'
def section(name):
    global group
    group=name
def block(x,y,w,d=0,a=0):
    # half dimensions, d==0 means circle. a in degrees clockwise.
    blocks.append((x,y,w,d,a))
def contact(x,y,w,d=0):
    contacts.append((x,y,w,d or w))
@lru_cache(None)
def paint(s):
    return bytes.fromhex(s[:6]+'ff')
def point(buffer,p,n,c):
    buffer.extend(struct.pack('<6f',p[0],p[2],-p[1],n[0],n[2],-n[1])+c)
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
            if key=='03' and name=='Tree trunk':
                block(x,y,37);contact(x,y,250)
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
    ribbon(pts,103,'F8D2A0',.7)
    ribbon(pts,91,'8CD3CF',1.1)
    for i in range(23):
        x=rng.uniform(365,1341);y=1476+(x-316)*.25+rng.uniform(-24,24)
        disc(x,y,rng.uniform(4,22),rng.uniform(1,4),1.4,'C3F1DF',12)
    for x in (314,1390):disc(x,1511 if x<500 else 1741,39,45,1.15,'8CD3CF')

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
    block(x,y,.078*h+14);contact(x,y,h*.84,h*.70)
    rod((x,y,-4),(x,y,h*.72),h*.080,'A95A43',h*.047,10)
    for s in (-1,1):
        rod((x,y,.38*h),(x+s*.22*h,y+4,.68*h),.047*h,'A85A43',.027*h)
    orb(x,y,h*.8,h*.53,h*.44,h*.33,col,22)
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
def mayabon():
    section('Mayabon / glade')
    disc(-779,627,938,639,.15,'8AC768',64,.039)
    ribbon([(-965,908),(-1203,725),(-936,392),(-448,388),(-254,666),(-547,915)],110,'FFDBA7',.47,True)
    ribbon([(-958,1543),(-844,1181),(-783,889)],142,'FAD59D',.55)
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
    x,y=-647,603
    contact(x,y,506,371)
    block(x,y,95)
    vase(x,y,0,[(110,0),(82,17),(51,52),(41,91),(53,148),(56,196)],'92504B')
    for i,(a,b) in enumerate(rings(9)):
        r=112+i*8
        rod((x+a*15,y+b*15,62),(x+a*r,y+b*r,0),38,'965043',6,10)
        rod((x,y,104),(x+142*a,y+118*b,210),34,'924941',17,10)
        rod((x+142*a,y+118*b,210),(x+170*a,y+148*b,282),18,'934C42',10)
    for i in [-1,1]:
        orb(x+i*151,y+14,317,168,167,134,'5DA538',20)
    orb(x,y,347,252,199,167,'57983B',24)
    for i in range(-5,6):
        dx=50*i
        yy=y+max(199*sqrt(max(0,1-(dx/252)**2)),14+167*sqrt(max(0,1-((abs(dx)-151)/168)**2)))
        sprig(x+dx,yy,266,1.86,'A0CB5A')
    for j in [-1,1]:
        curve([(x+j*(154+9*i),y+72,235-95*sin(i*pi/12)) for i in range(13)],2,'467740')
        for i in range(10):orb(x+j*(154+9*i),y+74,231-95*sin(i*pi/12),6,3,12,'74AF3B',8,t=30 if i%2 else -40)
    for i in range(7):
        orb(-820+48*sin(2*i),780+i*4,80+44*cos(i),5,5,5,'FFF288',8)
    for j in range(23):
        a,b=ring(j,23);plant(x+174*a,y+136*b,.8+.6*(j%3),'257F51',gold if j%3==0 else None)
    bush(-1115,755,56,'368F53');flower(-1115,798,44,1.5,'FFF3D5')
    plant(-1144,812,1.14,'288354','FF8863')
    for i,(X,Y) in enumerate([(-1280,421),(-1398,834),(-1547,656),(-1174,263),(-865,196),(-494,175),(-189,284),(-106,504),(-138,869),(-1450,1786),(-233,1592)]):
        section('Mayabon / grove '+str(i//3));tree(X,Y,295+41*(i%3),['589739','358850','84BA42','E9AE36'][i%4],i%3)
        bush(X-93,Y+76,63,['438852','73AA46','8070A9'][i%3])
        plant(X+81,Y+74,1.9,'1C7850',cream)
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
    for x,y in [(173,2927),(826,2888),(1087,3133),(245,3216),(905,3452),(709,3570),(180,3467)]:
        bush(x,y,52,'7ABE4B');plant(x+66,y+19,1.4,'6AAD36','FF6B50')
    for j in range(3):
        x=861+j*61
        for i in range(7):
            a,b=ring(i,7)
            rod((x,2952,1),(x+19*a,2952+19*b,103),6,'82B72D')
            orb(x+47*a,2952+47*b,128+12*sin(i*1.6),21,8,66,'9ECB27' if i%2 else '7EB523',10,axis=(a,b,.8))
    for j in range(16):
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
    col=['F89D75','B795E0','81BD73'][i]
    accent=['4AAB92','5879BE','EE8868'][i]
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
    b(-w+60,-d+45,19,92,53,33,accent,5)
    b(-w+60,-d+29,40,94,16,48,accent,6)
    for s in (-1,1):b(-w+60+20*s,-d+48,42,36,31,13,cream,6)
    b(w-61,-d+41,24,87,50,43,'CC7753',6)
    b(w-61,-d+40,46,94,57,7,cream)
    if i==2:
        for k in range(3):pot(*P(w-87+k*26,-d+40),50/5,[gold,mint,'ED746D'][k],k==1,50)
    elif i==1:
        for k in range(5):b(w-89+k*11,-d+38,70,9,21,37+k%2*9,[gold,mint,'FA9C85'][k%3])
        orb(*P(w-30,-d+43),62,13,13,13,'FF6557')
    else:
        for k in range(3):
            X,Y=P(w-90+k*30,-d+36)
            rod((X,Y,48),(X,Y,62+k*9),8,accent)
            orb(X,Y,65+k*9,10,10,10,[gold,'FF9272','77EBCA'][k])
    block(*P(-w+60,-d+45),55,42,a)
    block(*P(w-61,-d+41),51,36,a)
def terrain():
    section('River and banks')
    box(0,1800,-46,13000,13000,51,'50BBD3')
    box(141,1890,-40,3478,3560,79,'C4DC73',36)
    for k in range(156):
        x=rng.uniform(-2845,2769);y=rng.uniform(3682,4650)
        disc(x,y,rng.uniform(7,37),rng.uniform(1,5),-19,'89DDE2',8)
    for i in range(42):
        x=-1581+82*i
        orb(x,3641,0,rng.randint(30,54),40,rng.randint(12,27),'E4BF88' if i%3 else 'F9CF8A',10)
    section('Neighbourhood / footpaths')
    disc(955,1445,1020,855,.03,'F7DA9F',80,.039)
    disc(-315,1770,536,345,.09,'D2E579',64)
    ribbon([(-920,1481),(-324,1445),(224,1467),(980,1684),(1629,1839),(1783,1981)],231,'FFE5B4',.31)
    ribbon([(-1307,648),(-1040,545),(-411,487),(314,501),(1098,550),(1564,749),(1700,1342),(1639,1880)],134,'FCE1AF',.34)
    ribbon([(-837,1437),(-909,1600),(-749,1918),(-578,2140)],165,'FFE1AE',.37)
    ribbon([(-805,2462),(-469,2694),(12,2999),(586,3337),(1225,2788),(1674,2606),(1645,1731)],190,'FFDEB0',.4)
    ribbon([(1099,1732),(985,2086),(1057,2547),(1106,2945),(965,3374),(1063,3657)],142,'FFDFAB',.45)
    ribbon([(82,1434),(-18,1733),(27,2144),(-18,2777),(-206,3186),(-423,3631)],132,'FFE3AC',.42)
    for k,(x,y) in enumerate([(173,620),(689,526),(1314,478),(1708,420),(1785,1036),(-1514,1892),(-1198,1883),(-307,1763),(342,2157),(1464,2208),(-1403,3293),(-1310,2995),(56,3404),(24,3245),(1297,3186),(1639,3115),(1550,2878)]):
        section('Orchard '+str(k//3))
        disc(x,y,200,155,.49,'93CC5F',36,.11)
        tree(x,y,252+27*(k%4),['8BC234','A3C83F','F4B636','59B255'][k%4],(k+1)%4)
        bush(x+99,y+94,59,'79B845');plant(x-98,y+41,1.5,'4FA452',cream)
    for i in range(15):
        section('Far shore / hills '+str(i//4))
        x=-2500+i*331
        orb(x,-329,-84,451,353,rng.randint(346,669),['5FB36E','69BB63','98C954'][i%3],16)
        tree(x+79,114,285+28*(i%3),'73AF3F',2 if i%3 else 1)
    for i in range(56):
        section('Wayside '+str(i//8))
        x=rng.uniform(-1466,1702);y=rng.choice([rng.uniform(3490,3580),rng.uniform(1859,2077),rng.uniform(231,418)])
        plant(x,y,rng.uniform(.7,1.2),'63AF53',cream if i%2 else gold)
    # Short piers with accessible decks.
    section('Riverfront / boat landing')
    for x in (-425,1063):
        for k in range(14):
            box(x,3595+20*k,-3,166,19,11,'D98A5A' if k%2 else 'E2905D',2)
        for s in (-1,1):
            for k in range(4):
                rod((x+s*77,3600+82*k,-28),(x+s*77,3600+82*k,24),10,'995338')
                disc(x+s*77,3600+82*k,10,10,25,'FFCB80',12)
        for a,b in [(132,164),(-138,36)]:
            orb(x+a,3624+b,-20,35,79,22,'974E33',16)
            orb(x+a,3624+b,-16,30,69,20,'EB9956',16)
            box(x+a,3624+b,5,53,14,5,'FFCE7C',2)
street()
terrain()
mayabon()
yard()
gate()
interior(0,434,994,218,154,31)
interior(1,1154,1250,201,125,31)
interior(2,480,2970,261,150,0)
# Split batches by landmark so Unity frustum-culls them independently.
with open(os.path.join(out,'Mayapur.bytes'),'wb') as raw, gzip.GzipFile(filename='',mode='wb',fileobj=raw,mtime=0,compresslevel=3) as f:
    f.write(b'MW3D')
    for rows in [blocks,contacts]:
        f.write(struct.pack('<i',len(rows)))
        for row in rows:f.write(struct.pack('<%df'%len(row),*row))
    f.write(struct.pack('<i',len(batches)))
    for name,(verts,idx) in batches.items():
        f.write(struct.pack('<B',len(name)));f.write(name.encode('ascii'))
        f.write(struct.pack('<ii',len(verts)//28,len(idx)))
        f.write(verts);f.write(struct.pack('<%di'%len(idx),*idx))
print('Exported',len(batches),'town meshes,',sum(len(v[1])//3 for v in batches.values()),'triangles,',len(blocks),'obstacles')
