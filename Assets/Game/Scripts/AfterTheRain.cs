using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// Main loop. See Activities for story interactions, Journal for screen drawing,
// and Outing for saved state. Content order matches the Place enum.
public sealed partial class AfterTheRain : MonoBehaviour
{
    [Header("3D Mayapur and the illustrated overview")]
    public TextAsset scenery;
    public Texture2D townMap,woodland;
    [Header("Sheela, Chiku, Baagh, Kumira, visitor, visitor facing camera")]
    public TextAsset[] figures;
    public Shader surface, footprint;
    public Camera view;

    const int Sheela=0, Chiku=1, Baagh=2, Kumira=3, Player=4;
    const string SaveKey="Mayapur.Town.1";
    const float WalkSpeed=358;
    Town town;
    SupperView kitchen;
    SupperState Food => state.supper;
    readonly Queue<Vector2> route=new();
    FriendModel guest;
    float previousDistance;
    int previousCascades;
    readonly SimpleTouchControls input=new SimpleTouchControls { UseSceneHud=true };
    readonly FriendModel[] friends=new FriendModel[5];
    readonly Texture2D[] faces=new Texture2D[8];
    UniversalRenderPipelineAsset pipeline;
    float previousScale;
    int previousSamples;
    Outing state;
    Place Here => state.place;
    FriendModel Visitor => friends[Player];
    string key=SaveKey, testDir;
    bool testing, settings;
    // The overview is a destination picker. No velocity, tap target or path exists on it.
    Vector2 MapPosition => Town.Map(state.feet);
    // Keep both portraits tappable if the visitor stops on a friend's marker.
    ViewMode mode;
    Vector2 goal, walk;
    bool walking, dirty;
    System.Action arrival;
    float ride, rideSpeed;
    float settle, clock, mapWeight, lift, seatTime, guestTime;
    Material paint, shade;
    CloudCurtain clouds;
    RainProps props;
    AudioSource speaker;
    AudioClip drop, knock, swish;
    float Scale => Mathf.Min(Screen.width/Stage.W,Screen.height/Stage.H);
    Vector2 Margin => new Vector2(Screen.width-Scale*Stage.W, Screen.height-Scale*Stage.H)*.5f;

    void OnEnable() => EnhancedTouchSupport.Enable();
    void OnDisable() { input.Clear(); EnhancedTouchSupport.Disable(); }

    void Awake()
    {
        Application.targetFrameRate=60;
        Screen.sleepTimeout=SleepTimeout.NeverSleep;
        string[] args=System.Environment.GetCommandLineArgs();
        int i=System.Array.IndexOf(args,"-mayapurTest");
        if(i>=0 && i+1<args.Length)
        {
            testing=true;
            Application.runInBackground=true;
            key=SaveKey+".automated";
            testDir=args[i+1];
            Directory.CreateDirectory(testDir);
            if(System.Array.IndexOf(args,"-resumeRain")<0 && System.Array.IndexOf(args,"-resumeKitchen")<0 &&
                System.Array.IndexOf(args,"-resumeLilies")<0)PlayerPrefs.DeleteKey(key);
        }
        state=Outing.Load(key);
        view.orthographic=true;
        view.transform.rotation=Stage.Angle;
        view.transform.position=Stage.Angle*Vector3.back*3400;
        view.nearClipPlane=1;
        view.farClipPlane=8200;
        view.clearFlags=CameraClearFlags.SolidColor;
        view.backgroundColor=Stage.Colour("73C8CE");
        view.allowHDR=false;
        view.allowMSAA=true;
        pipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if(pipeline)
        {
            previousScale=pipeline.renderScale;
            previousDistance=pipeline.shadowDistance;
            previousCascades=pipeline.shadowCascadeCount;
            pipeline.shadowDistance=6600;
            pipeline.shadowCascadeCount=1;
            previousSamples=pipeline.msaaSampleCount;
            pipeline.renderScale=Application.isMobilePlatform?1:1.25f;
#if UNITY_ANDROID && !UNITY_EDITOR
            // The Android swapchain is single-sample. Changing to 4x at runtime
            // breaks native render passes on devices that keep the original target.
            view.allowMSAA=false;
            pipeline.msaaSampleCount=1;
#else
            pipeline.msaaSampleCount=4;
#endif
        }
        view.useOcclusionCulling=false;
        paint=new Material(surface);
        shade=new Material(footprint);
        var sun=Stage.Group("Afternoon light",transform).gameObject.AddComponent<Light>();
        sun.type=LightType.Directional;
        sun.transform.rotation=Quaternion.LookRotation(new Vector3(.52f,-.85f,.39f));
#if UNITY_ANDROID && !UNITY_EDITOR
        // Avoid stair-stepping across tiny faces on low-resolution mobile shadow maps.
        // The vertex bake, street light mask and foot shadows still apply.
        sun.shadows=LightShadows.None;
#else
        sun.shadows=LightShadows.Soft;
#endif
        sun.shadowBias=.45f;
        sun.shadowNormalBias=.3f;
        town=new Town(transform,scenery,paint,shade,woodland);
        clouds=gameObject.AddComponent<CloudCurtain>();
        for(int n=0;n<friends.Length;n++)
        {
            friends[n]=new FriendModel(transform,figures[n],paint,shade,n,n==Player?figures[5]:null);
        }
        guest=new FriendModel(transform,figures[Baagh],paint,shade,Baagh);
        props=new RainProps(transform,surface,shade);
        kitchen=new SupperView(transform,town,friends[Chiku]);
        speaker=gameObject.AddComponent<AudioSource>();
        speaker.playOnAwake=false;
        drop=MakeSound("Water",460,980,.16f,.05f);
        knock=MakeSound("Clay",538,300,.135f,.12f);
        swish=MakeSound("Rustle",188,90,.32f,.65f);
        Enter(Here,true);
    }

