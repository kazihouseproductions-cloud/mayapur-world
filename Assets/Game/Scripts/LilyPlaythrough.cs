using System.Collections;
using UnityEngine;

// A child can tap faster than the fish can jump. Play the route through the
// same world taps as a touchscreen and check the independent save.
public partial class AfterTheRain
{
    IEnumerator TryLilies()
    {
        yield return Shot("01-lane");
        var hold=FlowerPoint(2);
        Tap(hold);
        yield return new WaitForSeconds(.68f);
        Check(Near(FlowerPoint(2),hold,30),"The first tap does not move the next target");
        Tap(hold); Tap(hold);
        Check(Outing.Load(key).lilies=="222","Triple tap at the original screen position stays on the flower");
        yield return new WaitForSeconds(1.25f);
        Check(Lilies.Family && Lilies.Flip,"A repeated triple calls the little fish");
        yield return Shot("00-school");
        Enter(Place.Lane);
        yield return new WaitForSeconds(.55f);
        var start=state.feet;
        Tap(FlowerPoint(2));
        Check(state.lilies=="222","An unfinished trick keeps the previous one");
        Tap(FlowerPoint(0));Tap(FlowerPoint(1));
        yield return new WaitForSeconds(.39f);
        Check(!walking && state.feet==start,"Three water taps keep my feet on the bank");
        Check(state.boatsSailed==0,"Picking flowers does not start the race");
        yield return Shot("02-fish");
        var flight=Lilies.Progress;
        yield return TouchPoint(mapButton.center);
        Check(Lilies.Progress==flight && mode==ViewMode.Map,"Map pauses the jump");
        Tap(mapButton.center);
        for(float until=clock+3; !Free && clock<until;)yield return null;
        yield return new WaitForSeconds(2.90f);
        yield return Shot("03-sheela");
        yield return new WaitForSeconds(.96f);
        yield return Shot("04-hop");
        Check(Outing.Load(key).lilies=="201","My choices survive in order");
        yield return new WaitForSeconds(1.5f);
        Check(Lilies.Turn==LilyGame.Phase.Bow && Lilies.LastHit==1,"Boat ends on last chosen flower");
        yield return Shot("05-finish");
        yield return TouchPoint(TeaInvite.center);
        Check(Here==Place.Garden,"Follow the garden invitation with no reading");
        Check(ByGarland,"Garland available before the tea quest");
        yield return Shot("06-garden");
        Tap(ScreenAt(RainProps.Garland,133));
        Check(garlandWave>0 && !state.brought,"Admire the garland without completing tea");
        yield return Travel(Place.Lane);
        Tap(Project(friends[Sheela].Feet,38));
        Check(Lilies.Reply && Lilies.Picks=="201","Sheela recalls the same route after travel");
        Tap(FlowerPoint(1));Tap(FlowerPoint(1));Tap(FlowerPoint(2));
        yield return new WaitForSeconds(1.05f);
        Check(Lilies.Flip,"Double tap makes a flip");
        yield return Shot("07-flip");
        Check(Outing.Load(key).lilies=="112","New sequence replaces only the last complete one");
        CheckSequences();
        yield return TouchPoint(Boat(2));
        Check(Race.Active && !Lilies.Showing && state.lilies=="112","Switch to racing without erasing the trick");
    }

    void CheckSequences()
    {
        var pond=new LilyGame();
        for(int n=0;n<27;n++)
        {
            pond.Reset();
            pond.Add(n/9);
            pond.Add((n/3)%3);
            pond.Add(n%3);
            // Compare with the original input even after the temporary reply clears.
            string order=$"{n/9}{(n/3)%3}{n%3}";
            string jumps="";
            for(int tick=0;tick<280;tick++)
                if(pond.Tick(.031f))jumps+=pond.LastHit;
            Check(jumps==order+order && !pond.Showing,
                "Fish and boat land in the same order "+jumps);
        }
        Check(!LilyGame.Valid("2") && !LilyGame.Valid("34-") && !LilyGame.Valid(null),
            "Incomplete or invalid memories are ignored");
    }

    IEnumerator ResumeLilies()
    {
        Check(state.lilies=="112" && !Race.Active,"Restored my trick after quitting during a race");
        state.lessMotion=true;
        Tap(Encore.center);
        yield return new WaitForSeconds(1.1f);
        Check(Lilies.Reply && Lilies.Picks=="112","Replay with reduced motion");
        yield return Shot("08-quiet");
        yield return TouchPoint(mapButton.center);
        yield return TouchPoint(PinAt((int)Place.Garden));
        Check(ByGarland && !state.printed && !state.brought,"Flower memory is independent of painted pot");
        yield return Shot("09-memory");
    }
}
