using System.Collections.Generic;
using UnityEngine;

// The art studies used separate scales. Each prop set has a single transform
// that places its authored local coordinates in our continuous town.
public sealed partial class RainProps
{
    public static readonly string[] Colours = { "F6AB36","299EAB","EB6356" };
    public static readonly Vector2[] Bowls = {new(715,785),new(820,796),new(925,790)};
    readonly Material shade;
    readonly Shader shader;
    readonly Dictionary<string,Material> paints = new Dictionary<string,Material>();
    readonly List<Mesh> meshes = new List<Mesh>();
    public readonly Transform boats, yard, tea, pot, cushion;
    readonly Transform[] fleet = new Transform[3], marks = new Transform[3];
    readonly Renderer body;
    readonly Transform gift;
    public readonly PaperRace race=new();
    readonly Transform flags;
    readonly float[] start = new float[3];
    readonly Transform lip, brush;
    readonly Renderer bristles;
    public RainProps(Transform parent,Shader surface,Material shade)
    {
        this.shade = shade;
        shader = surface;
        boats = Stage.Group("Paper boats",parent);
        yard = Stage.Group("Baagh's paints",parent);
        tea = Stage.Group("One more place",parent);
        flags=FinishFlags();
        for(int i=0;i<3;i++)
        {
            MakeBoat(i);
            var bowl = Stage.Group("Paint",yard);
            bowl.position = Stage.Ground(Bowls[i]);
            Stage.Shadow(bowl,shade,125,76);
            Spin(bowl,"FFF5D9",new(27,0),new(39,7),new(43,23),new(38,25),new(35,22),new(31,9));
            Ball(bowl,Colours[i],new(0,19,0),new(73,6,73));
        }
        var bench=Stage.Group("Pottery bench",yard);
        bench.position=Stage.Ground(new(862,724));
        Stage.Shadow(bench,shade,290,170);
        for(int j=-1;j<=1;j+=2) Ball(bench,"995636",new(62*j,21,-20),new(23,58,23));
        Spin(bench,"D88B4C",new(0,28),new(88,28),new(93,33),new(93,45),new(87,49),new(0,49));
        pot=Stage.Group("Our clay pot",yard);
        Stage.Shadow(pot,shade,.97f,.77f);
        body = Spin(pot,"BC6241",new(.27f,0),new(.40f,.055f),new(.5f,.24f),
            new(.52f,.48f),new(.47f,.65f),new(.35f,.78f),new(.32f,.87f),
            new(.345f,.94f),new(.27f,.94f),new(.28f,.82f),new(.30f,.7f),new(0,.66f));
        lip=Spin(pot,"EE9568",new(.32f,.885f),new(.387f,.90f),new(.39f,.96f),new(.36f,.99f),new(.30f,.99f),new(.28f,.935f)).transform;
        Ball(pot,"713120",new(0,.82f,0),new(.575f,.02f,.575f));
        // A brush from Baagh's right paw to the near edge of the pot.
        brush=Stage.Group("Baagh's brush",yard);
        brush.position=Stage.Ground(new(751,776),121);
        Ball(brush,"AF6028",new(18,0,0),new(65,11,11));
        Ball(brush,"81CCD1",new(51,0,0),new(21,15,14));
        bristles=Ball(brush,"FFF1CB",new(68,0,0),new(27,18,16)).GetComponent<Renderer>();
        MakeMarks();
        gift=Object.Instantiate(pot,tea);
        gift.name="Gift remembered at tea";
        gift.localPosition=Stage.Ground(new(1039,800));
        gift.localScale=Vector3.one*78;
        cushion=Stage.Group("Flower cushion",tea);
        Stage.Shadow(cushion,shade,155,119);
        for(int i=0;i<8;i++)
        {
            float a=i*Mathf.PI/4;
            Ball(cushion,"FA8167",new(26*Mathf.Cos(a),16,26*Mathf.Sin(a)),new(51,31,51));
        }
        Ball(cushion,"FFD985",new(0,29,0),new(38,14,38));
        yard.localScale=Vector3.one*.34f;
        yard.position=Town.XYZ(Town.Workshop,1.7f)-Stage.Ground(new(862,724))*.34f;
        tea.localScale=Vector3.one*.46f;
        tea.position=Town.XYZ(Town.Table,1.7f)-Stage.Ground(new(843,679))*.46f;
        BuildPond();
        Float(0,0);
    }

