using UnityEngine;
using static SupperView;
using Item = SupperState.Item;

public partial class AfterTheRain
{
    bool bagOpen;
    readonly Rect bagButton=new(1288,31,244,88);
    static readonly string[] Items={"Seeds","Water","Veg","Fruit","Meals"};
    static readonly string[] ItemColours={"F0AE3D","54BCDE","F67922","E5493D","008575"};
    GUIStyle bagType,bagSmall;
    bool ShowBag => bagOpen || InGarden || Town.Inside(state.feet)>=0;
    Rect Shortcut(int n)=>new(1242+n*195,141,185,72);
    Vector2 Destination(int n)
    {
        Vector2 origin=Town.Map(n==0?Farm:Town.Homes[Kitchen].center);
        for(int k=0;k<9;k++)
        {
            Vector2 p=origin;
            if(k>0)p+=new Vector2(Mathf.Sin(k* Mathf.PI/4),Mathf.Cos(k* Mathf.PI/4))*115;
            if(Near(p,MapPosition,102))continue;
            bool taken=false;
            for(int i=0;i<4;i++) if(Near(p,PinAt(i),111))taken=true;
            if(!taken)return p;
        }
        return origin;
    }
    void GoForSupper(int n)
    {
        bagOpen=false;
        var stop=n==0?Gate:Doorstep;
        Enter(Town.NearPlace(stop),false,stop);
        ChangeMode(ViewMode.Play);
        Visitor.LookAt(n==0?Host:Town.Homes[Kitchen].door);
    }
    bool SupperButton(Vector2 p)
    {
        if(mode==ViewMode.Map)
        {
            for(int i=0;i<2;i++)
                if(Near(p,Destination(i),56)){GoForSupper(i);return true;}
            return false;
        }
        if(bagButton.Contains(p))
        {
            bagOpen=!bagOpen;
            if(bagOpen) {highlight=clock+5;hintUntil=clock+6;messageTime=0;}
            Sound(drop);
            return true;
        }
        if(bagOpen)
        {
            for(int i=0;i<2;i++)
                if(Shortcut(i).Contains(p)){GoForSupper(i);return true;}
            bagOpen=false;
        }
        return false;
    }

    void SupperHud()
    {
        bagType??=Style(25,TextAnchor.MiddleCenter,FontStyle.Bold);
        bagSmall??=Style(21,TextAnchor.MiddleCenter,FontStyle.Bold);
        if(mode==ViewMode.Map)
        {
            for(int i=0;i<2;i++)
            {
                var pos=Destination(i);
                Dot(pos+new Vector2(0,4),103,new Color(.2f,.12f,.04f,.22f));
                Dot(pos,103,Cream);
                Dot(pos,92,i==0?Forest:Stage.Colour("A94730"));
                Text(Around(pos,95),i==0?"Farm":"Nani’s",bagType,Color.white);
            }
            return;
        }
        Panel(bagButton,bagOpen?Gold:Cream);
        Vector2 c=bagButton.position+new Vector2(48,44);
        Ring(c+new Vector2(0,-18),23,Ink,5);
        Fill(new Rect(c.x-25,c.y-20,50,46),Stage.Colour("CA702E"),13);
        Fill(new Rect(c.x-23,c.y-20,46,37),Gold,12);
        Fill(new Rect(c.x-16,c.y+1,32,16),Stage.Colour("E98728"),6);
        Fill(new Rect(c.x-4,c.y-2,8,8),Cream,3);
        Text(new Rect(bagButton.x+77,44,149,32),Food.Together?"Together!":"Supper",bagType,Ink);
        for(int i=0;i<4;i++)
        {
            var p=c+new Vector2(58+30*i,15);
            Dot(p,22,Food.served>i?Forest:Stage.Colour("D5C99E"));
            Dot(p,15,Food.served>i?Gold:Cream);
        }
        if(bagOpen)
            for(int i=0;i<2;i++)
            {
                var rect=Shortcut(i);
                Panel(rect,Forest);
                Text(rect,i==0?"Farm":"Nani’s",bagType,Cream);
            }
        if(ShowBag)
        {
            Panel(new Rect(443,838,786,78),Cream);
            for(int i=0;i<5;i++)
            {
                float x=459+i*151;
                int count=Food.bag[i];
                Vector2 q=new(x+32,877);
                Color item=Stage.Colour(ItemColours[i]);
                Dot(q,51,Stage.Colour("F4EAD0"));
                if(i==0)
                {
                    Dot(q+new Vector2(-6,6),18,item);
                    Dot(q+new Vector2(6,-6),18,item);
                }
                if(i==1) {Dot(q+new Vector2(0,4),27,item);Line(q-Vector2.up*14,q,10,item);}
                if(i==2 || i==3)
                {
                    Dot(q+new Vector2(0,2),i==3?30:22,item);
                    if(i==2)Line(q,q+new Vector2(-6,15),9,item);
                    Line(q-new Vector2(1,9),q+new Vector2(8,-17),7,Forest);
                }
                if(i==4)
                {
                    Dot(q,32,item);
                    Line(q-new Vector2(14,8),q+new Vector2(14,-8),6,Gold);
                    Fill(new Rect(q.x-12,q.y-18,24,7),Stage.Colour("F4EAD0"));
                }
                Text(new Rect(x+55,845,86,29),Items[i],bagSmall,Forest);
                Text(new Rect(x+55,873,86,34),count+" / 6",bagType,count>0?Ink:Stage.Colour("797B70"));
            }
        }
        int room=Town.Inside(state.feet);
        if(room>=0 && !town.Upper)
        {
            if(Food.pans[room]==SupperState.Heat.Cooking)
            {
                Vector2 at=StovePoint(room)+new Vector2(91,-35);
                Dot(at,43,Forest);
                Text(Around(at,42),Mathf.CeilToInt(Food.cooking[room]).ToString(),bagType,Cream);
            }
            else if(Food.pans[room]==SupperState.Heat.Ready ||
                (Food.Count(Item.Fruit)>0 && Food.Count(Item.Vegetable)>0 && Food.Count(Item.Meal)==0))
                Beacon(StovePoint(room)+new Vector2(95,-8));
            if(room==Kitchen && Food.Invited && !Food.Together && Food.Count(Item.Meal)>0)Beacon(Project(Dinner,90));
        }
        if(room<0 && Near(state.feet,Doorstep,310))Beacon(Door(Kitchen)-new Vector2(0,55));
        if(!InGarden)return;
        if(!Food.Invited)Beacon(Project(Host,100));
        for(int i=0;i<4;i++)
        {
            if(Food.stock[i]!=0)continue;
            var at=SourcePoint(i);
            Dot(at,48,Forest);
            Text(Around(at,48),Mathf.CeilToInt(Food.refill[i]).ToString(),bagType,Cream);
        }
        int closest=-1;
        float distance=96;
        for(int i=0;i<12;i++)
        {
            float d=Vector2.Distance(Plot(i),state.feet);
            if(d<distance) {distance=d;closest=i;}
            if(Food.beds[i]!=SupperState.Crop.Growing)continue;
            var p=BedPoint(i)+new Vector2(0,23);
            Fill(new Rect(p.x-26,p.y,52,8),Cream,4);
            Fill(new Rect(p.x-26,p.y,52*(1-Food.growing[i]/SupperState.GrowTime),8),Forest,4);
        }
        if(closest>=0)Ring(BedPoint(closest),78,Cream,3);
    }
}
