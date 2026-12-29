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
        yield return TouchPoint(PinAt((int)target));
        Check(mode==ViewMode.Play && Here==target,"Entered "+target);
    }

#if UNITY_STANDALONE_WIN
    // Repeatable, silent playtest footage. Only runs with -mayapurTest <folder>
    // and -filmLilies. The taps go through the live game, including travel and HUD.
    IEnumerator FilmLilies()
    {
        const int fps=30;
        Time.captureFramerate=fps;
        var end=new WaitForEndOfFrame();
        var frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        for(int n=0;n<fps*18;n++)
        {
            switch(n)
            {
                case 24: Tap(FlowerPoint(0));break;
                case 53: Tap(FlowerPoint(2));break;
                case 79: Tap(FlowerPoint(1));break;
                case 208: Tap(TeaInvite.center);break;
                case 243: Tap(ScreenAt(RainProps.Garland,132));break;
                case 284: Tap(mapButton.center);break;
                case 332: Tap(PinAt((int)Place.Lane));break;
                case 371: case 388: case 403: Tap(FlowerPoint(1));break;
            }
            yield return end;
            frame.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0,false);
            File.WriteAllBytes(Path.Combine(testDir,n.ToString("D4")+".jpg"),frame.EncodeToJPG(96));
            if(n==211)Check(ByGarland && state.lilies=="021","Film follows the mixed pattern to the garden");
        }
        Destroy(frame);
        Time.captureFramerate=0;
        Check(AtWater && state.lilies=="111" && Lilies.Family,"Movie ends on a triple flip");
        Debug.Log("MAYAPUR FILM "+(failed?"FAILED":"READY"));
        Application.Quit(failed?1:0);
    }
