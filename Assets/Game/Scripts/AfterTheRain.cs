using System.Collections;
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
    [Header("Lane, forest, yard, tea, Little Town")]
    public Texture2D[] artwork;
    [Header("Sheela, Chiku, Baagh, Kumira, visitor, visitor facing camera")]
    public TextAsset[] figures;
    public Shader surface, footprint;
    public Camera view;

    const int Sheela=0, Chiku=1, Baagh=2, Kumira=3, Player=4;
    const string SaveKey="Mayapur.Rain.1";
    const float WalkSpeed=330;
    readonly SimpleTouchControls input=new SimpleTouchControls { UseSceneHud=true };
    readonly FriendModel[] friends=new FriendModel[5];
    readonly Texture2D[] faces=new Texture2D[5];
    UniversalRenderPipelineAsset pipeline;
    float previousScale;
    int previousSamples;
    Outing state;
    Place Here => state.place;
    FriendModel Visitor => friends[Player];
    string key=SaveKey, testDir;
    bool testing, settings;
    // The overview is a destination picker. No velocity, tap target or path exists on it.
    Vector2 MapPosition => Paths.Pins[(int)Here]+new Vector2(100,59);
    ViewMode mode;
    Vector2 goal, walk;
    bool walking, dirty;
    System.Action arrival;
    float settle, clock, mapWeight, lift, seatTime, guestTime;
    Material paint, shade, plate;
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
            if(System.Array.IndexOf(args,"-resumeRain")<0) PlayerPrefs.DeleteKey(key);
        }
        state=Outing.Load(key);
        view.orthographic=true;
        view.transform.rotation=Stage.Angle;
        view.transform.position=Stage.Angle*Vector3.back*3400;
        view.nearClipPlane=1;
        view.farClipPlane=7000;
        view.clearFlags=CameraClearFlags.SolidColor;
        view.backgroundColor=Stage.Colour("27433C");
        view.allowHDR=false;
        view.allowMSAA=true;
        pipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if(pipeline)
        {
            previousScale=pipeline.renderScale;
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
        plate=new Material(surface);
        plate.SetFloat("_Kind",2);
        var backdrop=Stage.Solid(PrimitiveType.Quad,transform,Stage.Angle*Vector3.forward*1900,new(Stage.W,Stage.H,1),plate);
        backdrop.localRotation=Stage.Angle;
        backdrop.name="Illustrated background";
        clouds=gameObject.AddComponent<CloudCurtain>();
        for(int n=0;n<friends.Length;n++)
        {
            friends[n]=new FriendModel(transform,figures[n],paint,shade,n,n==Player?figures[5]:null);
        }
        props=new RainProps(transform,surface,shade);
        speaker=gameObject.AddComponent<AudioSource>();
        speaker.playOnAwake=false;
        drop=MakeSound("Water",460,980,.16f,.05f);
        knock=MakeSound("Clay",538,300,.135f,.12f);
        swish=MakeSound("Rustle",188,90,.32f,.65f);
        Enter(Here,true);
        LayoutCamera();
    }

    IEnumerator Start()
    {
        // Use the same shaded pose on the map. Keep a copy after the camera
        // retires, including on mobile devices that reclaim render targets.
        for(int i=0;i<friends.Length;i++) CaptureFace(i);
        yield return null;
        if(testing) yield return SmokeTest();
    }

    void CaptureFace(int i)
    {
        var origin=new Vector3(-5000+i*4,0,0);
        var pose=Instantiate(friends[i].PortraitPose,origin,Quaternion.identity);
        pose.gameObject.SetActive(true);
        var go=new GameObject("Portrait "+i);
        var cam=go.AddComponent<Camera>();
        cam.orthographic=true;
        cam.orthographicSize=i==Baagh?.54f:.446f;
        cam.nearClipPlane=.01f;
        cam.farClipPlane=4;
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.allowHDR=false;
        cam.backgroundColor=Stage.Colour(new[]{"FFE7B1","E6F6BD","FFE3D6","C6F4EA","FFDB76"}[i]);
        cam.transform.rotation=Stage.Angle;
        cam.transform.position=origin+Vector3.up*(i==Chiku?.50f:.64f)+Stage.Angle*Vector3.back*2;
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

    void LayoutCamera()
    {
        view.orthographicSize=Screen.height/(2*Scale);
    }

    void Enter(Place destination,bool restore=false)
    {
        bool keep=(restore && state.positioned) || (!restore && destination==Here);
        CancelWalk();
        state.place=destination;
        if(!keep) state.feet=Paths.Starts[(int)Here];
        state.feet=Paths.Ground(Here,state.feet);
        state.positioned=true;
        plate.mainTexture=artwork[(int)Here];
        foreach(var f in friends) f.Hide();
        if(Here==Place.Lane)
        {
            friends[Baagh].Place(new(608,709),79);
            friends[Chiku].Place(new(706,723),79);
            friends[Sheela].Place(new(802,731),79);
            friends[Kumira].Place(new(907,744),79);
        }
        if(Here==Place.Forest) friends[Chiku].Place(new(1199,507),150);
        if(Here==Place.Yard) friends[Baagh].Place(new(699,729),261);
        if(Here==Place.Garden)
        {
            friends[Kumira].Place(new(1079,722),193);
            if(state.guest) friends[Baagh].Place(new(609,681),179);
        }
        seatTime=guestTime=0;
        props.Show(Here,state);
        Visitor.Place(state.feet,Size());
        Visitor.LookAt(Here==Place.Forest ? new(865,332) : new Vector2(850,575));
        hintUntil=clock+7;
        messageTime=0;
        Save();
    }

    float Size() => Here switch {
        Place.Lane => 82, Place.Forest => Mathf.Lerp(157,209,Mathf.InverseLerp(435,870,state.feet.y)),
        Place.Yard => 254, _ => 185
    };

    void Update()
    {
        if(!testing)
        {
            input.AllowDrag=mode==ViewMode.Play;
            input.ReadInput();
            var kb=Keyboard.current;
            var direction=input.Move;
            if(kb!=null)
            {
                if(kb.wKey.isPressed||kb.upArrowKey.isPressed) direction.y+=1;
                if(kb.sKey.isPressed||kb.downArrowKey.isPressed) direction.y-=1;
                if(kb.dKey.isPressed||kb.rightArrowKey.isPressed) direction.x+=1;
                if(kb.aKey.isPressed||kb.leftArrowKey.isPressed) direction.x-=1;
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
        Tick(Mathf.Min(.05f,Time.unscaledDeltaTime));
    }

    void Tick(float dt)
    {
        LayoutCamera();
        float smooth=state.lessMotion ? 10000 : 3.35f;
        mapWeight=Mathf.MoveTowards(mapWeight,mode==ViewMode.Play?0:1,dt*smooth);
        lift=Mathf.MoveTowards(lift,mode==ViewMode.Clouds?1:0,dt*smooth*.75f);
        clouds.Cover=Mathf.SmoothStep(0,1,lift);
        clock+=dt;
        if(mode!=ViewMode.Clouds)
        {
            if(mode==ViewMode.Play && walking) Advance(dt);
            if(dirty && (settle-=dt)<=0) Save();
        }
        if(mode==ViewMode.Play)
        {
            messageTime-=dt;
            if(Here==Place.Lane) props.Float(state.lessMotion?0:clock,dt);
            if(Here==Place.Yard) props.Brush(state.lessMotion?0:clock,Mathf.Sin(burstTime*12)*burstTime,friends[Baagh]);
            if(Here==Place.Garden) TeaAnimation(dt);
            for(int n=0;n<friends.Length;n++)
                friends[n].Animate(state.lessMotion ? 0:clock,dt,n==Player && !state.lessMotion?walk:Vector2.zero);
            if(walk.sqrMagnitude>0 && state.lessMotion) Visitor.LookAt(state.feet+walk);
        }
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
        walking=false;
        walk=Vector2.zero;
        arrival=null;
    }

    void Drive(Vector2 d)
    {
        if(mode!=ViewMode.Play || d.sqrMagnitude<.01f)
        {
            if(!walking) walk=Vector2.zero;
            return;
        }
        CancelWalk();
        Move(Vector2.ClampMagnitude(d,1)*WalkSpeed*Mathf.Min(.05f,Time.unscaledDeltaTime));
    }

    void Move(Vector2 change)
    {
        var p=Paths.Ground(Here,state.feet+change);
        var delta=p-state.feet;
        walk=delta.sqrMagnitude>.0001f ? delta.normalized : Vector2.zero;
        state.feet=p;
        Visitor.Place(p,Size());
        dirty=true;
        settle=.4f;
    }

    void WalkTo(Vector2 p,System.Action action=null)
    {
        if(mode!=ViewMode.Play) return;
        goal=Paths.Ground(Here,p);
        arrival=action;
        walking=true;
    }

    void Advance(float dt)
    {
        var p=state.feet;
        var next=Paths.Walk(Here,p,goal,dt*WalkSpeed);
        Move(next-p);
        if(Vector2.Distance(goal,next)>3) return;
        var action=arrival;
        CancelWalk();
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
        foreach(var tex in faces) if(tex!=null) Destroy(tex);
        if(pipeline) {pipeline.renderScale=previousScale;pipeline.msaaSampleCount=previousSamples;}
        props?.Dispose();
        foreach(var resource in new Object[]{plate,paint,shade,swish,drop,knock}) Destroy(resource);
    }
}