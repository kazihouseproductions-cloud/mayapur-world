using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;

// Positions throughout the outing are east/south on one continuous ground plane.
// The mesh pack and the footprints of static scenery come from Tools/build_town.py.
public sealed class Town
{
    public static readonly Vector2[] Pins = {new(1008,208), new(190,201), new(333,610), new(510,354)};
    public static readonly Vector2[] Starts = {new(947,1778),new(-877,1262),new(655,3355),new(-942,2550)};
    public static readonly Vector2[] Marks = {new(-606,800),new(-1115,798),new(-820,791)};
    public static readonly float[] MarkHeight = {297,43,99};
    public static readonly string[] Names = {"After the Rain","Mayabon","Baagh's yard","Kumira's garden"};
    public static readonly Vector2[] Neighbours = {new(803,1555),new(-501,856),new(516,3313),new(-696,2507)};
    public static readonly Vector2 Workshop=new(575,3310), Table=new(-805,2470);
    public static Vector2 Yard(Vector2 p) => Workshop+Vector2.Scale(p-new Vector2(862,724),new(.34f,.34f/Sin));
    public static Vector2 Tea(Vector2 p) => Table+Vector2.Scale(p-new Vector2(843,679),new(.46f,.46f/Sin));
    public const float Sin=.4539905f;
    public static Vector3 XYZ(Vector2 p,float z=0) => new(p.x,z,-p.y);
    public static Vector3 Ground(Vector2 p) => XYZ(p,Height(p));
    public static Place NearPlace(Vector2 p)
    {
        if(p.y<1850) return p.x<0?Place.Forest:Place.Lane;
        if(p.x<0) return Place.Garden;
        return p.y<2530?Place.Lane:Place.Yard;
    }
    // Three rooms share the footprint of the exterior. The missing near walls
    // keep the player visible from the fixed three-quarter camera.
    public sealed class House
    {
        public readonly Vector2 center,right,front;
        readonly float w,d;
        public readonly Vector2 door;
        public House(float x,float y,float width,float depth,float angle)
        {
            center=new(x,y);w=width;d=depth;
            right=new(Mathf.Cos(angle*Mathf.Deg2Rad),Mathf.Sin(angle*Mathf.Deg2Rad));
            front=new(-right.y,right.x);
            door=center+front*d;
        }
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
    public static readonly House[] Homes={new(434,994,218,154,31),new(1154,1250,201,125,31),new(480,2970,261,150,0)};
    public static int Inside(Vector2 p)
    {
        for(int n=0;n<Homes.Length;n++) if(Homes[n].Inside(p)) return n;
        return -1;
    }
    public static float Bridge(float south) => -850-(south-1180)*.26f;
    public static bool OnBridge(Vector2 p) => p.y>=900 && p.y<=1460 && Mathf.Abs(p.x-Bridge(p.y))<=75;
    public static float Height(Vector2 p)
    {
        if(OnBridge(p)) return 5+19*Mathf.Sin(Mathf.PI*(p.y-900)/560);
        if(Inside(p)>=0) return 6;
        return p.y>=3595 ? 3 : 1.65f;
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
        public bool Contains(Vector2 p)
        {
            p-=center;
            if(depth==0) return p.sqrMagnitude<width*width;
            return Mathf.Abs(Vector2.Dot(axis,p))<width && Mathf.Abs(axis.x*p.y-axis.y*p.x)<depth;
        }
    }
    readonly List<Mesh> meshes=new();
    readonly GameObject[] shells=new GameObject[3], rooms=new GameObject[3];
    readonly Obstacle[] solids;
    readonly Material surface;
    public readonly WalkingGrid paths;
    public int MeshCount => meshes.Count;
    public Town(Transform parent,TextAsset data,Material material,Material shade)
    {
        surface=new Material(material);
        surface.SetFloat("_Kind",2);
        var root=Stage.Group("Mayapur • streets and homes",parent);
        using var stream=new GZipStream(new MemoryStream(data.bytes),CompressionMode.Decompress);
        using var reader=new BinaryReader(stream);
        if(new string(reader.ReadChars(4))!="MW3D") throw new InvalidDataException(data.name);
        solids=new Obstacle[reader.ReadInt32()];
        for(int i=0;i<solids.Length;i++) solids[i]=new Obstacle(reader);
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
            if(name.StartsWith("Shell "))shells[name[6]-'0']=go;
            if(name.StartsWith("Room "))rooms[name[5]-'0']=go;
            int nv=reader.ReadInt32(),nt=reader.ReadInt32();
            var mesh=Stage.ReadMesh(reader,name,nv,nt);
            meshes.Add(mesh);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            // Never dissolve the raised deck under the visitor or its side rails.
            bool crossing=name=="Mayabon / bamboo crossing";
            go.AddComponent<MeshRenderer>().sharedMaterial=crossing?material:surface;
        }
        paths=new WalkingGrid(CanStand);
    }
    public void Reveal(Vector2 p)
    {
        int room=Inside(p);
        for(int i=0;i<Homes.Length;i++)
        {
            if(rooms[i].activeSelf!=(i==room)) rooms[i].SetActive(i==room);
            if(shells[i].activeSelf!=(i!=room)) shells[i].SetActive(i!=room);
        }
        surface.SetVector("_Visitor",Ground(p)+Vector3.up*38);
    }
    public bool Cutaway(int n)=>rooms[n].activeSelf && !shells[n].activeSelf;
    public bool CanStand(Vector2 p)
    {
        if(p.x < -1534 || p.x>1805 || p.y<185 || p.y>3606 &&
           (p.y>3835 || Mathf.Min(Mathf.Abs(p.x+425),Mathf.Abs(p.x-1063))>56)) return false;
        if(p.y>896 && p.y<1462)
        {
            float u=(p.x+842)/895,v=(p.y-1180)/244;
            float side=Mathf.Abs(p.x-Bridge(p.y));
            if(u*u+v*v<1 && side>60 || side>60 && side<98) return false;
        }
        foreach(var home in Homes) if(home.Closed(p)) return false;
        foreach(var item in solids) if(item.Contains(p)) return false;
        return true;
    }
    public void Dispose()
    {
        foreach(var m in meshes) Object.Destroy(m);
        Object.Destroy(surface);
    }
}
