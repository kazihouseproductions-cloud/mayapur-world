using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

// Stage uses the same camera basis as the models exported from Blender.
public static class Stage
{
    public const float W = 1672, H = 941, Tilt = 27;
    public static readonly Quaternion Angle = Quaternion.Euler(Tilt, 0, 0);
    public static Vector3 Ground(Vector2 feet, float up = 0)
        => new Vector3(feet.x-W/2, up, (H/2-feet.y)/Mathf.Sin(Tilt*Mathf.Deg2Rad));

    public static Mesh ReadMesh(BinaryReader reader,string label,int n,int indices)
    {
        var mesh = new Mesh { name = label, indexFormat = IndexFormat.UInt32 };
        mesh.SetVertexBufferParams(n,
            new VertexAttributeDescriptor(VertexAttribute.Position),
            new VertexAttributeDescriptor(VertexAttribute.Normal),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8,4));
        var bytes = reader.ReadBytes(n*28);
        mesh.SetVertexBufferData(bytes,0,0,bytes.Length);
        var triangles = new int[indices];
        System.Buffer.BlockCopy(reader.ReadBytes(indices*4),0,triangles,0,indices*4);
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        mesh.UploadMeshData(true);
        return mesh;
    }

    public static Transform Group(string name, Transform parent)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    public static Transform Solid(PrimitiveType type, Transform parent, Vector3 pos, Vector3 size, Material mat)
    {
        var o = GameObject.CreatePrimitive(type);
        Object.Destroy(o.GetComponent<Collider>());
        var t = o.transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        t.localScale = size;
        var r = o.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return t;
    }

    public static Transform Shadow(Transform parent, Material material, float width, float depth)
    {
        var t = Solid(PrimitiveType.Quad,parent,new Vector3(width*.075f,.003f,0),new Vector3(width,depth,1),material);
        t.localRotation = Quaternion.Euler(90,0,0);
        t.name = "Contact shadow";
        return t;
    }

    public static Color Colour(string hex) => ColorUtility.TryParseHtmlString("#"+hex, out Color c) ? c : Color.white;
}

// Original models keep their designed head angles. Only the visitor has two poses.
// A tiny binary mesh stream avoids a dependency on Blender in the Unity project.
public sealed class FriendModel
{
    public readonly Transform root;
    public readonly Transform body;
    public readonly List<Mesh> meshes = new List<Mesh>();
    readonly Transform[] rig = new Transform[8];
    readonly Transform[] forward = new Transform[8];
    readonly Transform rearPose, frontPose;
    readonly float offset;
    readonly int actor;
    static readonly float[] Neck = {.63f,.54f,.65f,.64f,.65f};
    static readonly float[] EyeLine = {.72f,.565f,.731f,.732f,.706f};
    static readonly string[] Joints = {"Outfit","Foot L","Foot R","Paw L","Paw R","Tail","Neck","Eyes"};
    float gait, moving, facing = 1, greeting;
    bool front;
    public Vector2 Feet { get; private set; }
    public float Height { get; private set; }
    public bool Visible => root.gameObject.activeSelf;

    public FriendModel(Transform parent, TextAsset source, Material paint, Material shade, int index, TextAsset other = null)
    {
        actor = index;
        offset = index*1.38f;
        root = Stage.Group(source.name,parent);
        var contact=Stage.Shadow(root,shade,.91f,.51f);
        contact.localPosition=new Vector3(.043f,.014f,.018f);
        var soft=Stage.Shadow(root,shade,1.13f,.77f);
        soft.localPosition=new Vector3(.185f,.013f,.089f);
        body = Stage.Group("Pose",root);
        rearPose = Load(source,rig,paint);
        if(other)
        {
            frontPose = Load(other,forward,paint);
            frontPose.gameObject.SetActive(false);
        }
    }

    // The tip of Baagh's mitten in joint-local space, from model_cast.py.
    public Vector3 BrushGrip => rig[4].TransformPoint(new Vector3(.15f,-.126f,-.17f));
    public Transform PortraitPose => frontPose != null ? frontPose : rearPose;
    public void Hide() => root.gameObject.SetActive(false);