    Material Colour(string hex)
    {
        if(!paints.TryGetValue(hex, out var m))
        {
            m = new Material(shader);
            m.SetFloat("_Kind",1);
            m.SetColor("_Tint",Stage.Colour(hex));
            paints.Add(hex,m);
        }
        return m;
    }

    Transform Ball(Transform root,string colour,Vector3 p,Vector3 scale) =>
        Stage.Solid(PrimitiveType.Sphere,root,p,scale,Colour(colour));

    Renderer Shape(Transform root,string color,List<Vector3> vertices,List<int> triangles)
    {
        Mesh m = new Mesh {name = "Handmade "+root.name};
        m.SetVertices(vertices);
        m.SetTriangles(triangles,0);
        m.RecalculateNormals();
        meshes.Add(m);
        var obj = Stage.Group("Surface",root).gameObject;
        obj.AddComponent<MeshFilter>().sharedMesh = m;
        var renderer=obj.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=Colour(color);
        return renderer;
    }

    Renderer Spin(Transform root, string color, params Vector2[] profile)
    {
        const int steps=48;
        var vs=new List<Vector3>();
        var idx=new List<int>();
        for(int row=0;row<profile.Length;row++)
        for(int i=0;i<steps;i++)
        {
            float a=2*Mathf.PI*i/steps;
            var p=profile[row];
            vs.Add(new Vector3(Mathf.Cos(a)*p.x,p.y,Mathf.Sin(a)*p.x));
            if(row==0) continue;
            int v=row*steps+i, u=row*steps+(i+1)%steps;
            idx.AddRange(new[]{v-steps,v,u,v-steps,u,u-steps});
        }
        return Shape(root,color,vs,idx);
    }

    void MakeMarks()
    {
        for(int i=0;i<3;i++) marks[i]=Stage.Group("Motif "+i,pot);
        const string cream="FFF4CC";
        for(int i=-1;i<=1;i++)
        {
            var panel=Stage.Group("Sprig",marks[0]);
            panel.localRotation=Quaternion.Euler(0,i*67,0);
            Ball(panel,cream,new(0,.425f,-.518f),new(.027f,.51f,.032f));
            for(int j=0;j<2;j++)
            foreach(int sign in new[]{-1,1})
                Ball(panel,cream,new(.09f*sign,.34f+j*.17f,-.50f),new(.083f,.215f,.041f)).localRotation=Quaternion.Euler(0,0,-sign*46);
            Ball(panel,cream,new(0,.634f,-.465f),new(.095f,.163f,.059f)).localRotation=Quaternion.Euler(20,0,0);
            var flower=Stage.Group("Flower",marks[1]);
            flower.localRotation=panel.localRotation;
            for(int k=0;k<6;k++)
            {
                float a=k*Mathf.PI/3;
                Ball(flower,cream,new(.134f*Mathf.Cos(a),.44f+.134f*Mathf.Sin(a),-.493f),new(.15f,.15f,.074f));
            }
            Ball(flower,"FFC54B",new(0,.44f,-.529f),new(.13f,.13f,.059f));
            var stars=Stage.Group("Fireflies",marks[2]);
            stars.localRotation=panel.localRotation;
            Ball(stars,cream,new(0,.45f,-.52f),new(.29f,.065f,.05f));
            Ball(stars,cream,new(0,.45f,-.52f),new(.063f,.42f,.05f));
            Ball(stars,cream,new(.19f,.58f,-.46f),Vector3.one*.089f);
        }
    }

