// Offline ambient light for vertex-colour art. No runtime dependencies.
// dotnet run --project Tools/SoftLight -c Release -- <raw pack directory> Assets/Game
using System.Numerics;
using System.IO.Compression;
using System.Runtime.InteropServices;

if(args.Length!=2 || Path.GetFullPath(args[0])==Path.GetFullPath(args[1]))
    throw new ArgumentException("Supply distinct raw and output roots. Each has Actors/ and World/.");
foreach(var file in Directory.GetFiles(Path.Combine(args[0],"Actors"),"*.bytes"))
    Paint(file,Path.Combine(args[1],"Actors",Path.GetFileName(file)),false);
Paint(Path.Combine(args[0],"World","Mayapur.bytes"),Path.Combine(args[1],"World","Mayapur.bytes"),true);

static void Paint(string file,string dest,bool world)
{
    Console.WriteLine(Path.GetFileName(file));
    using var buffer=new MemoryStream();
    using(var raw=File.OpenRead(file))
    {
        using var stream=world?(Stream)new GZipStream(raw,CompressionMode.Decompress):raw;
        stream.CopyTo(buffer);
    }
    buffer.Position=0;
    using var reader=new BinaryReader(buffer);
    if(new string(reader.ReadChars(4))!=(world?"MW3C":"MW01"))throw new InvalidDataException();
    if(world)foreach(int stride in new[]{20,20,16}) { int n=reader.ReadInt32();buffer.Position+=(long)n*stride; }
    var groups=new Dictionary<string,List<Batch>>();
    int count=reader.ReadInt32();
    for(int i=0;i<count;i++)
    {
        string key=world?reader.ReadString():reader.ReadInt32().ToString();
        int vertices=reader.ReadInt32(),indices=reader.ReadInt32(),start=(int)buffer.Position;
        buffer.Position+=28L*vertices;
        int[] index=new int[indices];
        buffer.ReadExactly(MemoryMarshal.AsBytes(index.AsSpan()));
        // Keep the mobile lighting independent for rooms and miniature props.
        string set=!world?"Actor":key.StartsWith("Room ") || key=="Upstairs" || key.StartsWith("Supper/") ||
            key=="Town miniatures" ? key:"Outside";
        if(!groups.TryGetValue(set,out var list))groups[set]=list=new List<Batch>();
        list.Add(new Batch(start,vertices,index,key));
    }
    if(buffer.Position!=buffer.Length)throw new InvalidDataException("Start from the unlit meshes.");
    if(world)buffer.Capacity=checked((int)buffer.Length+Exposure.Size*Exposure.Size+4);
    foreach(var item in groups)
    {
        bool exterior=item.Key=="Outside",mini=item.Key=="Town miniatures";
        if(item.Key.StartsWith("Supper/") && item.Value.Sum(b=>b.Count)<500)continue;
        var light=new Exposure(buffer.GetBuffer(),item.Value,!world,exterior?2304:mini?1408:512);
        light.Sky(exterior?14:24,exterior?.25f:mini?.2f:.235f);
        if(exterior)
        {
            var contact=light.Ground();
            using var writer=new BinaryWriter(buffer,System.Text.Encoding.UTF8,true);
            writer.Write(Exposure.Size);
            writer.Write(contact);
        }
    }
    using var output=File.Create(dest);
    if(world)
    {
        using var zip=new GZipStream(output,CompressionLevel.Fastest);
        buffer.WriteTo(zip);
    }
    else buffer.WriteTo(output);
}

record Batch(int Start,int Count,int[] Indices,string Key);

sealed class Exposure
{
    public const int Size=2048;
    readonly int resolution;
    readonly Vector3[] points,normals,screen;
    readonly int[] indices,offset;
    readonly float[] depth;
    readonly byte[] data;
    readonly bool actor;

    public Exposure(byte[] bytes,List<Batch> batches,bool actor,int size)
    {
        this.actor=actor;
        resolution=size; data=bytes;
        int n=batches.Sum(b=>b.Count);
        points=new Vector3[n];normals=new Vector3[n];screen=new Vector3[n];
        offset=new int[n];depth=new float[size*size];
        var triangles=new List<int>();
        int k=0;
        foreach(var b in batches)
        {
            if(!actor || b.Key!="7")foreach(int j in b.Indices)triangles.Add(k+j);
            for(int j=0;j<b.Count;j++,k++)
            {
                int o=b.Start+28*j;
                points[k]=MemoryMarshal.Read<Vector3>(bytes.AsSpan(o));
                normals[k]=MemoryMarshal.Read<Vector3>(bytes.AsSpan(o+12));
                offset[k]=(actor && b.Key=="7")?-1:o+24;
            }
        }
        indices=triangles.ToArray();
    }

