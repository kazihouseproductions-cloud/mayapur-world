using UnityEngine;
using static SupperView;
using Item = SupperState.Item;

public partial class AfterTheRain
{
    enum Job { Invite, Supply, Bed, Cook, Serve, Talk }
    bool InGarden => Near(state.feet,Farm,448);
    bool AtNanis => Town.Inside(state.feet)==Kitchen;
    Vector2 SourcePoint(int n)=>Project(Sources[n],n<2?42:151);
    Vector2 BedPoint(int i)=>Project(Plot(i),Food.beds[i]==SupperState.Crop.Ripe?34:22);
    Vector2 StovePoint(int room)=>Project(Stove(room),62);
    Vector2 TablePoint=>Project(Dinner,37);
    Vector2 ResidentPoint(int n)=>ScreenAt(Residents[n],n==1?169:46);

    // Taps choose a projected object and walk to a reachable spot beside it.
    // E shares the exact same actions, but selects only a nearby object.
    bool TrySupper(Vector2? pointer)
    {
        int room=Town.Inside(state.feet);
        float best=float.PositiveInfinity;
        Job job=Job.Invite;
        int index=-1;
        Vector2 look=default,stand=default;
        void Offer(Job action,int id,Vector2 at,Vector2 from,Vector2 pixel,float radius,float reach)
        {
            float cost=pointer.HasValue?Vector2.Distance(pixel,pointer.Value)/radius:
                Vector2.Distance(at,state.feet)/reach;
            if(cost>1 || cost>=best)return;
            best=cost; job=action; index=id; look=at; stand=from;
        }

        float unit=Stage.W/span;
        if(room<0 && Near(state.feet,Farm,1190))
        {
            if(kitchen.AtFarm)
                Offer(Job.Invite,0,Host,Host+new Vector2(56,32),Project(Host,39),Mathf.Max(49,42*unit),96);
            for(int i=0;i<4;i++)
            {
                Vector2 at=Sources[i];
                Vector2 from=i<2?at+new Vector2(0,76):at+new Vector2(i==2?84:-84,48);
                Offer(Job.Supply,i,at,from,SourcePoint(i),Mathf.Max(49,(i<2?50:98)*unit),i<2?104:120);
            }
            for(int i=0;i<12;i++)
            {
                var at=Plot(i);
                Offer(Job.Bed,i,at,at+new Vector2(0,i%6<3?-44:87),BedPoint(i),Mathf.Max(36,37*unit),96);
            }
            // The raised vegetables on the lane are a signpost to the planting beds.
            if(index<0 && pointer.HasValue && (Near(pointer.Value,Project(new(452,1870),20),96*unit)
                || Near(pointer.Value,Project(new(631,1978),20),96*unit)))
            {
                WalkTo(Gate,()=>SupperTip(SupperHint()));
                return true;
            }
        }
        if(room>=0 && !Town.OnStair(state.feet))
        {
            if(!town.Upper)
            {
                Vector2 stove=Stove(room);
                Offer(Job.Cook,room,stove,stove+Town.Homes[room].front*68,StovePoint(room),61*unit,107);
            }
            if(room==Kitchen)
                Offer(Job.Serve,0,Dinner,Dinner+new Vector2(-147,63),TablePoint,93*unit,166);
            if(!Food.Together && (room==0 || room==1 && town.Upper || room==Kitchen))
            {
                int i=room==Kitchen?2:room;
                Vector2 at=Residents[i];
                Offer(Job.Talk,i,at,at+Town.Homes[room].right*(i==2?46:52),ResidentPoint(i),39*unit,83);
            }
        }
        if(index<0)return false;
        void Use()
        {
            Visitor.LookAt(look);
            string line;
            bool ok;
            switch(job)
            {
                case Job.Invite:
                    line=Food.Invite();
                    friends[Chiku].Greet();
                    ok=true;
                    break;
                case Job.Supply: ok=Food.Pick(index,out line); break;
                case Job.Bed: ok=Food.Tend(index,out line); break;
                case Job.Cook: ok=Food.Cook(index,out line); break;
                case Job.Serve: ok=Food.Serve(out line); break;
                default:
                    string who=index==2?"Nani":"Friend "+(index+1);
                    line=who+(Food.Invited?" • Let’s meet at Nani’s table!":" • Chiku is waiting at the farm.");
                    ok=false;
                    break;
            }
            if(job==Job.Supply && ok && Food.Invited && !Food.Together)line=SupperHint();
            SupperTip(line);
            if(ok)
            {
                kitchen.Sync(Food,state.feet);
                Celebrate(look,job==Job.Cook?96:job==Job.Supply && index>=2?163:48);
            }
            else Sound(knock);
        }
        if(pointer.HasValue) WalkTo(stand,Use);
        else { CancelWalk(); Use(); }
        return true;
    }

    void SupperTip(string line)
    {
        message=line;
        speakerId=Chiku;
        messageTime=3;
        hintUntil=clock+7;
    }

    string SupperHint()
    {
        if(Food.Together)return "Supper for four! Everyone’s at the table.";
        if(!Food.Invited)return "Meet Chiku between the two fruit trees.";
        int room=Town.Inside(state.feet);
        if(room>=0)
        {
            if(Food.pans[room]==SupperState.Heat.Ready)return "Tap the stove to pack your meal.";
            if(Food.pans[room]==SupperState.Heat.Cooking)return "Wait for the lid to lift.";
            if(Food.Count(Item.Meal)>0)return AtNanis?"Tap the table to serve one meal.":"Take your meal to Nani’s green house.";
            return "One fruit + one vegetable. Tap the stove.";
        }
        int needed=4-Food.served-Food.Count(Item.Meal)-Food.InKitchen;
        if(needed<=0 || Food.Count(Item.Fruit)>=needed && Food.Count(Item.Vegetable)>=needed)
            return "Visit Nani’s kitchen from the map.";
        if(Food.Count(Item.Vegetable)>=needed)return "Tap the trees to pick red fruit.";
        if(System.Array.IndexOf(Food.beds,SupperState.Crop.Ripe)>=0)return "Tap an orange carrot to harvest.";
        if(System.Array.IndexOf(Food.beds,SupperState.Crop.Sown)>=0)
            return Food.Count(Item.Water)>0?"Tap a seed to water it.":"Tap the well on the right for water.";
        return Food.Count(Item.Seed)==0?"Tap the wooden crate for seeds.":"Tap an empty patch to plant a seed.";
    }
}
