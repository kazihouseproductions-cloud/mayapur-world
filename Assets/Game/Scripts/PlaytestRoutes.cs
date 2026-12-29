using System.Collections;
using UnityEngine;
using static SupperView;
using Item=SupperState.Item;

// Opt-in player tests for awkward routes that a step-by-step walkthrough
// misses. All interactions enter via the same Tap and Drive as gameplay.
public partial class AfterTheRain
{
    IEnumerator TryGarden()
    {
        yield return TouchPoint(bagButton.center);
        yield return TouchPoint(Shortcut(0).center);
        yield return TouchPoint(Project(Host,39));
        yield return TouchPoint(SourcePoint(0));
        Check(Food.Count(Item.Seed)==4 && Food.stock[0]==2,"One visit to the crate covers four empty places");
        yield return Shot("01-seed");
        // Taps in quick succession, including an accidental double-tap.
        Tap(BedPoint(0)); Tap(BedPoint(0)); Tap(BedPoint(2)); Tap(BedPoint(7)); Tap(BedPoint(11));
        yield return WaitForTrip();
        Check(Food.Count(Item.Seed)==0 && Food.beds[0]==SupperState.Crop.Sown &&
            Food.beds[2]==SupperState.Crop.Sown && Food.beds[7]==SupperState.Crop.Sown &&
            Food.beds[11]==SupperState.Crop.Sown,"Each selected patch planted exactly once");
        yield return Shot("02-line");
        yield return TouchPoint(SourcePoint(1));
        Check(Food.Count(Item.Water)==4,"Collect water for planted seeds in one trip");
        yield return TouchPoint(BedPoint(7));
        Check(Food.Count(Item.Water)==0 && Food.beds[2]==SupperState.Crop.Growing,"Chiku waters the rest with collected water");
        yield return Shot("03-water");
        yield return TouchPoint(SourcePoint(3));
        Check(Food.Count(Item.Fruit)==3 && Food.stock[3]==0,"Pick the visible fruit together");
        yield return TouchPoint(SourcePoint(2));
        Check(Food.Count(Item.Fruit)==4 && Food.stock[2]==2,"Leave extra fruit on the second tree");
        yield return new WaitForSeconds(2.5f);
        yield return Shot("04-ripe");
        Tap(BedPoint(7));Tap(BedPoint(11));Tap(BedPoint(0));Tap(BedPoint(2));
        yield return WaitForTrip();
        Check(Food.Count(Item.Vegetable)==4,"Harvest remembered taps across both beds");
        yield return Shot("05-carry");
        Check(Food.Count(Item.Fruit)==4 && Food.stock[2]==2,"Harvesting does not collect the remaining fruit");
        var shortTrip=new SupperState();
        shortTrip.bag[2]=1;
        shortTrip.beds[8]=SupperState.Crop.Ripe;
        shortTrip.Invite();
        shortTrip.Gather(0,out _);
        shortTrip.Gather(1,out _);
        Check(shortTrip.Count(Item.Seed)==2 && shortTrip.Count(Item.Water)==2,"Pre-grown and packed vegetables count toward the next trip");
        Food.bag[0]=2;
        Tap(BedPoint(8));Tap(BedPoint(9));Drive(Vector2.left);
        yield return new WaitForSeconds(.35f);
        Check(!walking && Food.Count(Item.Seed)==2,"Drag cancels all queued work");
        Tap(BedPoint(9));Tap(BedPoint(8));Tap(mapButton.center);
        yield return WaitForTrip();
        yield return TouchPoint(mapButton.center);
        Check(!walking && Food.Count(Item.Seed)==2,"Map cancels all queued work");
    }

    IEnumerator TryBoats()
    {
        Vector2 spectator=props.BoatPoint(2);
        yield return TouchPoint(Boat(1));
        yield return new WaitForSeconds(1.3f);
        Check(Vector2.Distance(spectator,props.BoatPoint(2))>45,"Sheela launches a second boat");
        yield return Shot("01-race");
        var feet=state.feet;
        yield return TouchPoint(Boat(1));
        Check(state.boatsSailed==1 && state.feet==feet,"Splash during a race keeps the same round");
        yield return Shot("02-splash");
        yield return new WaitForSeconds(.55f);
        Check(props.BoatPoint(1).x>props.BoatPoint(2).x,"Splash overtakes Sheela");
        yield return new WaitForSeconds(5.05f);
        Check(props.BoatPoint(1).x>1200 && props.BoatPoint(2).x>1200,"Both boats reach the far bank");
        yield return Shot("03-finish");
        Check(Race.Finished && Race.PlayerFirst,"A single splash changes the winner");
        yield return new WaitForSeconds(2.4f);
        yield return TouchPoint(Boat(0));
        yield return new WaitForSeconds(6.1f);
        Check(Race.Finished && !Race.PlayerFirst && state.boatsSailed==2,"Sheela wins an unassisted rematch");
        yield return Shot("04-rematch");
    }

