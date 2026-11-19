using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class HouseVisit : MonoBehaviour
{
    public enum Moment { Arrival, AtDoor, Demonstration, YourTurn, Hopping, Celebration, FreePlay }
    public Moment CurrentMoment { get; private set; }
    public VisitActor visitor, sheela;
    public Camera sceneCamera;
    public BoxCollider doorTap;
    public Transform doorLeft, doorRight, doorCue, pebble;
    public Transform arrival, porch, doorway, boardStart, sheelaSide, visitorSide;
    public ChalkSquare[] squares;
    public VisitSound sound;
    public Text caption, progress;
    public RectTransform safeArea, replay;
    public GameObject celebration;
    public Vector3 arrivalFocus, courtFocus;
    public float arrivalSize = 3.25f, courtSize = 2.22f;

    // Each little game has its own pebble and a path around it.
    static readonly int[][] Patterns = { new[]{2}, new[]{1,3}, new[]{1,3,6} };
    static readonly int[] Pebbles = {1,2,4};
    int round, nextHop;
    bool courtView;
    Coroutine freeWalk;
    Vector3 cueHome;
    float cameraBlend, hintEnd;
    int lastTouchFrame = -5;
    Vector2 lastTouchPoint;
    Rect lastSafeArea;
    int lastWidth, lastHeight;
    const string FirstPrompt = "Tap the golden door to knock";

    void Start()
    {
        cueHome = doorCue.localPosition;
        UpdateSafeArea();
        StartVisit();
    }

    void StartVisit()
    {
        StopAllCoroutines();
        freeWalk = null;
        CurrentMoment = Moment.Arrival;
        courtView = false;
        cameraBlend = 0f;
        round = nextHop = 0;
        hintEnd = 0;
        doorLeft.localRotation = doorRight.localRotation = Quaternion.identity;
        sheela.gameObject.SetActive(false);
        visitor.gameObject.SetActive(true);
        visitor.Place(arrival.position,porch.position);
        doorCue.gameObject.SetActive(true);
        pebble.gameObject.SetActive(false);
        celebration.SetActive(false);
        replay.gameObject.SetActive(false);
        ClearCues();
        caption.text = FirstPrompt;
        progress.text = "";
        progress.transform.parent.gameObject.SetActive(false);
        PositionCamera();
    }

    void Update()
    {
        UpdateSafeArea();
        if (doorCue.gameObject.activeSelf)
            doorCue.localPosition = cueHome + Vector3.up * (.05f * Mathf.Sin(Time.time * 4f));
        if (hintEnd > 0 && Time.time >= hintEnd)
        {
            hintEnd = 0;
            if (CurrentMoment == Moment.YourTurn) caption.text = "Your turn! Tap the glowing square";
        }
        var touch = Touchscreen.current;
        var mouse = Mouse.current;
        if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
        {
            lastTouchFrame = Time.frameCount;
            lastTouchPoint = touch.primaryTouch.position.ReadValue();
            Tap(lastTouchPoint);
        }
        else if (mouse != null && mouse.leftButton.wasPressedThisFrame)
        {
            Vector2 point = mouse.position.ReadValue();
            // Some touch drivers also report a mouse press at the same location.
            if (Time.frameCount > lastTouchFrame + 1 || (point - lastTouchPoint).sqrMagnitude > 36f)
                Tap(point);
        }
    }

    void UpdateSafeArea()
    {
        Rect r = Screen.safeArea;
        if (lastSafeArea == r && lastWidth == Screen.width && lastHeight == Screen.height) return;
        lastSafeArea=r; lastWidth=Screen.width; lastHeight=Screen.height;
        if (r.width<=0 || r.height<=0 || lastWidth<=0 || lastHeight<=0) return;
        safeArea.anchorMin=new Vector2(r.xMin/lastWidth,r.yMin/lastHeight);
        safeArea.anchorMax=new Vector2(r.xMax/lastWidth,r.yMax/lastHeight);
        safeArea.offsetMin=safeArea.offsetMax=Vector2.zero;
    }

    void LateUpdate()
    {
        cameraBlend = Mathf.MoveTowards(cameraBlend,courtView ? 1f : 0f, Time.deltaTime/.95f);
        PositionCamera();
    }

    void PositionCamera()
    {
        float t = Mathf.SmoothStep(0f,1f,cameraBlend);
        float size=Mathf.Lerp(arrivalSize,courtSize,t);
        sceneCamera.orthographicSize=size*Mathf.Max(1f,Mathf.Lerp(1.56f,1.25f,t)/Mathf.Max(.3f,sceneCamera.aspect));
        Vector3 focus = Vector3.Lerp(arrivalFocus, courtFocus, t);
        sceneCamera.transform.position = focus - sceneCamera.transform.forward * 16f;
    }

    void Tap(Vector2 screen)
    {
        if (replay.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(replay,screen))
        {
            StartVisit();
            return;
        }
        Ray ray = sceneCamera.ScreenPointToRay(screen);
        if (CurrentMoment == Moment.Arrival && doorTap.Raycast(ray,out _,40f))
        {
            CancelWalk();
            CurrentMoment = Moment.AtDoor;
            StartCoroutine(AnswerDoor());
            return;
        }
        if (!new Plane(Vector3.up,Vector3.zero).Raycast(ray,out float distance)) return;
        Vector3 ground = ray.GetPoint(distance);
        ChalkSquare tile = HitSquare(ground);
        if (CurrentMoment == Moment.YourTurn && tile)
        {
            if (tile.number == Patterns[round][nextHop])
            {
                CurrentMoment = Moment.Hopping;
                StartCoroutine(PlayerHop(tile));
            }
            else
            {
                tile.Flash();
                squares[Patterns[round][nextHop]-1].Illuminate(true);
                caption.text = tile.number == Pebbles[round] ? "Hop past the pebble. Follow the glow!" : "Try the glowing square with Sheela";
                hintEnd = Time.time + 1.5f;
            }
        }
        else if (CurrentMoment == Moment.FreePlay && tile)
        {
            CancelWalk();
            CurrentMoment = Moment.Hopping;
            StartCoroutine(FreeHop(tile));
        }
        else if (CurrentMoment == Moment.Arrival || CurrentMoment == Moment.FreePlay)
        {
            if (ground.x < -3.85f || ground.x > 3.85f || ground.z < -3.55f || ground.z > .83f) return;
            CancelWalk();
            freeWalk = StartCoroutine(visitor.WalkTo(new Vector3(ground.x,0,ground.z),sound));
        }
    }

    ChalkSquare HitSquare(Vector3 point)
    {
        foreach (var s in squares)
        {
            Vector3 d = point - s.transform.position;
            if (Mathf.Abs(d.x)<.465f && Mathf.Abs(d.z)<.395f) return s;
        }
        return null;
    }

    void CancelWalk()
    {
        if (freeWalk != null) StopCoroutine(freeWalk);
        freeWalk = null;
        visitor.StopMoving();
    }

    IEnumerator AnswerDoor()
    {
        doorCue.gameObject.SetActive(false);
        caption.text = "Up to the veranda";
        yield return visitor.WalkTo(porch.position,sound);
        visitor.Face(doorway.position);
        caption.text = "Knock, knock!";
        sound.Knock();
        yield return new WaitForSeconds(.58f);
        for (float t=0;t<.85f;t+=Time.deltaTime)
        {
            float angle = 96f*Mathf.SmoothStep(0,1,t/.85f);
            doorLeft.localRotation = Quaternion.Euler(0,-angle,0);
            doorRight.localRotation = Quaternion.Euler(0,angle,0);
            yield return null;
        }
        doorLeft.localRotation=Quaternion.Euler(0,-96,0);
        doorRight.localRotation=Quaternion.Euler(0,96,0);
        sheela.gameObject.SetActive(true);
        sheela.Place(doorway.position,visitor.transform.position);
        Physics.IgnoreCollision(sheela.GetComponent<CharacterController>(),visitor.GetComponent<CharacterController>());
        sound.Hello();
        caption.text = "Sheela: Come play ekka-dokka!";
        yield return sheela.Wave(1.65f);
        courtView = true;
        caption.text = "Follow Sheela to the chalk court";
        // Let the fox clear the threshold before her visitor follows.
        var hostWalk=StartCoroutine(sheela.WalkTo(sheelaSide.position,sound));
        yield return new WaitForSeconds(.48f);
        yield return visitor.WalkTo(visitorSide.position,sound);
        yield return hostWalk;
        visitor.Face(boardStart.position);
        yield return Demonstrate();
    }

    IEnumerator Demonstrate()
    {
        CurrentMoment=Moment.Demonstration;
        hintEnd=0;
        ClearCues();
        nextHop=0;
        progress.transform.parent.gameObject.SetActive(true);
        progress.text = "EKKA-DOKKA   " + (round+1) + " / " + Patterns.Length;
        caption.text = "Watch Sheela hop around the pebble";
        yield return sheela.WalkTo(boardStart.position,sound);
        sheela.Face(squares[0].transform.position);
        Vector3 target=squares[Pebbles[round]-1].transform.position + Vector3.up*.08f;
        pebble.gameObject.SetActive(true);
        Vector3 from=sheela.transform.position + Vector3.up*.58f;
        for(float t=0;t<.58f;t+=Time.deltaTime)
        {
            float u=Mathf.Clamp01(t/.58f);
            pebble.position=Vector3.Lerp(from,target,u) + Vector3.up*(.44f*4*u*(1-u));
            yield return null;
        }
        pebble.position=target;
        sound.Pebble();
        yield return new WaitForSeconds(.42f);
        foreach(int number in Patterns[round])
        {
            var square=squares[number-1];
            square.Illuminate(true);
            yield return new WaitForSeconds(.24f);
            yield return sheela.HopTo(square.transform.position,sound,number);
            square.Flash();
            yield return new WaitForSeconds(.34f);
            square.Illuminate(false);
        }
        var hostWalk=StartCoroutine(sheela.WalkTo(sheelaSide.position,sound));
        yield return new WaitForSeconds(.2f);
        yield return visitor.WalkTo(boardStart.position,sound);
        yield return hostWalk;
        sheela.Face(visitor.transform.position);
        SetTurn();
    }

    void SetTurn()
    {
        ClearCues();
        var next = squares[Patterns[round][nextHop]-1];
        next.Illuminate(true);
        visitor.Face(next.transform.position);
        CurrentMoment=Moment.YourTurn;
        caption.text="Your turn! Tap the glowing square";
    }

    IEnumerator PlayerHop(ChalkSquare tile)
    {
        hintEnd=0;
        tile.Illuminate(false);
        yield return visitor.HopTo(tile.transform.position,sound,tile.number);
        tile.Flash();
        nextHop++;
        if(nextHop<Patterns[round].Length)
        {
            SetTurn();
            yield break;
        }
        round++;
        if(round < Patterns.Length)
        {
            caption.text = "Sheela: You got it! One more?";
            sound.Hello();
            yield return new WaitForSeconds(.95f);
            yield return visitor.WalkTo(visitorSide.position,sound);
            yield return Demonstrate();
            yield break;
        }
        CurrentMoment=Moment.Celebration;
        ClearCues();
        progress.text="";
        progress.transform.parent.gameObject.SetActive(false);
        caption.text="You hopped together!";
        celebration.SetActive(true);
        sound.Celebrate();
        sheela.Face(visitor.transform.position);
        visitor.Face(sheela.transform.position);
        yield return sheela.Wave(1.55f);
        pebble.gameObject.SetActive(false);
        caption.text="Tap any square to keep hopping";
        replay.gameObject.SetActive(true);
        CurrentMoment=Moment.FreePlay;
    }

    IEnumerator FreeHop(ChalkSquare tile)
    {
        tile.Flash();
        yield return visitor.HopTo(tile.transform.position,sound,tile.number);
        CurrentMoment=Moment.FreePlay;
    }

    void ClearCues()
    {
        foreach(var s in squares) s.Illuminate(false);
    }
}
