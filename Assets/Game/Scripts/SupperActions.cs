using UnityEngine;
using System.Collections.Generic;
using Crop=SupperState.Crop;
using static SupperView;
using Item = SupperState.Item;

public partial class AfterTheRain
{
    enum Job { Invite, Supply, Bed, Cook, Serve, Talk, Share }
    const int FriendOne=5,FriendTwo=6,Nani=7;
    static readonly int[] Diners={Chiku,Nani,FriendOne,FriendTwo};
    static readonly string[] Thanks={"I saved a carrot for you!","You remembered my favourite!","More soup? Thank you!","Let’s cook together again!"};
    int platesToPlace;
    float plateDelay;
    void ServeNext()
    {
        platesToPlace=Mathf.Max(0,platesToPlace-1);
        plateDelay=.27f;
        Visitor.LookAt(Dinner);
        bool ok=Food.Serve(out string line);
        SupperTip(line,Nani);
        if(!ok){platesToPlace=0;Sound(knock);return;}
        if(Food.Together)
        {
            kitchen.Arrive();
            cheering=1.8f;
            cheerFor=-1;
        }
        kitchen.Sync(Food,state.feet);
        Celebrate(Dinner+new Vector2(Food.served%2==1?-37:37,Food.served<=2?-24:24),59);
    }

    float cheering;
    int cheerFor;
    bool InGarden => Near(state.feet,Farm,448);
    bool AtNanis => Town.Inside(state.feet)==Kitchen;
    Vector2 SourcePoint(int n)=>Project(Sources[n],n<2?42:151);
    Vector2 BedPoint(int i)=>Project(Plot(i),Food.beds[i]==SupperState.Crop.Ripe?34:22);
    Vector2 StovePoint(int room)=>Project(Stove(room),62);
    Vector2 TablePoint=>Project(Dinner,37);
    Vector2 ResidentPoint(int n)=>ScreenAt(Residents[n],n==1?169:46);

    // Only distinct patches in the same stage queue up. Choosing another
    // action, steering or opening the map cancels all unstarted work.
    readonly Queue<int> gardenQueue=new();
    int activePlot=-1;
    Crop selectedPhase;
    int helpedPlots;
    float waterShow;

    void SelectPlot(int slot)
    {
        Crop phase=Food.beds[slot];
        if(activePlot>=0 && phase==selectedPhase)
        {
            if(slot!=activePlot && !gardenQueue.Contains(slot))gardenQueue.Enqueue(slot);
            return;
        }
        CancelWalk();
        selectedPhase=phase;
        gardenQueue.Enqueue(slot);
        NextPlot();
    }

    void NextPlot()
    {
        activePlot=-1;
        while(gardenQueue.Count>0)
        {
            int slot=gardenQueue.Dequeue();
            if(Food.beds[slot]!=selectedPhase)continue;
            Vector2 at=Plot(slot);
            activePlot=slot;
            StartRoute(at+new Vector2(0,slot%6<3?-44:87),()=>{
                TendPlot(slot);
                NextPlot();
            });
            if(walking)return;
            activePlot=-1;
        }
    }

