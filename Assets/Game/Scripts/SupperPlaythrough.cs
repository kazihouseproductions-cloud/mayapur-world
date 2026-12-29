using System.Collections;
using UnityEngine;
using static SupperView;
using Item = SupperState.Item;

// The -checkKitchen run uses its own save slot. All interactive steps use Tap
// and Advance, including the second tap to take each meal off the stove.
public partial class AfterTheRain
{
    void CheckGardenRules()
    {
        var s=new SupperState();
        Check(!s.Serve(out _) && !s.Invited,"Table waits for Chiku");
        for(int bed=0;bed<2;bed++)
        {
            for(int i=0;i<6;i++)
                Check(s.Pick(0,out _) && s.Pick(1,out _),"Available seed and water");
            Check(!s.Pick(0,out _) && !s.Pick(1,out _),"Empty sources wait");
            for(int i=bed*6;i<bed*6+6;i++)
                Check(s.Tend(i,out _) && s.Tend(i,out _) && !s.Tend(i,out _),"Crop must grow "+i);
            s.Tick(3.9f);
            Check(s.beds[bed*6]==SupperState.Crop.Growing,"Four seconds to grow");
            s.Tick(4);
            Check(!s.Pick(0,out _) && !s.Pick(1,out _),"No early refill");
            s.Tick(.2f);
        }
        for(int i=0;i<6;i++)
            Check(s.Tend(i,out _) && s.Pick(i<3?2:3,out _),"Harvest and pick");
        s.Tick(9);
        Check(!s.Tend(6,out _) && s.beds[6]==SupperState.Crop.Ripe &&
            !s.Pick(2,out _) && s.stock[2]==3,"Full backpack preserves both crops and fruit");
        for(int i=0;i<4;i++) Check(s.Cook(i,out _) && !s.Cook(i,out _),"Independent stove "+i);
        s.Tick(3.1f);
        s.bag[(int)Item.Meal]=6;
        Check(!s.Cook(2,out _) && s.pans[2]==SupperState.Heat.Ready,"Full backpack leaves meal on stove");
        s.Invite();
        Check(s.Serve(out _) && s.Cook(2,out _) && s.Count(Item.Meal)==6,"Return to uncollected meal");
        Check(s.Serve(out _) && s.Serve(out _) && s.Serve(out _) && !s.Serve(out _) &&
            s.Count(Item.Meal)==3,"Exactly four deliveries, no extra food taken");
    }

    IEnumerator OtherKitchens()
    {
        // Check that new doorways and the two beds connect to the main walking grid.
        var path=new System.Collections.Generic.Queue<Vector2>();
        Check(town.paths.Route(state.feet,Gate,path) && town.paths.Route(Gate,Doorstep,path),
            "Both stops reachable on foot from the lane");
        Check(town.paths.Route(Doorstep,Dinner+new Vector2(-147,63),path),"Walk to the table through the door");
        var saved=JsonUtility.ToJson(state);
        state.supper=new SupperState();
        Food.bag[(int)Item.Vegetable]=Food.bag[(int)Item.Fruit]=3;
        for(int i=0;i<3;i++)
        {
            Enter(i==2?Place.Yard:Place.Lane,false,Town.Homes[i].center);
            if(i==0)
            {
                yield return TouchPoint(ResidentPoint(0));
                Check(message!=null && message.StartsWith("Friend 1"),"Friend 1 in the peach house");
            }
            if(i==1)
            {
                yield return TouchPoint(StairPoint(.5f));
                yield return TouchPoint(ResidentPoint(1));
                Check(town.Upper && message!=null && message.StartsWith("Friend 2"),"Friend 2 upstairs");
                yield return Shot("guest-upstairs");
                yield return TouchPoint(StairPoint(.5f));
                Check(!town.Upper,"Come back down to cook");
            }
            yield return TouchPoint(StovePoint(i));
            Check(Food.pans[i]==SupperState.Heat.Cooking,"Cook inside home "+i);
            yield return Shot("stove-"+i);
            Food.Tick(3.01f);
            kitchen.Sync(Food,state.feet);
            TrySupper(null);
            Check(Food.Count(Item.Meal)==i+1,"E picks up meal in home "+i);
        }
        state=JsonUtility.FromJson<Outing>(saved);
        Enter(Place.Lane,true);
    }

