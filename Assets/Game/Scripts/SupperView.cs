using UnityEngine;

// World positions use the same east/south plane as Town. Every prop uses
// the coordinates its touch target, keyboard interaction and tests use.
public sealed class SupperView
{
    public const int Kitchen=3;
    public static readonly Vector2 Farm=new(-302,1170), Gate=new(-302,1396), Host=new(-302,1083);
    public static readonly Vector2[] Sources={new(-606,1240),new(2,1240),new(-490,1045),new(-114,1045)};
    public static readonly Vector2[] Residents={
        Town.Homes[0].At(-117,11),Town.Homes[1].At(-31,28),Town.Homes[Kitchen].At(135,16)
    };
    public static readonly Vector2 Dinner=Town.Homes[Kitchen].At(5,4);
    public static readonly Vector2 Doorstep=Town.Homes[Kitchen].At(0,302);
    public static Vector2 Seat(int i)=>Dinner+(i<2?new Vector2(i==0?-52:52,-72):new Vector2(i==2?-89:89,40));
    public static Vector2 Plot(int i)=>new((i<6?-437:-167)+(i%3-1)*69,1215+(i%6/3)*78);
    public static Vector2 Stove(int room)=>Town.Homes[room].At(room==Kitchen?-150:0,46-Town.Homes[room].Depth);
    static readonly string[] States={"Soil","Sown","Growing","Ripe"};
    readonly Transform[,] patches=new Transform[12,4], supplies=new Transform[4,6];
    readonly Transform[] rooms=new Transform[4], lid=new Transform[4], steam=new Transform[4], soup=new Transform[4];
    readonly Transform[] locals=new Transform[3], diners=new Transform[4], meals=new Transform[4];
    readonly Transform water;
    readonly FriendModel chiku;
    readonly Town town;
    int visibleRoom=-2;
    bool visibleTop;
    public Transform Portrait(int resident)=>locals[resident];
    public bool AtFarm => chiku.Feet==Host;
    public bool Sitting => chiku.Feet==Seat(0);

    public SupperView(Transform parent,Town town,FriendModel chiku)
    {
        this.town=town;
        this.chiku=chiku;
        var garden=Stage.Group("Supper • kitchen garden",parent);
        for(int i=0;i<12;i++)
            for(int j=0;j<4;j++)
                patches[i,j]=town.Prop(States[j],garden,Plot(i),18);
        for(int i=0;i<6;i++)
            supplies[0,i]=town.Prop("Bean",garden,Sources[0]+new Vector2((i%3-1)*23,(i/3)*22-11),54);
        water=town.Prop("Water",garden,Sources[1],49);
        for(int i=2;i<4;i++)
            for(int j=0;j<3;j++)
            {
                var pos=Sources[i]+new Vector2((j-1)*66,j==1?65:57);
                supplies[i,j]=town.Prop("Apple",garden,pos,j==1?190:143);
            }
        for(int i=0;i<rooms.Length;i++)
        {
            rooms[i]=Stage.Group("Kitchen "+i,parent);
            Vector2 p=Stove(i);
            town.Prop("Stove",rooms[i],p,6,i<2?31:0);
            lid[i]=town.Prop("Cooking",rooms[i],p,6,i<2?31:0);
            soup[i]=town.Prop("Soup",rooms[i],p,6);
            steam[i]=town.Prop("Steam",rooms[i],p,111);
        }
        var kitchen=rooms[Kitchen];
        town.Prop("Table",kitchen,Dinner,6);
        locals[0]=town.Prop("Friend1",rooms[0],Residents[0],6);
        locals[1]=town.Prop("Friend2",parent,Residents[1],132);
        locals[2]=town.Prop("Nani",kitchen,Residents[2],6);
        for(int i=0;i<4;i++)
        {
            float yaw=i<2?(i==0?-20:20):(i==2?-68:68);
            town.Prop("Seat",kitchen,Seat(i),6,yaw);
            meals[i]=town.Prop("Meal",kitchen,Dinner+new Vector2(i%2==0?-37:37,i<2?-24:24),45);
            if(i>0)
            {
                string name=i==1?"Nani":i==2?"Friend1":"Friend2";
                diners[i]=town.Prop(name+"Sitting",kitchen,Seat(i),22,yaw);
            }
        }
    }