    IEnumerator Start()
    {
        // Use the same shaded pose on the map. Keep a copy after the camera
        // retires, including on mobile devices that reclaim render targets.
        for(int i=0;i<faces.Length;i++) CaptureFace(i);
        PhotographTown();
        yield return null;
        if(testing) yield return SmokeTest();
    }

    void CaptureFace(int i)
    {
        var origin=new Vector3(-5000+i*4,0,0);
        bool local=i>=friends.Length;
        var pose=Instantiate(local?kitchen.Portrait(i-friends.Length):friends[i].PortraitPose,origin,Quaternion.identity);
        if(local)pose.localScale=Vector3.one/82;
        pose.gameObject.SetActive(true);
        var go=new GameObject("Portrait "+i);
        var cam=go.AddComponent<Camera>();
        cam.orthographic=true;
        cam.orthographicSize=local?.461f:new[]{.393f,.304f,.448f,.395f,.344f}[i];
        cam.nearClipPlane=.01f;
        cam.farClipPlane=4;
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.allowHDR=false;
        cam.backgroundColor=Stage.Colour(new[]{"FFE7B1","E6F6BD","FFE3D6","C6F4EA","FFDB76","FFF0CD","FFDDD3","FFE6C6"}[i]);
        cam.transform.rotation=local ? Quaternion.Euler(24,0,0) : Quaternion.Euler(16,0,0);
        float focus=local?.738f:new[]{.649f,.525f,.642f,.639f,.631f}[i];
        cam.transform.position=origin+new Vector3(i==3?-.045f:0,focus,0)+cam.transform.rotation*Vector3.back*2;
        cam.enabled=false;
        var previous=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(320,320,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        cam.targetTexture=rt;
        cam.Render();
        RenderTexture.active=rt;
        var image=faces[i]=new Texture2D(320,320,TextureFormat.RGB24,true);
        image.ReadPixels(new Rect(0,0,320,320),0,0,false);
        image.Apply(true,true);
        image.wrapMode=TextureWrapMode.Clamp;
        cam.targetTexture=null;
        RenderTexture.active=previous;
        RenderTexture.ReleaseTemporary(rt);
        Destroy(go);
        Destroy(pose.gameObject);
    }

    void Enter(Place destination,bool restore=false,Vector2? stop=null)
    {
        // A friend's portrait always takes you to their meeting place, even
        // when you are somewhere else in the same district. Closing the map
        // without choosing a destination does not call Enter.
        bool keep=restore && state.positioned && state.townPlan==2;
        state.townPlan=2;
        state.upstairs=keep && state.upstairs && Town.Inside(state.feet)==1;
        town.Upper=state.upstairs;
        CancelWalk();
        Race.Reset();
        ResetLilies();
        raceView=0;
        props.Float(state.lessMotion?0:clock,0);
        if(!keep)state.feet=stop??Town.Starts[(int)destination];
        state.feet=town.paths.Snap(state.feet);
        state.place=Town.NearPlace(state.feet);
        state.positioned=true;
        for(int i=0;i<4;i++)friends[i].Place(Town.Neighbours[i],78);
        if(state.guest)guest.Place(Town.Tea(BaaghAtTea),78);else guest.Hide();
        seatTime=guestTime=0;
        props.Show(state);
        PlaceVisitor(state.feet);
        Visitor.LookAt(Town.Neighbours[(int)Here]);
        hintUntil=clock+7;
        messageTime=0;
        town.Reveal(state.feet);
        kitchen.Sync(Food,state.feet);
        Follow(0,true);
        Save();
    }

    void Update()
    {
        if(!testing)
        {
            input.AllowDrag=Free;
            input.ReadInput();
            var kb=Keyboard.current;
            var direction=input.Move;
            if(kb!=null)
            {
                if(kb.wKey.isPressed||kb.upArrowKey.isPressed) direction.y+=1;
                if(kb.sKey.isPressed||kb.downArrowKey.isPressed) direction.y-=1;
                if(kb.dKey.isPressed||kb.rightArrowKey.isPressed) direction.x+=1;
                if(kb.aKey.isPressed||kb.leftArrowKey.isPressed) direction.x-=1;
                if(Free && kb.eKey.wasPressedThisFrame) TrySupper(null);
                if(kb.escapeKey.wasPressedThisFrame) Back();
                if(kb.mKey.wasPressedThisFrame) ChangeMode(mode==ViewMode.Map ? ViewMode.Play : ViewMode.Map);
            }
            if(input.ZoomStep!=0) Zoom(input.ZoomStep);
            if(input.TappedWorld)
            {
                Vector2 raw=input.TapPosition;
                Tap((new Vector2(raw.x,Screen.height-raw.y)-Margin)/Scale);
            }
            Drive(new Vector2(direction.x,-direction.y));
        }
        Tick(testing && Time.captureFramerate>0 ? Time.captureDeltaTime : Mathf.Min(.05f,Time.unscaledDeltaTime));
    }

    void Tick(float dt)
    {
        float speed=state.lessMotion?10000:1.095f;
        mapWeight=Mathf.MoveTowards(mapWeight,mode==ViewMode.Play?0:1,dt*speed);
        lift=Mathf.MoveTowards(lift,mode==ViewMode.Clouds && mapWeight>=.94f?1:0,dt*speed*1.45f);
        float mist=state.lessMotion ? 0:Mathf.Pow(Mathf.Sin(Mathf.PI*mapWeight),4);
        clouds.Cover=Mathf.Max(mist,Mathf.SmoothStep(0,1,lift));
        clock+=dt;
        if(Free && walking) Advance(dt);
        if(dirty && (settle-=dt)<=0) Save();
        if(Free)
        {
            messageTime-=dt;
            if(platesToPlace>0 && !walking && (plateDelay-=dt)<=0)ServeNext();
            waterShow=Mathf.Max(0,waterShow-dt);
            cheering=Mathf.Max(0,cheering-dt);
            if(Food.Tick(dt))
            {
                kitchen.Sync(Food,state.feet);
                if(InGarden || AtNanis)
                {
                    messageTime=0;
                    hintUntil=clock+5;
                }
                Save();
            }
            kitchen.Animate(Food,state.lessMotion?0:clock,dt,state.lessMotion);
            rideSpeed=Mathf.MoveTowards(rideSpeed,4,dt*7);
            if(!state.lessMotion)ride+=rideSpeed*dt;
            town.TurnWheel(ride);
            RaceTick(dt);
            LilyTick(dt);
            props.Float(state.lessMotion?0:clock,dt);
            props.Brush(state.lessMotion?0:clock,Here==Place.Yard?Mathf.Sin(burstTime*12)*burstTime:0,friends[Baagh]);
            TeaAnimation(dt);
            for(int n=0;n<friends.Length;n++)
                friends[n].Animate(state.lessMotion ? 0:clock,dt,n==Player && !state.lessMotion?walk:Vector2.zero);
            guest.Animate(state.lessMotion?0:clock,dt,Vector2.zero);
            if(walk.sqrMagnitude>0 && state.lessMotion) Visitor.LookAt(state.feet+walk);
        }
        Follow(dt);
        TickEffects(dt);
    }

    void ChangeMode(ViewMode target)
    {
        if(target==mode) return;
        hintUntil=clock+7;
        burstTime=rippleTime=messageTime=0;
        CancelWalk();
        input.CancelWorldGesture();
        settings=false;
        bagOpen=false;
        mode=target;
        Sound(swish);
    }

    void Back()
    {
        if(settings) settings=false;
        else if(mode==ViewMode.Clouds) ChangeMode(ViewMode.Map);
        else ChangeMode(mode==ViewMode.Play?ViewMode.Map:ViewMode.Play);
    }
    void Zoom(int step)
    {
        if(settings){settings=false;return;}
        ChangeMode((ViewMode)Mathf.Clamp((int)mode+step,0,2));
    }

    void CancelWalk()
    {
        platesToPlace=0;
        gardenQueue.Clear();
        activePlot=-1;
        EndRoute();
    }

    void EndRoute()
    {
        route.Clear();
        walking=false;
        walk=Vector2.zero;
        arrival=null;
    }

    void Drive(Vector2 d)
    {
        if(!Free || d.sqrMagnitude<.01f)
        {
            if(!walking) walk=Vector2.zero;
            return;
        }
        CancelWalk();
        Vector3 heading=Quaternion.Euler(0,headingAngle,0)*Town.XYZ(Vector2.ClampMagnitude(d,1));
        Move(new Vector2(heading.x,-heading.z)*WalkSpeed*Mathf.Min(.05f,Time.unscaledDeltaTime));
    }

    void Move(Vector2 change)
    {
        if(Town.Inside(state.feet)==1)
        {
            var home=Town.Homes[1];
            Vector2 q=home.Local(state.feet);
            float direction=Vector2.Dot(change,home.front);
            // Let the stick follow the diagonal flight, even when pushed
            // nearly straight up or down. Side movement still works on landings.
            if(q.x< -109 && Mathf.Abs(direction)>.5f*change.magnitude &&
                (Town.OnStair(state.feet) || (town.Upper ? direction>0 : direction<0)))
                change=home.front*(Mathf.Sign(direction)*change.magnitude);
        }
        var p=town.paths.Slide(state.feet,change);
        SetFeet(p);
    }

    void PlaceVisitor(Vector2 p)
    {
        int oldRoom=Town.Inside(Visitor.Feet);
        bool wasUp=town.Upper;
        town.UpdateFloor(p);
        state.upstairs=town.Upper;
        Visitor.Place(p,78);
        Visitor.root.position=Town.XYZ(p,town.FloorHeight(p));
        if(oldRoom!=Town.Inside(p) || wasUp!=town.Upper)
        {
            hintUntil=clock+6;
            messageTime=0;
        }
    }

    void SetFeet(Vector2 p)
    {
        var delta=p-state.feet;
        walk=delta.sqrMagnitude>.0001f ? delta.normalized : Vector2.zero;
        state.feet=p;
        Place current=Town.NearPlace(p);
        if(Here!=current)
        {
            state.place=current;
            hintUntil=clock+6;
            messageTime=0;
        }
        PlaceVisitor(p);
        town.Reveal(p);
        kitchen.Reveal(Food,p);
        dirty=true;
        settle=.4f;
    }

    void WalkTo(Vector2 p,System.Action action=null)
    {
        if(!Free) return;
        CancelWalk();
        StartRoute(p,action);
    }

    void StartRoute(Vector2 p,System.Action action)
    {
        goal=town.paths.Snap(p);
        if(!town.paths.Route(state.feet,goal,route))return;
        arrival=action;
        walking=true;
    }

    void Advance(float dt)
    {
        Vector2 target=route.Peek();
        SetFeet(Vector2.MoveTowards(state.feet,target,dt*WalkSpeed));
        if(state.feet!=target)return;
        route.Dequeue();
        if(route.Count>0)return;
        var action=arrival;
        EndRoute();
        action?.Invoke();
    }

    void Save()
    {
        if(state==null) return;
        PlayerPrefs.SetString(key,JsonUtility.ToJson(state));
        PlayerPrefs.Save();
        dirty=false;
    }
    void OnApplicationPause(bool paused) { if(paused){input.Clear();Save();} }
    void OnApplicationFocus(bool active) { if(!active){input.Clear();Save();} }
    void OnApplicationQuit()=>Save();

    // Short physical sound effects. No soundtrack or recorded speech is embedded.
    AudioClip MakeSound(string title,float a,float b,float seconds,float noise)
    {
        const int rate=24000;
        var frames=new float[(int)(rate*seconds)];
        float phase=0;
        var rng=new System.Random(73);
        for(int i=0;i<frames.Length;i++)
        {
            float t=i/(float)frames.Length;
            phase+=Mathf.Lerp(a,b,t)*Mathf.PI*2/rate;
            frames[i]=(Mathf.Sin(phase)*(1-noise)+noise*((float)rng.NextDouble()*2-1))*
                Mathf.Min(1,t*40)*Mathf.Pow(1-t,3)*.23f;
        }
        var clip=AudioClip.Create(title,frames.Length,1,rate,false);
        clip.SetData(frames,0);
        return clip;
    }
    void Sound(AudioClip clip) { if(!state.quiet) speaker.PlayOneShot(clip); }

    void OnDestroy()
    {
        input.Dispose();
        foreach(var f in friends) if(f!=null) foreach(var m in f.meshes) Destroy(m);
        if(tinyTown)Destroy(tinyTown);
        if(mapShade)Destroy(mapShade);
        town?.Dispose();
        if(guest!=null)foreach(var m in guest.meshes) Destroy(m);
        foreach(var tex in faces) if(tex!=null) Destroy(tex);
        if(pipeline) {pipeline.renderScale=previousScale;pipeline.msaaSampleCount=previousSamples;
            pipeline.shadowDistance=previousDistance;pipeline.shadowCascadeCount=previousCascades;}
        props?.Dispose();
        foreach(var resource in new Object[]{paint,shade,swish,drop,knock}) Destroy(resource);
    }
}
