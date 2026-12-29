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
        yield return WaitForTrip();
        Check(!walking,"Arrived "+p+" at "+state.feet);
    }

    IEnumerator WaitForTrip()
    {
        float start=Time.realtimeSinceStartup;
        while((walking || mapWeight!=(mode==ViewMode.Play?0:1) || lift!=(mode==ViewMode.Clouds?1:0))
            && Time.realtimeSinceStartup-start<18)yield return null;
        yield return new WaitForSeconds(.35f);
    }

    IEnumerator Travel(Place target)
    {
        if(mode==ViewMode.Play) yield return TouchPoint(mapButton.center);
        yield return TouchPoint(Town.Pins[(int)target]);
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
            yield return TouchPoint(Motif(1));
            Check(state.pattern==1 && !state.printed && state.servedPattern==0,"New pattern keeps gifted pot");
            yield return Travel(Place.Yard);
            yield return TouchPoint(Project(Bowl(2),7));
            yield return TouchPoint(Project(Pot,39));
            yield return Travel(Place.Garden);
            yield return TouchPoint(Project(Table,51));
            Check(state.guest && state.servedPaint==2 && state.servedPattern==1,"Second gift preserves the invitation");
            yield return Travel(Place.Lane);
            yield return TouchPoint(Boat(2));
            Check(state.boatsSailed>1,"Free play still works after tea");
            yield return Shot("11-return");
        }
        else
        {
            Check(town.MeshCount>=40 && GetComponentsInChildren<MeshRenderer>().Length>65,"3D streets and visible props loaded");
            yield return Shot("01-lane");
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-walkTown")>=0)
            {
                yield return WalkTown();
                Debug.Log("MAYAPUR TEST "+(failed?"FAILED":"PASSED")+" checks="+checks);
                Application.Quit(failed?1:0);
                yield break;
            }
            var origin=state.feet;
            WalkTo(new(387,690),()=>failed=true);
            Drive(Vector2.right);
            Check(!walking && state.feet.x>origin.x,"Dragging cancels a pending action");
            yield return TouchPoint(Boat(1));
            Check(state.boatsSailed==1,"Sailed a paper boat");
            yield return Shot("02-race");
            Zoom(1);
            while(mapWeight<.4f)yield return null;
            Check(view.orthographicSize>Screen.height/(2*Scale),"Physical camera backs out before the overview");
            yield return Shot("02-zoom");
            Zoom(-1);
            yield return WaitForTrip();
            Check(Free && !walking,"Mid-zoom reversal");
            Tap(mapButton.center);
            while(mapWeight<.485f) yield return null;
            yield return Shot("02-cloud-edge");
            while(mapWeight<.667f) yield return null;
            yield return Shot("02-above");
            yield return WaitForTrip();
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
            yield return WaitForTrip();
            yield return TouchPoint(Town.Pins[(int)Place.Forest]);
            Check(mode==ViewMode.Play && Here==Place.Forest && !walking,"Portrait jumps directly to the chosen location");
            Enter(Place.Lane);
            Zoom(1);
            yield return WaitForTrip();
            yield return TouchPoint(extraButton.center);
            Check(mode==ViewMode.Clouds,"Above clouds");
            yield return Shot("04-menu");
            Tap(settingsButton.center);
            Tap(soundButton.center);Tap(motionButton.center);
            Check(state.lessMotion && state.quiet,"Settings work");
            Tap(soundButton.center);Tap(motionButton.center);
            Tap(new(825,630));Tap(continueButton.center);
            yield return WaitForTrip();
            Check(mode==ViewMode.Map && !settings,"Continue");
            yield return Travel(Place.Yard);
            yield return TouchPoint(Project(Pot,39));
            Check(!state.printed && !state.brought,"Cannot stamp an empty pot");
            yield return Travel(Place.Forest);
            yield return Shot("05-bridge");
            for(int n=0;n<3;n++)
            {
                var m=Motif(n);
                Check(m.x>0 && m.x<Stage.W && m.y>32 && m.y<Stage.H,"Visible forest choice "+m);
            }
            yield return TouchPoint(Motif(2));
            Check(state.pattern==2,"Found fireflies");
            yield return TouchPoint(Motif(0));
            Check(state.pattern==0,"Changed choice to leaf");
            yield return Travel(Place.Yard);
            yield return Shot("06-paints");
            yield return TouchPoint(Project(Bowl(1),7));
            yield return TouchPoint(Project(Pot,39));
            Check(state.paint==1 && state.printed && state.HasGift,"Printed blue leaf pot");
            yield return Shot("07-printed");
            yield return Travel(Place.Garden);
            yield return TouchPoint(Project(Pillow,8));
            Check(!state.seated,"Earlier tap keeps the spare seat");
            yield return TouchPoint(Project(Table,51));
            Check(state.brought && !state.guest,"Gift on the table");
            yield return Shot("08-place");
            yield return TouchPoint(Project(Pillow,8));
            yield return TouchPoint(Project(Table,51));
            yield return new WaitForSeconds(2.3f);
            Check(state.seated && state.guest && guest.Visible && !state.HasGift,"Baagh joins tea");
            yield return Shot("09-together");
        }
        Save();
        yield return new WaitForSeconds(.3f);
        Debug.Log("MAYAPUR TEST "+(failed?"FAILED":"PASSED")+" checks="+checks);
        Application.Quit(failed?1:0);
    }

    IEnumerator WalkTown()
    {
        var legs=new[]{Town.Homes[1].center,Town.Homes[0].center,new Vector2(507,538),
            new Vector2(-960,1508),new Vector2(-850,1180),new Vector2(-781,825),
            new Vector2(-1200,579),new Vector2(-954,1544),new Vector2(-576,2118),
            new Vector2(-911,2525),Town.Homes[2].center,new Vector2(626,3388),
            new Vector2(1063,3818),Town.Starts[0]};
        int i=0;
        foreach(var leg in legs)
        {
            WalkTo(leg);
            Check(walking,"Found route to "+leg);
            while(walking)
            {
                if(!town.CanStand(state.feet)) {Check(false,"Clipped geometry "+state.feet);CancelWalk();break;}
                for(int j=0;j<3 && walking;j++)Advance(.039f);
                yield return null;
            }
            yield return new WaitForSeconds(.62f);
            Check(Vector2.Distance(state.feet,leg)<4,"Walked to "+leg+" via "+Here);
            int room=Town.Inside(leg);
            if(room>=0)Check(town.Cutaway(room),"Room "+room+" visible");
            if(Town.OnBridge(leg))Check(Visitor.root.position.y>20,"Raised bamboo deck");
            yield return Shot("walk-"+(++i).ToString("00"));
        }
        Check(!town.CanStand(new(-746,1180)) && !town.CanStand(new(457,3727)),"Water and bank boundaries");
        yield return TouchPoint(Door(1));
        Check(town.Cutaway(1),"Tapped the lavender house");
        yield return TouchPoint(Project(Town.Homes[1].door));
        Check(!town.Cutaway(1),"Left via doorstep");
        yield return TouchPoint(Project(new Vector2(751,1699)));
        Check(Vector2.Distance(state.feet,new(751,1699))<4,"Ground taps use the moving camera");
        yield return Travel(Place.Lane);
        Check(state.feet==Town.Starts[0],"A portrait works in the visitor's own district");
    }
}