    static void Show(Transform t,bool show)
    {
        if(t.gameObject.activeSelf!=show) t.gameObject.SetActive(show);
    }

    public void Sync(SupperState s,Vector2 feet)
    {
        for(int i=0;i<12;i++)
            for(int j=0;j<4;j++)Show(patches[i,j],j==(int)s.beds[i]);
        for(int i=0;i<4;i++)
        {
            for(int j=0;j<6;j++)if(supplies[i,j])Show(supplies[i,j],s.stock[i]>j);
            Show(lid[i],s.pans[i]==SupperState.Heat.Cooking);
            Show(steam[i],s.pans[i]==SupperState.Heat.Cooking);
            Show(soup[i],s.pans[i]==SupperState.Heat.Ready);
            Show(meals[i],s.served>i);
            if(i>0)Show(diners[i],s.Together);
        }
        Show(water,s.stock[1]>0);
        water.position=Town.XYZ(Sources[1],36+s.stock[1]*2);
        Show(locals[0],!s.Together);
        Show(locals[2],!s.Together);
        visibleRoom=-2;
        Reveal(s,feet);
    }

    // Chiku meets the visitor at the farm and joins the family for supper.
    // His Mayabon encounter still works on subsequent trips to the forest.
    public void Reveal(SupperState s,Vector2 feet)
    {
        int room=Town.Inside(feet);
        bool top=room==1 && town.UpperVisible;
        if(room!=visibleRoom || top!=visibleTop)
        {
            visibleRoom=room;
            visibleTop=top;
            for(int i=0;i<4;i++)Show(rooms[i],room==i && !top);
            Show(locals[1],top && !s.Together);
        }
        bool seated=room==Kitchen && s.Together;
        Vector2 target=seated?Seat(0):!s.Together && (feet-Farm).sqrMagnitude<1450*1450?Host:Town.Neighbours[1];
        if(chiku.Feet!=target)
        {
            chiku.Place(target,78);
            if(seated)chiku.root.position+=Vector3.up*19;
        }
    }

    float arrivalTime,thankTime;
    int recipient;
    public void Arrive()=>arrivalTime=1.25f;
    public void Thank(int seat)
    {
        if(seat==0)chiku.Greet();
        recipient=seat;
        thankTime=.55f;
    }

    public void Animate(SupperState s,float t,float dt,bool still)
    {
        if(visibleRoom>=0 && s.pans[visibleRoom]==SupperState.Heat.Cooking)
        {
            steam[visibleRoom].position=Town.XYZ(Stove(visibleRoom),112+Mathf.Sin(t*5)*6);
            lid[visibleRoom].position=Town.XYZ(Stove(visibleRoom),6+Mathf.Abs(Mathf.Sin(t*11))*3);
        }
        if(!Sitting)arrivalTime=thankTime=0;
        if(!Sitting)return;
        arrivalTime=still?0:Mathf.Max(0,arrivalTime-dt);
        thankTime=still?0:Mathf.Max(0,thankTime-dt);
        // The group settles at the table in a short ripple, with a small
        // acknowledgement from the friend who gets a second helping.
        for(int i=0;i<4;i++)
        {
            float f=Mathf.Clamp01((1.25f-arrivalTime-i*.19f)/.54f);
            float bounce=Mathf.Sin(f*Mathf.PI)*14;
            if(i==recipient && i!=0)bounce+=Mathf.Sin(thankTime/.55f*Mathf.PI)*12;
            var body=i==0?chiku.root:diners[i];
            Vector2 p=Seat(i);
            Vector2 from=p+(p-Dinner).normalized*45;
            body.position=Town.XYZ(Vector2.Lerp(from,p,Mathf.SmoothStep(0,1,f)),(i==0?25:22)+bounce);
            if(i!=0)body.localScale=Vector3.one*Mathf.Lerp(.12f,1,Mathf.SmoothStep(0,1,f));
        }
    }
}
