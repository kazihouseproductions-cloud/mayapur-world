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
    int AwayPot
    {
        get
        {
            int stove=Food.NextStove();
            return stove==Town.Inside(state.feet) && !town.Upper?-1:stove;
        }
    }
    // Only take over the map suggestion while the child is actually
    // gardening or cooking. Keep the four friend portraits available.
    int SupperStop
    {
        get
        {
            if(Food.Together)return -1;
            if(!InGarden && !AtNanis && !Near(state.feet,Doorstep,310) &&
                !(Town.Inside(state.feet)>=0 && Food.Invited))return -1;
            if(!Food.Invited)return 0;
            if(Food.Count(Item.Meal)>0 || Food.MissingVeg==0 && Food.MissingFruit==0)return 1;
            return 0;
        }
    }
    Rect AgainButton=>new(1242,AwayPot<0?226:311,380,74);
    readonly Rect returnPot=new(1242,226,380,70);
    static readonly string[] Kitchens={"Chiku’s pot","Sheela’s pot","Baagh’s pot","Nani’s pot"};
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
            if(Food.Together && AgainButton.Contains(p))
            {
                // Only start a new invitation. The backpack, crops, stoves,
                // settings and the entire tea outing stay untouched.
                Food.served=-1;
                cheering=0;
                GoForSupper(0);
                return true;
            }
            if(AwayPot>=0 && returnPot.Contains(p))
            {
                int stove=AwayPot;
                Vector2 stop=Stove(stove)+Town.Homes[stove].front*68;
                bagOpen=false;
                Enter(Town.NearPlace(stop),false,stop);
                Visitor.LookAt(Stove(stove));
                return true;
            }
            for(int i=0;i<2;i++)
                if(Shortcut(i).Contains(p)){GoForSupper(i);return true;}
            bagOpen=false;
        }
        return false;
    }

    // The same two pictures appear on both routes into supper. Children
    // can recognise the carrot and Nani without reading the destination.
    void StopPicture(Vector2 at,int stop,float size)
    {
        if(stop==1) {Portrait(at,Nani,size,Cream);return;}
        Dot(at,size,Cream);
        float s=size/60f;
        Vector2 top=at+new Vector2(4,-6)*s;
        Line(top,at+new Vector2(4,-19)*s,7*s,Forest);
        Line(top,at+new Vector2(16,-15)*s,8*s,Forest);
        Line(top,at+new Vector2(18,-4)*s,6*s,Forest);
        var orange=Stage.Colour("ED681B");
        for(int j=0;j<5;j++)
            Dot(at+new Vector2(2-3.7f*j,-2+4.6f*j)*s,(23-4*j)*s,orange);
        Line(at+new Vector2(-4,-4)*s,at+new Vector2(0,-2)*s,3*s,Gold);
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
                if(i==SupperStop)Ring(pos,121,Gold,7);
                Dot(pos,103,Cream);
                StopPicture(pos-Vector2.up*10,i,82);
                var label=new Rect(pos.x-48,pos.y+20,96,32);
                Fill(label,Cream,16);
                Text(label,i==0?"Farm":"Nani’s",bagSmall,Ink);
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
                bool ready=Food.Invited && (Food.Count(Item.Meal)>0 || Food.MissingVeg+Food.MissingFruit==0);
                bool suggested=!Food.Together && AwayPot<0 && (ready?i==1 && !AtNanis:i==0 && !InGarden);
                Panel(rect,suggested?Gold:Cream);
                StopPicture(new Vector2(rect.x+38,rect.center.y),i,61);
                Text(new Rect(rect.x+66,rect.y,rect.width-76,rect.height),
                    i==0?"Farm":"Nani’s",bagType,Ink);
            }
        if(bagOpen && Food.Together)
        {
            var button=AgainButton;
            Panel(button,Cream);
            Text(button,"Cook supper again",bagType,Ink);
        }
        if(bagOpen && AwayPot>=0)
        {
            Panel(returnPot,Gold);
            Text(returnPot,Kitchens[AwayPot]+(Food.pans[AwayPot]==SupperState.Heat.Ready?" • ready":" • cooking"),bagType,Ink);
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
        if(room==Kitchen && cheering>0 && Food.Together)
        {
            for(int i=0;i<4;i++)
            {
                if(cheerFor>=0 && i!=cheerFor)continue;
                float age=(cheerFor<0?1.8f:1.5f)-cheering-(cheerFor<0?i*.19f:0);
                if(age<.16f || age>1.36f)continue;
                var at=Project(Seat(i),110)+(state.lessMotion?Vector2.zero:Vector2.up*28*age);
                float size=state.lessMotion?1:Mathf.Clamp01((age-.16f)*5)*Mathf.Clamp01((1.36f-age)*4);
                for(int j=-1;j<=1;j+=2)
                    Line(at+new Vector2(10*j,0)*size,at+new Vector2(0,13)*size,23*size,Coral);
            }
        }
        if(room>=0 && !town.Upper)
        {
            if(Food.Portions(room)>1)
            {
                var p=StovePoint(room)+new Vector2(159,24);
                Panel(new Rect(p.x-63,p.y-20,126,40),Cream);
                for(int j=0;j<Food.Portions(room);j++)
                {
                    Vector2 bowl=p+new Vector2(28*(j-(Food.Portions(room)-1)*.5f),0);
                    Dot(bowl,22,Forest);
                    Line(bowl-new Vector2(9,5),bowl+new Vector2(9,-5),6,Gold);
                }
            }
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
        else if(!Food.Together)
        {
            if(Food.Unplanted>0 && Food.Count(Item.Seed)==0) Beacon(Project(Sources[0],83));
            else if(Food.Unplanted==0 && Food.MissingVeg>0 && Food.Planted(SupperState.Crop.Sown)>0)
            {
                if(Food.Count(Item.Water)==0)Beacon(Project(Sources[1],120));
                else for(int i=0;i<12;i++)if(Food.beds[i]==SupperState.Crop.Sown)
                {
                    var q=BedPoint(i);
                    Ring(q,63,Stage.Colour("A1F1FF"),4);
                }
            }
            else if(Food.Unplanted==0 && Food.MissingFruit>0)
                for(int i=2;i<4;i++)if(Food.stock[i]>0)Beacon(SourcePoint(i)+new Vector2(0,63));
            if(Food.MissingVeg+Food.MissingFruit==0 && !bagOpen)
                Beacon(bagButton.center+new Vector2(-78,112));
        }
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
            if(i==activePlot || gardenQueue.Contains(i))
                Ring(BedPoint(i),76,i==activePlot?Gold:Cream,5);
            if(waterShow>0 && (helpedPlots&(1<<i))!=0)
                DrawWater(i);
            float d=Vector2.Distance(Plot(i),state.feet);
            if(d<distance) {distance=d;closest=i;}
            if(Food.beds[i]!=SupperState.Crop.Growing)continue;
            var p=BedPoint(i)+new Vector2(0,23);
            Fill(new Rect(p.x-26,p.y,52,8),Cream,4);
            Fill(new Rect(p.x-26,p.y,52*(1-Food.growing[i]/SupperState.GrowTime),8),Forest,4);
        }
        if(closest>=0 && activePlot<0 && !walking)Ring(BedPoint(closest),78,Cream,3);
    }

    void DrawWater(int i)
    {
        Vector2 a=Project(Host,47), b=BedPoint(i);
        for(int j=0;j<5;j++)
        {
            float f=(1-waterShow)*1.6f-j*.11f-i*.012f;
            if(f<0 || f>1)continue;
            var q=Vector2.Lerp(a,b,f)-Vector2.up*(4*f*(1-f)*106);
            Dot(q,16,Cream);
            Dot(q,12,Stage.Colour("39BEE3"));
        }
    }
}
