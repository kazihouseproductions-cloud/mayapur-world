using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;

// Positions throughout the outing are east/south on one continuous ground plane.
// The mesh pack and the footprints of static scenery come from Tools/build_town.py.
public sealed class Town
{
    // Inverse of at() in build_town.py. The visitor's map dot always follows real coordinates.
    public static Vector2 Plan(float x,float y)=>new((x-839)*5.6f,(y-135)*10.5f);
    public static Vector2 Map(Vector2 p)=>new(p.x/5.6f+839,p.y/10.5f+135);
    public static readonly Vector2 Woods=new(-1470,-1580), Art=new(1486,1260), Court=new(-1240,1480);
    public static readonly Vector2[] Starts = {new(947,1778),Woods+new Vector2(-877,1262),Art+new Vector2(655,3355),Court+new Vector2(-942,2550)};
    public static readonly Vector2[] Marks = {Woods+new Vector2(-606,800), Woods+new Vector2(-1115,798), Woods+new Vector2(-820,791)};
    public static readonly float[] MarkHeight = {288,43,99};
    public static readonly string[] Names = {"After the Rain","Mayabon","Baagh's Art House","Kumira's garden"};
    public static readonly Vector2[] Neighbours = {new(803,1462),Woods+new Vector2(-501,856),Art+new Vector2(516,3313),Court+new Vector2(-696,2507)};
    public static readonly Vector2[] Pins = {new(851,107),new(574,108),new(1210,526),new(262,414)};
    public static readonly Vector2 Workshop=Art+new Vector2(575,3310), Table=Court+new Vector2(-805,2470);
    public static readonly Vector2[] Crossings={Plan(699,334),Plan(1238,334),Plan(938,537),Plan(1164,719)};
    public static readonly Vector2 Wheel=Plan(798,441), School=Plan(469,782), StageDoor=Plan(775,679);
    public static Vector2 Yard(Vector2 p) => Workshop+Vector2.Scale(p-new Vector2(862,724),new(.34f,.34f/Sin));
    public static Vector2 Tea(Vector2 p) => Table+Vector2.Scale(p-new Vector2(843,679),new(.46f,.46f/Sin));
    public const float Sin=.4539905f;
    public static Vector3 XYZ(Vector2 p,float z=0) => new(p.x,z,-p.y);
    public static Vector3 Ground(Vector2 p) => XYZ(p,Height(p));
    public static Place NearPlace(Vector2 p)
    {
        int closest=0;
        for(int i=1;i<4;i++) if((p-Starts[i]).sqrMagnitude<(p-Starts[closest]).sqrMagnitude) closest=i;
        if(Inside(p)==2)return Place.Yard;
        return (Place)closest;
    }
    // Rooms share the footprint of the exterior. The missing near walls
    // keep the player visible from the fixed three-quarter camera.
    public sealed class House
    {
        public readonly Vector2 center,right,front;
        readonly float w,d;
        public readonly Vector2 door;
        public float Depth=>d;
        public House(float x,float y,float width,float depth,float angle)
        {
            center=new(x,y);w=width;d=depth;
            right=new(Mathf.Cos(angle*Mathf.Deg2Rad),Mathf.Sin(angle*Mathf.Deg2Rad));
            front=new(-right.y,right.x);
            door=center+front*d;
        }
        public Vector2 At(float u,float v)=>center+right*u+front*v;
        public Vector2 Local(Vector2 p)=>new(Vector2.Dot(right,p-center),Vector2.Dot(front,p-center));
        public bool Inside(Vector2 p)
        {
            p-=center;
            return Mathf.Abs(Vector2.Dot(right,p))<w && Mathf.Abs(Vector2.Dot(front,p))<d+7;
        }
        public bool Closed(Vector2 point)
        {
            var p=point-center;
            float u=Mathf.Abs(Vector2.Dot(right,p)),v=Vector2.Dot(front,p);
            if(u>w+18 || Mathf.Abs(v)>d+18) return false;
            return u>w-18 || v<18-d || v>d-18 && u>34;
        }
    }
    public static readonly House[] Homes={new(434,994,218,154,31),new(1154,1250,201,125,31),new(1966,4230,261,150,0),new(1187.2f,2866.5f,232,167,0)};
    public static int Inside(Vector2 p)
    {
        for(int n=0;n<Homes.Length;n++) if(Homes[n].Inside(p)) return n;
        return -1;
    }
    public static bool OnBridge(Vector2 point)
    {
        Vector2 p=point-Woods;
        return p.y>=900 && p.y<=1460 && Mathf.Abs(p.x+850+(p.y-1180)*.26f)<=75;
    }
    static float StairRise(Vector2 local)=>126*Mathf.Clamp01((72-local.y)/140);
    public static float Height(Vector2 p)
    {
        if(OnBridge(p)) return 5+19*Mathf.Sin(Mathf.PI*(p.y-Woods.y-900)/560);
        for(int i=0;i<Crossings.Length;i++)
        {
            var d=p-Crossings[i];
            float run=i==3 ? Mathf.Abs(d.y):Mathf.Abs(d.x);
            float side=i==3 ? Mathf.Abs(d.x):Mathf.Abs(d.y);
            if(side<100 && run<=255) return 4+(i==3 ? 6:53)*Mathf.Cos(Mathf.PI*.5f*run/255);
        }
        int room=Inside(p);
        var q=Homes[1].Local(p);
        if(room==1 && q.x < -96) return 6+StairRise(q);
        var veranda=Homes[0].Local(p);
        if(room==0)return 6+43*Mathf.InverseLerp(92,154,veranda.y);
        if(room==1)return 6+15*Mathf.InverseLerp(70,125,q.y);
        if(room>=0)return 6;
        if(Mathf.Abs(q.x)<92 && q.y>=125 && q.y<292)
            return 2+19*Mathf.InverseLerp(288,214,q.y);
        if(Mathf.Abs(veranda.x)<275 && veranda.y>=154 && veranda.y<242)return 49;
        if(Mathf.Abs(veranda.x-201)<58 && veranda.y>=242 && veranda.y<311)
            return 2+47*Mathf.InverseLerp(311,242,veranda.y);
        return Map(p).y>=754 ? 5:1.65f;
    }

