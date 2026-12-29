using UnityEngine;

// The flowers, the jumping fish, and the garland are actual town geometry.
// They use the same light, scale and shared materials as the paper boats.
public sealed partial class RainProps
{
    public readonly LilyGame lilies=new();
    readonly Transform[] pads=new Transform[3];
    readonly Transform[] garlandFlowers=new Transform[3];
    Transform fish, fishTail, echoBoat, festoon, fishShadow;
    readonly Transform[] fry=new Transform[2];
    string displayed="";
    public static readonly string[] Petals={"FF5873","FFB71D","8D69EC"};
    static readonly string[] Lights={"FFB5C2","FFE98B","D6B5FF"};
    public static int PetalCount(int i)=>i==0?5:i==1?8:4;

    Transform Flower(Transform parent,int index)
    {
        var flower=Stage.Group("Water lily",parent);
        int count=PetalCount(index);
        for(int i=0;i<count;i++)
        {
            float turn=i*360f/count+18;
            var angle=Quaternion.Euler(0,turn,0);
            var petal=Ball(flower,Petals[index],angle*new Vector3(0,10,19),
                new Vector3(index==1?17:26,12,42));
            petal.localRotation=angle*Quaternion.Euler(-24,0,0);
            var tip=Ball(flower,Lights[index],angle*new Vector3(0,14,12),new(14,10,24));
            tip.localRotation=angle*Quaternion.Euler(-27,0,0);
        }
        Ball(flower,"FFE45E",new(0,18,0),new(23,16,23));
        return flower;
    }

    void BuildPond()
    {
        for(int i=0;i<3;i++)
        {
            var pad=pads[i]=Stage.Group("Lily pad "+i,boats);
            pad.position=Town.XYZ(LilyGame.Pad(i),4);
            Ball(pad,"18826C",new(0,0,0),new(112,7,98));
            Ball(pad,"8DD042",new(0,3,0),new(106,7,95));
            Ball(pad,"68B831",new(41,4,24),new(39,6,40));
            var flower=Flower(pad,i);
            flower.localPosition=new Vector3(-4,6,0);
        }
        fish=Stage.Group("The little river monster",boats);
        fishTail=Stage.Group("Tail",fish);
        fishTail.localPosition=new Vector3(-27,0,0);
        foreach(int sign in new[]{-1,1})
        {
            Ball(fishTail,"F85B34",new(-11,sign*8,0),new(31,17,10)).localRotation=
                Quaternion.Euler(0,0,-sign*32);
            Ball(fish,"FF7824",new(0,17*sign,0),new(32,21,12));
        }
        Ball(fish,"FF9232",new(1,0,0),new(69,48,40));
        Ball(fish,"FFE1A1",new(7,-8,-2),new(53,32,39));
        Ball(fish,"F9632D",new(-12,-5,-19),new(24,16,8)).localRotation=Quaternion.Euler(0,0,26);
        Ball(fish,"FFFBE9",new(17,7,-16),new(20,22,11));
        Ball(fish,"472533",new(20,7,-21),new(12,14,5));
        Ball(fish,"FFFFFF",new(21,11,-24),Vector3.one*4);
        Ball(fish,"F26B43",new(32,-4,-6),new(11,8,11));
        for(int i=0;i<fry.Length;i++)
        {
            fry[i]=Object.Instantiate(fish,boats);
            fry[i].name="Little fish "+(i+1);
        }
        fishShadow=Stage.Shadow(boats,shade,86,34);
        echoBoat=Object.Instantiate(fleet[1],boats);
        echoBoat.name="Sheela’s jumping boat";
        // The copied shadow would hop through the air. Use the water shadow below.
        echoBoat.GetChild(0).gameObject.SetActive(false);
        var pennant=Flower(echoBoat,0);
        pennant.localScale=Vector3.one*.39f;
        pennant.localPosition=new(0,29,-10);
        pennant.localRotation=Quaternion.Euler(-42,0,0);
        BuildGarland();
        PondFrame(0,false);
    }