#endif

    // Compare all six poses at a common scale in the actual build. The camera
    // is only created when the player is explicitly launched with -tryStudio.
    void PhotographCast()
    {
        var group=Stage.Group("Turntable",transform);
        var cast=new[]{0,1,2,3,4,4};
        float[] x={-2.39f,-1.54f,-.61f,.55f,1.42f,2.35f};
        for(int i=0;i<cast.Length;i++)
        {
            var f=friends[cast[i]];
            var pose=Instantiate(i==5?f.body.GetChild(0):f.PortraitPose,group,false);
            pose.localPosition=new Vector3(x[i],0,0);
            pose.gameObject.SetActive(true);
            var eyes=pose.Find("Neck/Eyes");
            if(eyes)eyes.localScale=Vector3.one;
            var foot=Stage.Shadow(group,shade,1.04f,.58f);
            foot.localPosition+=pose.localPosition;
            var contact=Stage.Shadow(group,shade,.68f,.48f);
            contact.localPosition+=pose.localPosition;
        }
        group.position=new Vector3(-8800,0,0);
        var cam=Stage.Group("Lens",group).gameObject.AddComponent<Camera>();
        cam.enabled=false;
        cam.allowHDR=false;
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=Stage.Colour("FFF1D2");
        cam.orthographic=true;
        cam.orthographicSize=.93f;
        cam.transform.localRotation=Quaternion.Euler(16,0,0);
        cam.transform.localPosition=Vector3.up*.493f+cam.transform.localRotation*Vector3.back*4;
        cam.farClipPlane=7;
        var active=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(3168,960,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        cam.targetTexture=rt;
        cam.Render();
        RenderTexture.active=rt;
        var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(testDir,"Cast.png"),tex.EncodeToPNG());
        cam.targetTexture=null;
        RenderTexture.active=active;
        RenderTexture.ReleaseTemporary(rt);
        Destroy(tex);
        Destroy(group.gameObject);
    }

    IEnumerator StudioTest()
    {
        PhotographCast();
        Check(town.Miniatures && !town.Miniatures.activeSelf && tinyTown,"Overview is captured, street camera is clear");
        Check(Visitor.meshes.Count==15,"Separate front and back poses");
        for(int j=0;j<4;j++)
        {
            Check(friends[j].meshes.Count>=7,"Articulated "+Town.Names[j]);
            if(j!=0)yield return Travel((Place)j);
            yield return new WaitForSeconds(.42f);
            var eyes=friends[j].PortraitPose.Find("Neck/Eyes");
            if(eyes && eyes.localScale.y<.999f)yield return new WaitForSeconds(.2f);
            yield return Shot("Street"+j);
            yield return TouchPoint(mapButton.center);
            Check(mode==ViewMode.Map,"Map from "+Town.Names[j]);
            for(int i=0;i<6;i++)
            {
                Check(!Near(PinAt(i),ReturnPin,103),"Selectable pin "+i);
                for(int k=0;k<i;k++)Check(!Near(PinAt(i),PinAt(k),115),"Separated pins "+k+" and "+i);
            }
            yield return Shot("Plan"+j);
        }
        yield return TouchPoint(Destination(0));
        Check(InGarden,"Reach garden");
        yield return Shot("Garden");
        yield return TouchPoint(mapButton.center);
        yield return TouchPoint(Destination(1));
        yield return Shot("Nani");
        yield return TouchPoint(Door(SupperView.Kitchen));
        Check(AtNanis && town.Cutaway(SupperView.Kitchen),"Nani's doorway and kitchen");
        yield return Shot("Kitchen");
    }

    IEnumerator SmokeTest()
    {
        yield return new WaitForSeconds(.7f);
        var flags=System.Environment.GetCommandLineArgs();
#if UNITY_STANDALONE_WIN
        if(System.Array.IndexOf(flags,"-tryStudio")>=0)
        {
            yield return StudioTest();
            Debug.Log("MAYAPUR TEST "+(failed?"FAILED":"PASSED")+" checks="+checks);
            Application.Quit(failed?1:0);
            yield break;
        }
        if(System.Array.IndexOf(flags,"-filmLilies")>=0)
        {
            yield return FilmLilies();
            yield break;
        }
#endif
        if(System.Array.IndexOf(flags,"-resumeLilies")>=0 ||
            System.Array.IndexOf(flags,"-tryLilies")>=0 || System.Array.IndexOf(flags,"-tryGarden")>=0 || System.Array.IndexOf(flags,"-tryBoats")>=0 ||
            System.Array.IndexOf(flags,"-tryDinner")>=0 || System.Array.IndexOf(flags,"-tryReturn")>=0)
        {
            if(System.Array.IndexOf(flags,"-resumeLilies")>=0)yield return ResumeLilies();
            if(System.Array.IndexOf(flags,"-tryLilies")>=0)yield return TryLilies();
            if(System.Array.IndexOf(flags,"-tryBoats")>=0)yield return TryBoats();
            if(System.Array.IndexOf(flags,"-tryGarden")>=0)yield return TryGarden();
            if(System.Array.IndexOf(flags,"-tryDinner")>=0)yield return TryDinner();
            if(System.Array.IndexOf(flags,"-tryReturn")>=0)yield return TryReturn();
            Debug.Log("MAYAPUR TEST "+(failed?"FAILED":"PASSED")+" checks="+checks);
            Application.Quit(failed?1:0);
            yield break;
        }
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-resumeKitchen")>=0)
        {
            Check(AtNanis && Food.Together && kitchen.Sitting,"Reopen at supper with four guests");
            Check(Food.Count(SupperState.Item.Meal)==0 && Food.pans[SupperView.Kitchen]==SupperState.Heat.Off,
                "No extra meal after relaunch");
            yield return Shot("12-return");
            Debug.Log("MAYAPUR TEST "+(failed?"FAILED":"PASSED")+" checks="+checks);
            Application.Quit(failed?1:0);
            yield break;
        }
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkKitchen")>=0)
        {
            yield return KitchenTrip();
            Debug.Log("MAYAPUR TEST "+(failed?"FAILED":"PASSED")+" checks="+checks);
            Application.Quit(failed?1:0);
            yield break;
        }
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
            yield return TouchPoint(PinAt((int)Place.Forest));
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
        // The same projection, routing and movement used in play. Additional
        // substeps speed up long trips without skipping any collision checks.
        var f=Town.Woods;
        var legs=new[]{Town.Homes[1].center,Town.Homes[0].center,new Vector2(507,538),
            Town.Crossings[0],Town.Table+new Vector2(-101,55),
            f+new Vector2(-960,1508),f+new Vector2(-850,1180),f+new Vector2(-781,825),
            f+new Vector2(-1200,579),Town.Wheel+new Vector2(0,126),Town.Crossings[2],
            Town.Homes[2].center,Town.Starts[2],Town.Crossings[3],Town.Plan(983,824),
            Town.School,Town.StageDoor,Town.Plan(1390,371),Town.Crossings[1],Town.Starts[0]};
        int i=0;
        foreach(var leg in legs)
        {
            WalkTo(leg);
            Check(walking,"Found route to "+leg+" from "+state.feet);
            while(walking)
            {
                for(int j=0;j<14 && walking;j++)
                {
                    Advance(.023f);
                    if(!town.CanStand(state.feet)) {Check(false,"Clipped geometry "+state.feet);CancelWalk();break;}
                }
                yield return null;
            }
            yield return new WaitForSeconds(.7f);
            Check(Vector2.Distance(state.feet,leg)<5,"Walked to "+leg+" via "+Here+" at "+state.feet);
            int room=Town.Inside(leg);
            if(room>=0)Check(town.Cutaway(room),"Room "+room+" visible");
            if(Town.OnBridge(leg))Check(Visitor.root.position.y>20,"Raised bamboo deck");
            if(System.Array.IndexOf(Town.Crossings,leg)>=0)Check(Visitor.root.position.y>=9,"Canal deck supports the visitor");
            yield return Shot("walk-"+(++i).ToString("00"));
            if(i==10)
            {
                yield return TouchPoint(Project(Town.Wheel,244));
                Check(rideSpeed>10,"Mela wheel responds");
            }
        }
        Check(!town.CanStand(f+new Vector2(-746,1180)) && !town.CanStand(Town.Plan(457,828)),"Water and bank boundaries");
        yield return TouchPoint(Door(1));
        Check(town.Cutaway(1),"Tapped the lavender house");
        bool halfway=false;
        Tap(StairPoint(.45f));
        float until=clock+8;
        while(walking && clock<until)
        {
            if(Visitor.root.position.y>35 && Visitor.root.position.y<93 && !halfway)
            {
                halfway=true;yield return Shot("climb");
            }
            yield return null;
        }
        yield return WaitForTrip();
        Check(halfway && state.upstairs && town.UpperVisible && Visitor.root.position.y>130,"Continuous climb via steps at "+state.feet);
        yield return Shot("landing");
        WalkTo(Town.Homes[1].At(20,21));yield return WaitForTrip();
        Check(town.Upper && Vector2.Distance(state.feet,Town.Homes[1].At(20,21))<4,"Walk across upper room");
        yield return Shot("upstairs");
        Save();
        Check(Outing.Load(key).upstairs,"Storey saved");
        var upperPoint=state.feet;
        Zoom(1);yield return WaitForTrip();Zoom(-1);yield return WaitForTrip();
        Check(state.upstairs && town.UpperVisible && upperPoint==state.feet,"Upstairs survives zoom");
        yield return TouchPoint(StairPoint(.8f));
        Check(!town.Upper && !town.UpperVisible && Town.Inside(state.feet)==1 && Visitor.root.position.y<9,"Back downstairs at "+state.feet);
        // Walk up manually and reverse before the landing, without a tap target.
        for(int j=0;j<12;j++)Move(-Town.Homes[1].front*8);
        Check(!town.Upper && Visitor.root.position.y>45 && Visitor.root.position.y<100,"Manual half flight");
        for(int j=0;j<12;j++)Move(Town.Homes[1].front*8);
        Check(!town.Upper && Visitor.root.position.y<9,"Manual stair reversal");
        yield return WaitForTrip();
        yield return TouchPoint(Project(Town.Homes[1].door));
        Check(!town.Cutaway(1),"Left via doorstep");
        yield return TouchPoint(Project(new Vector2(751,1699)));
        Check(Vector2.Distance(state.feet,new(751,1699))<4,"Ground taps use the moving camera");
        yield return Travel(Place.Lane);
        Check(state.feet==Town.Starts[0],"A portrait works in the visitor's own district");
        // Turned projections retain the same world position.
        foreach(var pt in new[]{Town.Woods+new Vector2(-720,420),new Vector2(506,666),Town.Starts[2]})
        {
            WalkTo(pt);
            Check(walking,"Camera route "+pt);
            while(walking){for(int j=0;j<24 && walking;j++) Advance(.032f);yield return null;}
            yield return new WaitForSeconds(.93f);
            Check(Vector2.Distance(Unproject(Project(state.feet)),state.feet)<.5f,"Projection on rotated ground");
            if(pt==Town.Starts[2])Check(headingAngle<-12,"Side view of the art house");
            else if(pt.x<0)Check(tilt<25,"Passing under the canopy");
            else Check(tilt>40,"Lifting behind the round house");
            yield return Shot(pt.x<0?"behind-tree":pt.x<1000?"behind-house":"yard");
        }
        bool tookBridge=false;
        foreach(var stop in new[]{Town.Wheel+new Vector2(0,126),Town.Starts[0]})
        {
            WalkTo(stop);
            while(walking)
            {
                for(int j=0;j<18 && walking;j++)
                {
                    Advance(.025f);
                    foreach(var b in Town.Crossings)
                        if(Vector2.Distance(state.feet,b)<110)tookBridge=true;
                }
                yield return null;
            }
            Check(state.feet==stop,"Reached "+stop+" without the map");
        }
        Check(tookBridge,"Baagh to Sheela via the Mela uses the canal crossings");
        // Diagnostic overhead capture of the geometry with the UI map closed.
        yield return new WaitForEndOfFrame();
        view.orthographicSize=2650;
        view.transform.rotation=Quaternion.Euler(32.24f,0,0);
        view.transform.position=Town.XYZ(Town.Plan(836,470))+view.transform.rotation*Vector3.back*7100;
        view.farClipPlane=15900;
        var rt=RenderTexture.GetTemporary(1672,941,24);
        var prev=RenderTexture.active;
        view.targetTexture=rt;view.Render();RenderTexture.active=rt;
        Texture2D scan=new Texture2D(1672,941,TextureFormat.RGB24,false);
        scan.ReadPixels(new Rect(0,0,1672,941),0,0);
        File.WriteAllBytes(Path.Combine(testDir,"layout.png"),scan.EncodeToPNG());
        Destroy(scan);view.targetTexture=null;RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);
    }
}