    Transform Load(TextAsset asset, Transform[] parts, Material mat)
    {
        var parent = Stage.Group(asset.name,body);
        using var reader = new BinaryReader(new MemoryStream(asset.bytes));
        if(new string(reader.ReadChars(4)) != "MW01") throw new InvalidDataException(asset.name);
        int count = reader.ReadInt32();
        for(int i=0;i<count;i++)
        {
            int id = reader.ReadInt32(), n = reader.ReadInt32(), indices = reader.ReadInt32();
            var mesh=Stage.ReadMesh(reader,asset.name+" part "+id,n,indices);
            meshes.Add(mesh);
            var pivot = parts[id] = Stage.Group(Joints[id],parent);
            float side=(id%2==0 ? 1 : -1);
            pivot.localPosition = id switch
            {
                1 or 2 => new Vector3(.074f*side,.192f,0),
                3 or 4 => new Vector3(.11f*side,actor==1?.295f:.386f,0),
                5 => new Vector3(0,.165f,0),
                6 => Vector3.up*Neck[actor],
                7 => Vector3.up*EyeLine[actor],
                _ => Vector3.zero
            };
            var piece = Stage.Group(mesh.name,pivot);
            piece.localPosition = -pivot.localPosition;
            piece.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = piece.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
        }
        if(parts[7] && parts[6])
        {
            parts[7].SetParent(parts[6],false);
            parts[7].localPosition-=parts[6].localPosition;
        }
        return parent;
    }

    public void Place(Vector2 feet, float scale)
    {
        Feet = feet;
        Height = scale * 1.16f;
        root.gameObject.SetActive(true);
        root.position = Town.Ground(feet);
        root.localScale = Vector3.one * Height;
    }

    public void Greet() => greeting = .54f;

    public void LookAt(Vector2 point)
    {
        if(!frontPose) return;
        Vector2 d = point - Feet;
        if(Mathf.Abs(d.x) > .08f) facing = d.x > 0 ? -1 : 1;
        if(Mathf.Abs(d.y) > Mathf.Max(.08f,.2f*Mathf.Abs(d.x))) front = d.y > 0;
        frontPose.gameObject.SetActive(front);
        rearPose.gameObject.SetActive(!front);
    }

    public void Animate(float time,float dt,Vector2 walk)
    {
        if(!Visible) return;
        greeting = Mathf.Max(0,greeting-dt);
        float jump = Mathf.Sin(greeting/.54f*Mathf.PI);
        float breathe = Mathf.Sin(time*2.25f+offset);
        moving = Mathf.MoveTowards(moving,walk.sqrMagnitude>.01f ? 1f : 0f,dt*10);
        gait += dt * 13 * moving;
        if(walk.sqrMagnitude>.01f) LookAt(Feet+walk);
        var parts = front ? forward : rig;
        float swing = Mathf.Sin(gait)*moving;
        float step = Mathf.Abs(Mathf.Cos(gait))*moving;
        for(int i=1;i<5;i++)
        {
            if(!parts[i]) continue;
            float side=i%2==1 ? 1 : -1;
            float salute=i==4 ? jump*(actor==0 ? 18 : 32) : 0;
            parts[i].localRotation=Quaternion.Euler(side*(i<3?29:-24)*swing,0,
                i<3?0:salute-side*(1.4f*breathe+jump*6));
        }
        if(parts[5]) parts[5].localRotation=Quaternion.Euler(0,Mathf.Sin(time*2.4f)*3+swing*7,3*breathe+step*6);
        if(parts[6]) parts[6].localRotation=Quaternion.Euler(.9f*breathe+2.2f*step,0,-1.7f*breathe-2.3f*swing-4*jump);
        if(parts[7])
        {
            float beat=Mathf.Repeat(time+offset,4.1f);
            float blink=time<=0?0:Mathf.Clamp01(1-Mathf.Abs(beat-2.18f)*12);
            parts[7].localScale=new Vector3(1,1-.91f*blink,1);
        }
        body.localPosition = Vector3.up*(.029f*step+.104f*jump);
        body.localScale = new Vector3(facing,1+.005f*breathe,1);
        body.localRotation = Quaternion.Euler(0,0,.87f*breathe+3.2f*swing+jump*5);
    }
}