    IEnumerator TryDinner()
    {
        Food.Invite();
        Food.bag[2]=Food.bag[3]=5;
        var split=new SupperState();
        split.Invite();
        split.bag[2]=split.bag[3]=2;
        split.Cook(0,out _);
        split.bag[2]=split.bag[3]=3;
        split.Cook(1,out _);
        Check(split.InKitchen==4 && split.bag[2]==1 && split.bag[3]==1,"Two stoves reserve just four plates in total");
        split.Tick(3.1f);
        split.Cook(0,out _);
        split.Cook(1,out _);
        Check(split.Count(Item.Meal)==4 && split.InKitchen==0,"Two partial pots make a family supper");
        Enter(Place.Lane,false,Town.Homes[Kitchen].At(-142,71));
        yield return TouchPoint(StovePoint(Kitchen));
        Check(Food.Count(Item.Vegetable)==1 && Food.Count(Item.Fruit)==1,"Family pot leaves spare ingredients alone");
        yield return Shot("01-cook");
        yield return new WaitForSeconds(3.1f);
        yield return TouchPoint(StovePoint(Kitchen));
        Check(Food.Count(Item.Meal)==4 && Outing.Load(key).supper.Count(Item.Meal)==4,"Carry all four servings in one pickup");
        for(int i=0;i<4;i++)
        {
            yield return TouchPoint(TablePoint);
            Check(Food.served==i+1,"One place per tap");
            if(i==2)yield return Shot("02-places");
        }
        yield return new WaitForSeconds(2);
        yield return Shot("03-together");
        Food.bag[4]=1;
        yield return TouchPoint(TablePoint);
        Check(Food.Count(Item.Meal)==1 && Food.Together,"Extra table tap keeps spare food");
        yield return TouchPoint(Project(Seat(3),57));
        Check(Food.Count(Item.Meal)==0 && Food.Together,"Offer a second helping to a seated friend");
        yield return Shot("04-share");
    }

    IEnumerator TryReturn()
    {
        // Already finished the previous build. Keep the pot and the paint
        // invitation when choosing to play another supper.
        state.guest=state.seated=state.brought=true;
        state.servedPattern=0;
        state.servedPaint=1;
        state.boatsSailed=7;
        Food.served=4;
        Food.bag[2]=1;
        Enter(Place.Lane);
        messageTime=0;
        Check(Hint().Contains("flower"),"Returning sailors can discover the flowers");
        Check(Town.Neighbours[Sheela].y<RainProps.WaterY(Town.Neighbours[Sheela].x)-110,"Sheela stands clear of the water");
        Enter(Place.Garden);
        yield return new WaitForSeconds(.6f);
        Check(Vector2.Distance(guest.Feet,state.feet)>125,"The visitor and Baagh have separate places at tea");
        yield return Shot("00-return-tea");
        Enter(Place.Lane,false,Town.Homes[Kitchen].At(-142,71));
        yield return TouchPoint(bagButton.center);
        yield return Shot("01-invite");
        yield return TouchPoint(new(1430,260));
        Check(InGarden && kitchen.AtFarm && !Food.Invited,"Play supper again on a finished save");
        var file=Outing.Load(key);
        Check(file.guest && file.boatsSailed==7 && file.supper.Count(Item.Vegetable)==1 && file.servedPaint==1,
            "Another supper keeps friends, gifts, food and boat history");
        Food.served=0;
        Food.bag[2]=Food.bag[3]=4;
        Enter(Place.Lane,false,Gate);
        yield return TouchPoint(mapButton.center);
        yield return Shot("02-next");
        yield return TouchPoint(guidance.center);
        Check(Near(state.feet,Doorstep,8),"Map guide takes a full basket to the kitchen");
        Enter(Place.Lane,false,Town.Homes[0].center);
        yield return TouchPoint(StovePoint(0));
        yield return Shot("03-chiku");
        yield return TouchPoint(bagButton.center);
        yield return TouchPoint(Shortcut(1).center);
        yield return TouchPoint(bagButton.center);
        yield return Shot("04-forgotten");
        yield return TouchPoint(returnPot.center);
        Check(Town.Inside(state.feet)==0,"Find my cooking pot after changing houses");
        float until=clock+4;
        while(Food.pans[0]==SupperState.Heat.Cooking && clock<until)yield return null;
        yield return TouchPoint(StovePoint(0));
        Check(Food.Count(Item.Meal)==4,"Bring the family pot home");
        Enter(Place.Lane,false,Town.Homes[Kitchen].At(-142,71));
        Tap(TablePoint);Tap(TablePoint);Tap(TablePoint);Tap(TablePoint);Tap(TablePoint);
        yield return WaitForTrip();
        yield return new WaitForSeconds(1.5f);
        Check(Food.Together && Food.Count(Item.Meal)==0,"Remember four quick table taps, no fifth helping taken");
        yield return Shot("05-repeat");
    }
}