    public void Show(Outing state)
    {
        MatchFlowers(state.lilies);
        gift.gameObject.SetActive(state.brought);
        if(state.brought)
        {
            gift.GetChild(body.transform.GetSiblingIndex()).GetComponent<Renderer>().sharedMaterial=Colour(Colours[state.servedPaint]);
            gift.GetChild(lip.GetSiblingIndex()).GetComponent<Renderer>().sharedMaterial=Colour("FFF1CB");
            for(int i=0;i<marks.Length;i++)gift.GetChild(marks[i].GetSiblingIndex()).gameObject.SetActive(i==state.servedPattern);
        }
        pot.localScale=Vector3.one*133;
        pot.localPosition=Stage.Ground(new(862,724),50);
        int paint=state.paint;
        bristles.sharedMaterial=Colour(paint<0 ? "FFF1CB" : Colours[paint]);
        body.sharedMaterial=Colour(paint<0 ? "C36140" : Colours[paint]);
        lip.GetComponent<Renderer>().sharedMaterial=Colour(paint<0 ? "E98B5D" : "FFF1CB");
        for(int i=0;i<marks.Length;i++)
            marks[i].gameObject.SetActive(state.printed && state.pattern==i);
        Seat(state.seated?1:0);
    }

    public void Brush(float time,float stroke, FriendModel baagh)
    {
        brush.position=baagh.BrushGrip;
        var surface=Town.XYZ(Town.Workshop+new Vector2(-17,9),32+Mathf.Sin(time*1.7f)*2+stroke*13);
        var delta=surface-brush.position;
        brush.rotation=Quaternion.FromToRotation(Vector3.right,delta);
        brush.localScale=new Vector3(Mathf.Clamp(delta.magnitude/(.34f*72),.72f,1.34f),1.16f,1.16f);
    }

    public void Seat(float t)
    {
        cushion.localPosition=Stage.Ground(Vector2.Lerp(new(482,794),new(636,706),t),Mathf.Sin(Mathf.PI*t)*70);
    }

    public static float WaterY(float x) => 1476+(x-316)*.25f+6*Mathf.Sin((x-316)*.006f);
    public Vector2 BoatPoint(int i)=>race.Point(i);

    Transform FinishFlags()
    {
        var group=Stage.Group("Race • bamboo finish posts",boats);
        group.position=Town.XYZ(new(PaperRace.Finish,WaterY(PaperRace.Finish)),2);
        for(int sign=-1;sign<=1;sign+=2)
        {
            var t=Stage.Group("Pennant",group);
            t.localPosition=new Vector3(55,0,103*sign-13);
            Stage.Solid(PrimitiveType.Cylinder,t,new(0,39,0),new(6,39,6),Colour("C88244"));
            Ball(t,"FFBD39",new(0,79,0),Vector3.one*14);
            Shape(t,"F75A48",new List<Vector3>{new(0,44,0),new(0,72,0),new(43,60,0)},
                new List<int>{0,1,2});
            Stage.Shadow(t,shade,34,19);
        }
        for(int i=-4;i<=4;i++)
            Stage.Solid(PrimitiveType.Cube,group,new(0,1,16*i),new(13,1,14),Colour(i%2==0?"FFF5CF":"349B99"));
        return group;
    }

    void MakeBoat(int i)
    {
        var t = fleet[i]=Stage.Group("Folded boat",boats);
        t.localScale=Vector3.one*.82f;
        Stage.Shadow(t,shade,95,45);
        string colour = new[]{"FFF4CE","F34D3C","FFB610"}[i];
        foreach(int sign in new[]{-1,1})
        {
            float z=sign*17;
            var vs=new List<Vector3>{ new(-20,0,z*.6f),new(20,0,z*.6f),new(42,23,0),new(0,16,z),new(-42,23,0) };
            Shape(t,colour,vs,new List<int>{0,3,1,1,3,2,0,4,3});
            Shape(t,"FFF0CE",new List<Vector3>{new(-20,10,0),new(18,12,0),new(0,45,0),new(0,10,z*.67f)},new List<int>{0,2,3,3,2,1});
        }
    }


    public void Float(float time,float dt)
    {
        if(flags.gameObject.activeSelf!=race.Active)flags.gameObject.SetActive(race.Active);
        for(int i=0;i<3;i++)
        {
            var t=fleet[i];
            t.position=Town.XYZ(BoatPoint(i),3.1f+Mathf.Sin(time*3+i)*1.65f);
            t.rotation=Quaternion.Euler(0,19,4*Mathf.Sin(time*2.55f+i));
        }
    }

    public void Dispose()
    {
        foreach(var m in paints.Values) Object.Destroy(m);
        foreach(var m in meshes) Object.Destroy(m);
    }
}