    public static Vector2 Garland => Town.Table+new Vector2(0,-147);
    void BuildGarland()
    {
        festoon=Stage.Group("Kumira’s flower garland",tea.parent);
        festoon.position=Town.XYZ(Garland);
        for(int j=-1;j<=1;j+=2)
        {
            Stage.Solid(PrimitiveType.Cylinder,festoon,new(146*j,89,0),new(7,89,7),Colour("CF8942"));
            Ball(festoon,"FFBE39",new(146*j,180,0),Vector3.one*15);
        }
        for(int i=-8;i<=8;i++)
            Ball(festoon,"418552",new(17*i,124+i*i*.65f,0),new(23,7,6)).localRotation=Quaternion.Euler(0,0,i*4.3f);
        festoon.gameObject.SetActive(false);
    }
    void MatchFlowers(string path)
    {
        if(displayed==path)return;
        displayed=path;
        festoon.gameObject.SetActive(LilyGame.Valid(path));
        if(!festoon.gameObject.activeSelf)return;
        for(int i=0;i<3;i++)
        {
            if(garlandFlowers[i]!=null)Object.Destroy(garlandFlowers[i].gameObject);
            var blossom=garlandFlowers[i]=Flower(festoon,path[i]-'0');
            blossom.localPosition=new((i-1)*85,i==1?122:139,-4);
            blossom.localRotation=Quaternion.Euler(-61,0,0);
            blossom.localScale=Vector3.one*.92f;
        }
    }

    public void PondFrame(float time,bool still)
    {
        for(int i=0;i<3;i++)
        {
            var pad=pads[i];
            if(pad.gameObject.activeSelf==race.Active)pad.gameObject.SetActive(!race.Active);
            float hit=lilies.LastHit==i?lilies.Ripple:0;
            float size=1+(still?0:.28f*Mathf.Sin(6*hit));
            pad.localScale=new Vector3(size,size,size);
            pad.localRotation=Quaternion.Euler(-10+(still?0:Mathf.Sin(2*time+i)*3),0,0);
        }
        bool flying=lilies.Flying && !race.Active;
        // On a repeated triple the two little ones join the last jump.
        bool family=flying && lilies.Family && lilies.Landed==2;
        foreach(var little in fry)
            if(little.gameObject.activeSelf!=family)little.gameObject.SetActive(family);
        fish.gameObject.SetActive(flying && !lilies.Reply);
        echoBoat.gameObject.SetActive(flying && lilies.Reply);
        fishShadow.gameObject.SetActive(flying);
        if(!flying)return;
        var actor=lilies.Reply?echoBoat:fish;
        var a=lilies.From;
        var b=LilyGame.Pad(lilies.Target);
        float t=still?1:lilies.Progress;
        float rise=4*t*(1-t);
        var p=Vector2.Lerp(a,b,t);
        float dir=b.x<a.x?-1:1;
        float angle=still?0:lilies.Flip?360*t:42*(1-2*t);
        actor.position=lilies.FlightPoint(t);
        actor.localScale=Vector3.one*(lilies.Reply?1.34f:1.32f);
        actor.rotation=Quaternion.Euler(0,0,angle*dir);
        if(!lilies.Reply)
        {
            actor.localScale=new Vector3(dir,1,1)*1.32f;
            fishTail.localRotation=Quaternion.Euler(0,still?0:32*Mathf.Sin(t*14),0);
        }
        if(family)
        {
            for(int i=0;i<2;i++)
            {
                float side=i==0?-1:1;
                float spread=still?83:39+66*rise;
                fry[i].position=Town.XYZ(p+Vector2.right*side*spread,35+rise*122);
                fry[i].localScale=new Vector3(-side,1,1)*.81f;
                fry[i].rotation=Quaternion.Euler(0,0,-side*angle);
            }
        }
        fishShadow.position=Town.XYZ(p,9);
    }
}
