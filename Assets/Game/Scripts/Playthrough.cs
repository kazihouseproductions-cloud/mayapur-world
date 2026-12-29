using System.Collections;
using System.IO;
using UnityEngine;

// Opt-in black-box route for a built player. Uses the same taps, movement,
// arrival callbacks and saved data as play. Never touches the player's outing.
public partial class AfterTheRain
{
    int checks;
    bool failed;

    void Check(bool ok,string what)
    {
        if(!ok) { failed=true; Debug.LogError("FAIL "+what); }
        else { checks++; Debug.Log("PASS "+what); }
    }
    IEnumerator Shot(string name)
    {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(testDir,name+".png"));
        yield return null;
        yield return null;
    }

    IEnumerator TouchPoint(Vector2 p)
    {
        Tap(p);
        float start=Time.realtimeSinceStartup;
        while(walking && Time.realtimeSinceStartup-start<6) yield return null;
        Check(!walking,"Arrived "+p+" at "+state.feet);
        yield return new WaitForSeconds(.45f);
    }

    IEnumerator Travel(Place target)
    {
        if(mode==ViewMode.Play) yield return TouchPoint(mapButton.center);
        yield return TouchPoint(Paths.Pins[(int)target]);
        Check(mode==ViewMode.Play && Here==target,"Entered "+target);
    }

    IEnumerator SmokeTest()
    {
        yield return new WaitForSeconds(.7f);
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkSupper")>=0)
        {
            // Additive for this check only. Leave both production scenes untouched.
            var old=UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(1,UnityEngine.SceneManagement.LoadSceneMode.Additive);
            yield return old;
            yield return null;
            Check(FindFirstObjectByType<PlayerController>()!=null,"The original player starts");
            Check(FindFirstObjectByType<SupperQuest>()!=null,"The original supper quest loads");
            Debug.Log("MAYAPUR TEST "+(failed?"FAILED":"PASSED")+" checks="+checks);
            Application.Quit(failed?1:0);
            yield break;
        }
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-resumeRain")>=0)
        {
            Check(Here==Place.Garden && state.guest && state.seated && state.servedPattern==0 &&
                state.servedPaint==1 && state.boatsSailed>0,"Reopened with invitation, pot, cushion and boat memory");
            yield return Shot("10-remembered");
            yield return Travel(Place.Forest);
            yield return TouchPoint(Paths.Marks[1]);
            Check(state.pattern==1 && !state.printed && state.servedPattern==0,"New pattern keeps gifted pot");
            yield return Travel(Place.Yard);
            yield return TouchPoint(RainProps.Bowls[2]);
            yield return TouchPoint(Pot);
            yield return Travel(Place.Garden);
            yield return TouchPoint(Table);
            Check(state.guest && state.servedPaint==2 && state.servedPattern==1,"Second gift preserves the invitation");
            yield return Travel(Place.Lane);
            yield return TouchPoint(props.BoatPoint(2));
            Check(state.boatsSailed>1,"Free play still works after tea");
            yield return Shot("11-return");
        }
        else
        {
            yield return Shot("01-lane");
            var origin=state.feet;
            WalkTo(new(387,690),()=>failed=true);
            Drive(Vector2.right);
            Check(!walking && state.feet.x>origin.x,"Dragging cancels a pending action");
            yield return TouchPoint(props.BoatPoint(1));
            Check(state.boatsSailed==1,"Sailed a paper boat");
            yield return Shot("02-race");
            yield return TouchPoint(mapButton.center);
            Check(mode==ViewMode.Map,"Map button");
            yield return Shot("03-town");
            var pos=MapPosition;
            var before=state.feet;
            for(int i=0;i<10;i++){ Drive(Vector2.right); yield return null; }
            Tap(new Vector2(1460,493));
            yield return new WaitForSeconds(.3f);
            Check(mode==ViewMode.Map && !walking && MapPosition==pos && state.feet==before,"Map ignores drag, direction keys and empty ground");
            yield return Shot("03-still");
            Zoom(-1);
            Check(mode==ViewMode.Play && state.feet==before,"Zooming back in keeps position");
            Zoom(1);
            Tap(Paths.Pins[(int)Place.Forest]);
            Check(mode==ViewMode.Play && Here==Place.Forest && !walking,"Portrait jumps directly to the chosen location");
            Enter(Place.Lane);
            Zoom(1);
            yield return TouchPoint(extraButton.center);
            Check(mode==ViewMode.Clouds,"Above clouds");
            yield return Shot("04-menu");
            Tap(settingsButton.center);
            Tap(soundButton.center);Tap(motionButton.center);
            Check(state.lessMotion && state.quiet,"Settings work");
            Tap(soundButton.center);Tap(motionButton.center);
            Tap(new(825,630));Tap(continueButton.center);
            Check(mode==ViewMode.Map && !settings,"Continue");
            yield return Travel(Place.Yard);
            yield return TouchPoint(Pot);
            Check(!state.printed && !state.brought,"Cannot stamp an empty pot");
            yield return Travel(Place.Forest);
            yield return Shot("05-bridge");
            yield return TouchPoint(Paths.Marks[2]);
            Check(state.pattern==2,"Found fireflies");
            yield return TouchPoint(Paths.Marks[0]);
            Check(state.pattern==0,"Changed choice to leaf");
            yield return Travel(Place.Yard);
            yield return Shot("06-paints");
            yield return TouchPoint(RainProps.Bowls[1]);
            yield return TouchPoint(Pot);
            Check(state.paint==1 && state.printed && state.HasGift,"Printed blue leaf pot");
            yield return Shot("07-printed");
            yield return Travel(Place.Garden);
            yield return TouchPoint(Pillow);
            Check(!state.seated,"Earlier tap keeps the spare seat");
            yield return TouchPoint(Table);
            Check(state.brought && !state.guest,"Gift on the table");
            yield return Shot("08-place");
            yield return TouchPoint(Pillow);
            yield return TouchPoint(Table);
            yield return new WaitForSeconds(2.3f);
            Check(state.seated && state.guest && friends[Baagh].Visible && !state.HasGift,"Baagh joins tea");
            yield return Shot("09-together");
        }
        Save();
        yield return new WaitForSeconds(.3f);
        Debug.Log("MAYAPUR TEST "+(failed?"FAILED":"PASSED")+" checks="+checks);
        Application.Quit(failed?1:0);
    }
}