    void TendPlot(int slot)
    {
        Visitor.LookAt(Plot(slot));
        Crop phase=Food.beds[slot];
        if(!Food.Tend(slot,out string tip))
        {
            SupperTip(tip);
            Sound(knock);
            gardenQueue.Clear();
            return;
        }
        if(phase==Crop.Sown)
        {
            // The child waters the chosen seed. Chiku uses only the water
            // the child actually collected, for other seeds already in soil.
            helpedPlots=1<<slot;
            if(kitchen.AtFarm && Food.Invited)
                for(int j=0;j<Food.beds.Length && Food.Count(Item.Water)>0;j++)
                    if(Food.beds[j]==Crop.Sown && Food.Tend(j,out _))helpedPlots|=1<<j;
            waterShow=state.lessMotion?0:1;
            if(helpedPlots!=(1<<slot))
            {
                friends[Chiku].Greet();
                tip="I’ll help! Watch our carrots grow.";
            }
        }
        kitchen.Sync(Food,state.feet);
        if(phase!=Crop.Sown && Food.Invited && !Food.Together)tip=SupperHint();
        SupperTip(tip);
        Celebrate(Plot(slot),phase==Crop.Ripe?54:34);
    }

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
            if(room==Kitchen && Food.Together && pointer.HasValue)
            {
                // A deliberate tap on a friend offers seconds. Tapping a
                // plate instead must never consume spare food.
                for(int seat=0;seat<4;seat++)
                {
                    Vector2 p=Seat(seat);
                    Offer(Job.Share,seat,p,Dinner+new Vector2(seat%2==0?-147:147,65),Project(p,61),35*unit,93);
                }
            }
            if(!Food.Together && (room==0 || room==1 && town.Upper || room==Kitchen))
            {
                int i=room==Kitchen?2:room;
                Vector2 at=Residents[i];
                Offer(Job.Talk,i,at,at+Town.Homes[room].right*(i==2?46:52),ResidentPoint(i),39*unit,83);
            }
        }
        if(index<0)return false;
        if(job==Job.Bed && pointer.HasValue){SelectPlot(index);return true;}
        if(job==Job.Serve && pointer.HasValue)
        {
            if(platesToPlace>0)
            {
                if(platesToPlace<Food.Count(Item.Meal) && platesToPlace+Food.served<4)platesToPlace++;
                return true;
            }
            WalkTo(stand,ServeNext);
            if(walking)platesToPlace=1;
            return true;
        }
        void Use()
        {
            Visitor.LookAt(look);
            string line;
            bool ok;
            int speaker=AtNanis?Nani:Chiku;
            switch(job)
            {
                case Job.Invite:
                    line=Food.Invite();
                    friends[Chiku].Greet();
                    ok=true;
                    break;
                case Job.Supply: ok=Food.Gather(index,out line); break;
                case Job.Bed: TendPlot(index); return;
                case Job.Cook: ok=Food.Cook(index,out line); break;
                case Job.Serve: ServeNext();return;
                case Job.Share:
                    speaker=Diners[index];
                    ok=Food.Share();
                    if(ok)
                    {
                        line=Thanks[index];
                        if(!state.lessMotion)kitchen.Thank(index);
                        cheerFor=index;
                        cheering=1.5f;
                    }
                    else line="Cook another bowl if you’d like to share.";
                    break;
                default:
                    speaker=FriendOne+index;
                    string who=index==2?"Nani":"Friend "+(index+1);
                    line=who+(Food.Invited?" • Let’s meet at Nani’s table!":" • Chiku is waiting at the farm.");
                    ok=false;
                    break;
            }
            if(job==Job.Supply && ok && Food.Invited && !Food.Together)line=SupperHint();
            SupperTip(line,speaker);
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

    void SupperTip(string line,int speaker=Chiku)
    {
        message=line;
        speakerId=speaker;
        messageTime=3;
        hintUntil=clock+7;
    }

    string SupperHint()
    {
        int room=Town.Inside(state.feet);
        if(room>=0)
        {
            if(Food.pans[room]==SupperState.Heat.Ready)return "Tap the open pot to pack the food.";
            if(Food.pans[room]==SupperState.Heat.Cooking)return "Wait for the lid to lift.";
        }
        if(Food.Together && bagOpen)return "Choose Cook supper again for a new visit.";
        if(Food.Together)return Food.Count(Item.Meal)>0?"Tap a seated friend to share seconds.":
            "Supper for four! Cook more to share.";
        if(!Food.Invited)return InGarden?"Tap Chiku between the fruit trees.":"Choose Farm and meet Chiku.";
        if(AtNanis && Food.Count(Item.Meal)>0)return "Tap the table to serve one meal.";
        if(Food.InKitchen>0 && Food.PairsNeeded==0)
            return bagOpen?"Tap the gold pot shortcut.":"Open the backpack to find your pot.";
        if(Food.PairsNeeded==0)return "Visit Nani’s green house to serve supper.";
        if(room>=0 && Food.Count(Item.Fruit)>0 && Food.Count(Item.Vegetable)>0)
            return "Tap the stove to cook for everyone.";
        if(Food.MissingVeg==0 && Food.MissingFruit==0)return "Open the backpack and visit Nani’s.";
        if(!InGarden)return bagOpen?"Choose Farm to gather ingredients.":"Open the backpack and choose Farm.";
        if(Food.Unplanted>0)return Food.Count(Item.Seed)>0?"Tap the patches you want to plant.":"Tap the wooden crate for seeds.";
        if(Food.MissingVeg>0 && Food.Planted(Crop.Sown)>0)
            return Food.Count(Item.Water)>0?"Water a seed. I’ll help with the rest!":"Collect water from the well on the right.";
        if(Food.MissingFruit>0)return "Tap the trees to pick red fruit.";
        if(Food.Planted(Crop.Ripe)>0)return "Tap the orange carrots to harvest.";
        return "Watch for orange carrots!";
    }
}