    // A single flight links two overlapping walk surfaces. Commit the new
    // floor only on a landing so turning around halfway is always safe.
    public bool Upper {get;set;}
    public static Vector2 Stair(bool top)=>Homes[1].At(-141,top?-89:94);
    public static bool OnStair(Vector2 p)
    {
        var q=Homes[1].Local(p);
        return Inside(p)==1 && q.x < -96 && q.y<72 && q.y> -68;
    }
    public float FloorHeight(Vector2 p)=>Upper && !OnStair(p) ? 132:Height(p);
    public void UpdateFloor(Vector2 p)
    {
        if(Inside(p)!=1) { Upper=false; return; }
        var q=Homes[1].Local(p);
        if(q.x>=-96)return;
        if(q.y<=-68)Upper=true;
        if(q.y>=72)Upper=false;
    }
    static bool StairWall(Vector2 q,bool high)
    {
        // The low room opens at the foot, the upper room at the far end.
        if(high) return q.y> -68 && q.x< -93 && (q.x> -110 || q.y>=101);
        return q.y<72 && q.x> -110 && q.x< -93;
    }
    bool Upstairs(Vector2 p)
    {
        var q=Homes[1].Local(p);
        return Mathf.Abs(q.x)<182 && Mathf.Abs(q.y)<106 && !StairWall(q,true)
            && !(q.x>68 && q.y< -29) && !(q.x>93 && q.y>49);
    }
    struct Obstacle
    {
        readonly Vector2 center,axis;
        readonly float width,depth;
        public Obstacle(BinaryReader r)
        {
            center=new(r.ReadSingle(),r.ReadSingle());
            width=r.ReadSingle();depth=r.ReadSingle();
            float a=r.ReadSingle()*Mathf.Deg2Rad;
            axis=new(Mathf.Cos(a),Mathf.Sin(a));
        }
        public void Register(Dictionary<int,List<Obstacle>> cells)
        {
            float r=width+depth;
            for(int x=Cell(center.x-r);x<=Cell(center.x+r);x++)
                for(int y=Cell(center.y-r);y<=Cell(center.y+r);y++)
                {
                    int key=x+y*1024;
                    if(!cells.TryGetValue(key,out var list)) cells.Add(key,list=new());
                    list.Add(this);
                }
        }
        public bool Contains(Vector2 p,float padding)
        {
            p-=center;
            if(depth==0) return p.sqrMagnitude<(width+padding)*(width+padding);
            return Mathf.Abs(Vector2.Dot(axis,p))<width+padding && Mathf.Abs(axis.x*p.y-axis.y*p.x)<depth+padding;
        }
    }
    readonly List<Mesh> meshes=new();
    readonly GameObject[] shells=new GameObject[Homes.Length], rooms=new GameObject[Homes.Length];
    static int Cell(float f)=>Mathf.FloorToInt(f/180);
    readonly Dictionary<int,List<Obstacle>> cells=new();
    readonly Material surface;
    readonly Texture2D groundLight;
    readonly WalkingGrid ground, upstairs;
    readonly GameObject upper;
    Transform wheel;
    readonly List<Transform> cars=new();
    public WalkingGrid paths=>Upper ? upstairs:ground;
    // A few authored camera volumes, separate from foot collisions. A tree
    // canopy overhangs its trunk and a two-storey roof extends past the door.
    struct Sight
    {
        public Vector2 center;
        public float radius,height;
        public bool foliage;
    }
    readonly Sight[] sights;
    public float LookAround(Vector2 feet,out float side,out bool tree)
    {
        float amount=0;
        side=0;tree=false;
        foreach(var obj in sights)
        {
            Vector2 d=feet-obj.center;
            float reach=obj.height*1.78f;
            if(d.y>=0 || d.y< -reach || Mathf.Abs(d.x)>obj.radius+54) continue;
            float a=Mathf.SmoothStep(0,1,Mathf.InverseLerp(obj.radius+54,obj.radius*.4f,Mathf.Abs(d.x)))
                * Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,-70,d.y))
                * Mathf.SmoothStep(0,1,Mathf.InverseLerp(-reach,-.54f*reach,d.y));
            if(a<=amount)continue;
            amount=a;
            tree=obj.foliage;
            // Near a spreading tree, frame the trunk rather than the whole canopy.
            float halfWidth=obj.foliage?Mathf.Min(84,.49f*obj.radius):.66f*obj.radius;
            side=Mathf.Clamp(-d.x/halfWidth,-1,1);
        }
        return amount;
    }
    readonly Dictionary<string,GameObject> props=new();
    public Transform Prop(string name,Transform parent,Vector2 p,float height,float yaw=0)
    {
        var copy=Object.Instantiate(props[name],parent);
        copy.name=name;
        copy.transform.SetPositionAndRotation(XYZ(p,height),Quaternion.Euler(0,yaw,0));
        copy.SetActive(true);
        return copy.transform;
    }
    public int MeshCount => meshes.Count;
    public GameObject Miniatures { get; private set; }
    public Town(Transform parent,TextAsset data,Material material,Material shade,Texture2D reference)
    {
        surface=new Material(material);
        surface.SetFloat("_Kind",2);
        surface.SetTexture("_Woodland",reference);
        var root=Stage.Group("Mayapur • streets and homes",parent);
        using var stream=new GZipStream(new MemoryStream(data.bytes),CompressionMode.Decompress);
        using var reader=new BinaryReader(stream);
        if(new string(reader.ReadChars(4))!="MW3C") throw new InvalidDataException(data.name);
        for(int i=reader.ReadInt32();i>0;i--) new Obstacle(reader).Register(cells);
        sights=new Sight[reader.ReadInt32()];
        for(int i=0;i<sights.Length;i++)
            sights[i]=new Sight{center=new(reader.ReadSingle(),reader.ReadSingle()),radius=reader.ReadSingle(),height=reader.ReadSingle(),foliage=reader.ReadSingle()>0};
        var shadows=Stage.Group("Soft contact",root);
        for(int i=reader.ReadInt32();i>0;i--)
        {
            float x=reader.ReadSingle(), y=reader.ReadSingle();
            var s=Stage.Shadow(shadows,shade,reader.ReadSingle(),reader.ReadSingle());
            s.position=new Vector3(x,1.52f,-y);
        }
        for(int i=reader.ReadInt32();i>0;i--)
        {
            string name=reader.ReadString();
            var go=Stage.Group(name,root).gameObject;
            if(name.StartsWith("Supper/")) {props.Add(name.Substring(7),go);go.SetActive(false);}
            if(name.StartsWith("Shell "))shells[name[6]-'0']=go;
            if(name.StartsWith("Room "))rooms[name[5]-'0']=go;
            if(name=="Upstairs") upper=go;
            if(name=="Wheel") wheel=go.transform;
            if(name.StartsWith("Gondola")) cars.Add(go.transform);
            int nv=reader.ReadInt32(),nt=reader.ReadInt32();
            var mesh=Stage.ReadMesh(reader,name,nv,nt);
            meshes.Add(mesh);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();
            if(name=="Town miniatures")
            {
                Miniatures=go;
                go.layer=31;
                go.SetActive(false);
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.sharedMaterial=material;
            }
            else renderer.sharedMaterial=surface;
        }
        // SoftLight appends an optional single channel shadow map. Unbaked
        // Blender exports remain playable for fast modelling iterations.
        int first=stream.ReadByte();
        if(first>=0)
        {
            int size=first | (reader.ReadByte()<<8) | (reader.ReadByte()<<16) | (reader.ReadByte()<<24);
            if(size!=2048)throw new InvalidDataException("Ground light size");
            groundLight=new Texture2D(size,size,TextureFormat.R8,true,true);
            groundLight.wrapMode=TextureWrapMode.Clamp;
            groundLight.SetPixelData(reader.ReadBytes(size*size),0);
            groundLight.Apply(true,true);
            surface.SetTexture("_GroundLight",groundLight);
        }
        ground=new WalkingGrid(p=>Outside(p),new(-4700,-1550),532,521,18,p=>Outside(p,2.5f));
        upstairs=new WalkingGrid(Upstairs,Homes[1].center-new Vector2(280,280),58,58,10);
    }
    public void TurnWheel(float a)
    {
        var hub=XYZ(Wheel,244);
        wheel.SetPositionAndRotation(hub-Quaternion.AngleAxis(a,Vector3.forward)*hub,Quaternion.AngleAxis(a,Vector3.forward));
        for(int i=0;i<cars.Count;i++)
        {
            float phase=i*45*Mathf.Deg2Rad;
            Vector3 arm=new(200*Mathf.Cos(phase),200*Mathf.Sin(phase),0);
            cars[i].position=wheel.rotation*arm-arm;
        }
    }
    public void Reveal(Vector2 p)
    {
        int room=Inside(p);
        for(int i=0;i<Homes.Length;i++)
        {
            if(rooms[i].activeSelf!=(i==room)) rooms[i].SetActive(i==room);
            if(shells[i].activeSelf!=(i!=room)) shells[i].SetActive(i!=room);
        }
        bool top=room==1 && FloorHeight(p)>103;
        if(upper.activeSelf!=top)upper.SetActive(top);
    }
    public bool Cutaway(int n)=>rooms[n].activeSelf && !shells[n].activeSelf;
    public bool UpperVisible=>upper.activeSelf;
    public bool CanStand(Vector2 p)=>Upper ? Upstairs(p):Outside(p);
    bool Outside(Vector2 p,float padding=0)
    {
        Vector2 m=Map(p);
        if(m.x<9 || m.x>1661 || m.y<9 || m.y>783 &&
            (m.x<779 || m.x>1110 || m.y>840))return false;
        var f=p-Woods;
        if(f.y>896 && f.y<1462)
        {
            float u=(f.x+842)/895,across=(f.y-1180)/244;
            float side=Mathf.Abs(f.x+850+(f.y-1180)*.26f);
            if(u*u+across*across<1 && side>60 || side>60 && side<98) return false;
        }
        foreach(var home in Homes) if(home.Closed(p)) return false;
        // The round cottage has a side stair and a rail across its veranda.
        var v=Homes[0].Local(p);
        if(v.y>148 && v.y<247 && Mathf.Abs(v.x)>257 && Mathf.Abs(v.x)<289)return false;
        if(v.y>218 && v.y<248 && v.x> -288 && v.x<161)return false;
        if(Homes[1].Inside(p) && StairWall(Homes[1].Local(p),false))return false;
        if(cells.TryGetValue(Cell(p.x)+Cell(p.y)*1024,out var local))
            foreach(var item in local) if(item.Contains(p,padding)) return false;
        return true;
    }
    public void Dispose()
    {
        foreach(var m in meshes) Object.Destroy(m);
        if(groundLight)Object.Destroy(groundLight);
        Object.Destroy(surface);
    }
}