    // Orthographic depth in whichever direction we are sampling. Vertex order
    // is irrelevant here since the two-sided modelling surfaces are very thin.
    void Rasterize()
    {
        Array.Fill(depth,float.NegativeInfinity);
        for(int j=0;j<indices.Length;j+=3)
        {
            var p=screen[indices[j]];var q=screen[indices[j+1]];var r=screen[indices[j+2]];
            int x0=Math.Max(0,(int)MathF.Ceiling(MathF.Min(p.X,MathF.Min(q.X,r.X))));
            int x1=Math.Min(resolution-1,(int)MathF.Max(p.X,MathF.Max(q.X,r.X)));
            if(x0>x1)continue;
            int y0=Math.Max(0,(int)MathF.Ceiling(MathF.Min(p.Y,MathF.Min(q.Y,r.Y))));
            int y1=Math.Min(resolution-1,(int)MathF.Max(p.Y,MathF.Max(q.Y,r.Y)));
            if(y0>y1)continue;
            var u=q-p;var v=r-p;
            float a=u.X*v.Y-v.X*u.Y;
            if(MathF.Abs(a)<.0001f)continue;
            float dx=v.Y/a,dy=-v.X/a,ex=-u.Y/a,ey=u.X/a;
            for(int y=y0;y<=y1;y++)
            {
                float b=(x0-p.X)*dx+(y-p.Y)*dy,c=(x0-p.X)*ex+(y-p.Y)*ey;
                int idx=resolution*y+x0;
                for(int x=x0;x<=x1;x++,idx++,b+=dx,c+=ex)
                {
                    if(b<0||c<0||b+c>1)continue;
                    depth[idx]=MathF.Max(depth[idx],p.Z+b*u.Z+c*v.Z);
                }
            }
        }
    }

    public void Sky(int samples,float amount)
    {
        var covered=new float[points.Length];
        var total=new float[points.Length];
        for(int j=0;j<samples;j++)
        {
            float y=(j+.5f)/samples;
            float a=j*2.39996323f,r=MathF.Sqrt(1-y*y);
            Vector3 light=new(r*MathF.Cos(a),y,r*MathF.Sin(a));
            Vector3 right=Vector3.Normalize(Vector3.Cross(Vector3.UnitY,light));
            Vector3 up=Vector3.Cross(light,right);
            Vector3 lo=new(float.PositiveInfinity),hi=new(float.NegativeInfinity);
            for(int k=0;k<points.Length;k++)
            {
                var p=points[k];
                screen[k]=new(Vector3.Dot(p,right),Vector3.Dot(p,up),Vector3.Dot(p,light));
                if(p.Y< -12)continue;
                lo=Vector3.Min(lo,screen[k]);hi=Vector3.Max(hi,screen[k]);
            }
            float scale=(resolution-6)/MathF.Max(hi.X-lo.X,hi.Y-lo.Y);
            for(int k=0;k<points.Length;k++)screen[k]=(screen[k]-lo)*scale+new Vector3(3);
            Rasterize();
            for(int k=0;k<points.Length;k++)
            {
                if(offset[k]<0)continue;
                var n=normals[k];
                float f=Vector3.Dot(n,light);
                if(f<.065f)continue;
                var p=screen[k];
                int x=(int)(p.X+.5f+.75f*Vector3.Dot(n,right));
                int v=(int)(p.Y+.5f+.75f*Vector3.Dot(n,up));
                if((uint)x>=resolution || (uint)v>=resolution)continue;
                float d=depth[v*resolution+x]-p.Z;
                if(d>1.3f)covered[k]+=f*Math.Clamp(d*.22f,0,1);
                total[k]+=f;
            }
        }
        for(int k=0;k<points.Length;k++)
        {
            if(offset[k]<0)continue;
            float ao=covered[k]/Math.Max(total[k],samples*.067f);
            if(actor && points[k].Y>.44f)ao*=.58f;
            for(int b=0;b<3;b++)
            {
                int i=offset[k]+b;
                data[i]=(byte)Math.Round(data[i]*(1-amount*ao*(b==2?.88f:1)));
            }
        }
    }

    // Project the actual geometry onto the floor under a broad afternoon sun.
    // Stored once as R8. Shader and baker share a 10,000-unit square domain.
    public byte[] Ground()
    {
        const int samples=11;
        var layer=new float[Size*Size];
        float scale=resolution/10000f;
        for(int j=0;j<samples;j++)
        {
            float spread=.33f*MathF.Sqrt((j+.5f)/samples);
            float a=j*2.39996323f;
            float dx=.44f+MathF.Sin(a)*spread,dz=.31f+MathF.Cos(a)*spread;
            if(j<3){dx*=.14f;dz*=.14f;}
            for(int k=0;k<points.Length;k++)
            {
                var p=points[k];
                screen[k]=new Vector3((p.X+5000+p.Y*dx)*scale,(1800-p.Z-p.Y*dz)*scale,p.Y);
            }
            Rasterize();
            for(int y=0;y<Size;y++)
            for(int x=0;x<Size;x++)
            {
                float h=depth[(int)((y+.5f)*resolution/Size)*resolution+(int)((x+.5f)*resolution/Size)];
                if(h>5)layer[y*Size+x]+=Math.Clamp((h-5)/12,.15f,1);
            }
        }
        var temp=new float[layer.Length];
        for(int pass=0;pass<4;pass++)
        {
            int d=(pass%2==0)?1:Size;
            for(int i=Size*2;i<layer.Length-2*Size;i++)
                temp[i]=(layer[i-d]+layer[i]*2+layer[i+d])*.25f;
            (temp,layer)=(layer,temp);
        }
        return Array.ConvertAll(layer,f=>(byte)Math.Clamp(MathF.Round(f*255/samples),0,255));
    }
}