    IEnumerator KitchenTrip()
    {
        CheckGardenRules();
        yield return OtherKitchens();
        yield return TouchPoint(bagButton.center);
        yield return Shot("00-backpack");
        yield return TouchPoint(Shortcut(0).center);
        yield return Shot("01-farm");
        Check(InGarden && kitchen.AtFarm,"Chiku at farm");
        yield return TouchPoint(Project(Host,39));
        Check(Food.Invited,"Invited to supper");
        for(int i=0;i<4;i++)yield return TouchPoint(SourcePoint(0));
        Check(Food.Count(Item.Seed)==4,"Seed crate");
        int[] chosen={0,4,8,10};
        foreach(int slot in chosen)yield return TouchPoint(BedPoint(slot));
        Check(Food.Count(Item.Seed)==0 && Food.beds[10]==SupperState.Crop.Sown,"Both beds planted");
        yield return Shot("02-seeds");
        for(int i=0;i<4;i++)yield return TouchPoint(SourcePoint(1));
        Check(Food.Count(Item.Water)==4,"Collected water");
        foreach(int slot in chosen)yield return TouchPoint(BedPoint(slot));
        Check(Food.Count(Item.Water)==0 && Food.beds[10]==SupperState.Crop.Growing,"Watered four plants");
        yield return Shot("03-sprouts");
        var plants=Outing.Load(key).supper;
        Check(plants.Invited && plants.beds[10]==SupperState.Crop.Growing && plants.stock[0]==2 &&
            plants.stock[1]==2 && plants.Count(Item.Water)==0,"Garden and backpack share a checkpoint");
        for(int i=0;i<4;i++)yield return TouchPoint(SourcePoint(i<3?2:3));
        Check(Food.Count(Item.Fruit)==4,"Fruit from both trees");
        yield return new WaitForSeconds(1.2f);
        yield return Shot("04-harvest");
        foreach(int slot in chosen) yield return TouchPoint(BedPoint(slot));
        Check(Food.Count(Item.Vegetable)==4,"Four vegetables picked");
        yield return TouchPoint(mapButton.center);
        yield return Shot("05-map");
        yield return TouchPoint(Destination(1));
        yield return Shot("06-nanis");
        yield return TouchPoint(Door(Kitchen));
        yield return new WaitForSeconds(.7f);
        Check(AtNanis && town.Cutaway(Kitchen),"Green house entry");
        yield return Shot("07-kitchen");
        if(!AtNanis || Food.Count(Item.Vegetable)!=4 || Food.Count(Item.Fruit)!=4)yield break;
        for(int i=0;i<4;i++)
        {
            yield return TouchPoint(StovePoint(Kitchen));
            Check(Food.pans[Kitchen]==SupperState.Heat.Cooking && Food.Count(Item.Fruit)==3-i &&
                Food.Count(Item.Vegetable)==3-i,"One pair into stove "+i);
            if(i==0)
            {
                yield return Shot("08-cooking");
                var saved=Outing.Load(key).supper;
                Check(saved.pans[Kitchen]==SupperState.Heat.Cooking && saved.Count(Item.Fruit)==3 &&
                    saved.Count(Item.Meal)==0,"Stored cooking stage and both ingredient counts");
                yield return TouchPoint(StovePoint(Kitchen));
                Check(Food.Count(Item.Meal)==0,"No early pickup");
            }
            float start=Time.time;
            while(Food.pans[Kitchen]==SupperState.Heat.Cooking && Time.time-start<5)yield return null;
            if(i==0)yield return Shot("09-ready");
            yield return TouchPoint(StovePoint(Kitchen));
            Check(Food.Count(Item.Meal)==1 && Food.pans[Kitchen]==SupperState.Heat.Off,"Meal packed "+i);
            yield return TouchPoint(TablePoint);
            Check(Food.served==i+1 && Food.Count(Item.Meal)==0 && kitchen.Sitting==(i==3),"Plate "+(i+1));
            if(i==2)yield return Shot("10-three");
        }
        yield return new WaitForSeconds(1);
        yield return Shot("11-supper");
        yield return TouchPoint(TablePoint);
        Check(Food.served==4 && Outing.Load(key).supper.Together,"Supper completed and saved");
        yield return TouchPoint(Project(Town.Homes[Kitchen].door));
        Check(!AtNanis,"Walk out after supper");
        yield return TouchPoint(Door(Kitchen));
        Check(AtNanis && kitchen.Sitting,"Family remains together on return");
    }
}
