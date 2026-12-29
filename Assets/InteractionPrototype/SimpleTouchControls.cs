using UnityEngine;
using UnityEngine.InputSystem;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

// Input only. PlayerController reads these values and performs the game actions.
public class SimpleTouchControls
{
    // Other scenes can supply their own tap targets and still share the joystick and pinch logic.
    public bool UseSceneHud { get; set; }
    public bool AllowDrag { get; set; } = true;
    public Vector2 Move { get; private set; }
    public bool TappedWorld { get; private set; }
    public Vector2 TapPosition { get; private set; }
    public bool ResetPressed { get; private set; }
    public bool HelpPressed { get; private set; }
    public int ZoomStep { get; private set; }

    Rect stickRect, resetRect, helpRect;
    float scale = 1f;
    int stickFinger = -1, tapFinger = -1;
    Vector2 tapStart;
    float tapStartedAt;
    bool tapCancelled;
    bool tapStartedOnUI;
    GUIStyle labelStyle;
    CameraFollow camera;
    Texture2D circle, ring;
    bool trackingPinch, pinching, pinchBlocked, pinchOwnsPointers, suppressUntilRelease;
    int pinchFingerA, pinchFingerB;
    float pinchStartDistance, nextScrollAt;

    public void ReadInput(CameraFollow cameraRig = null)
    {
        camera = cameraRig;
        Layout();
        Move = Vector2.zero;
        ZoomStep = 0;
        TappedWorld = ResetPressed = HelpPressed = false;
        var touches = Touch.activeTouches;
        if (ReadPinch()) return;
        var keyboard = Keyboard.current;
        var wheel = Mouse.current;
        if (Time.unscaledTime >= nextScrollAt)
        {
            float scroll = wheel != null ? wheel.scroll.ReadValue().y : 0;
            if (Mathf.Abs(scroll) > .01f) ZoomStep = scroll < 0 ? 1 : -1;
            else if (keyboard != null && keyboard.minusKey.wasPressedThisFrame) ZoomStep = 1;
            else if (keyboard != null && keyboard.equalsKey.wasPressedThisFrame) ZoomStep = -1;
            if (ZoomStep != 0) nextScrollAt = Time.unscaledTime + .3f;
        }
        if (camera != null && !camera.AllowsGameplay) stickFinger = -1;
        if (touches.Count > 0)
        {
            foreach (var touch in touches)
                ReadPointer(touch.touchId, touch.screenPosition, touch.phase);
        }
        else
        {
            // Mouse preview uses exactly the same gestures as a finger.
            var mouse = Mouse.current;
            if (mouse != null)
            {
                var phase = mouse.leftButton.wasPressedThisFrame ? TouchPhase.Began
                    : mouse.leftButton.wasReleasedThisFrame ? TouchPhase.Ended
                    : mouse.leftButton.isPressed ? TouchPhase.Moved : TouchPhase.Canceled;
                ReadPointer(-2, mouse.position.ReadValue(), phase);
            }
            if (stickFinger >= 0) stickFinger = -1;
            if (tapFinger >= 0) tapFinger = -1;
        }
    }

    void ReadPointer(int id, Vector2 screenPosition, TouchPhase phase)
    {
        Vector2 point = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
        if (phase == TouchPhase.Began)
        {
            // A press made while the camera is travelling cannot become an action on arrival.
            if (camera != null && camera.Transitioning) return;
            if (tapFinger == -1 && id != stickFinger)
            {
                tapFinger = id;
                tapStart = point;
                tapStartedAt = Time.unscaledTime;
                tapCancelled = false;
                tapStartedOnUI = OverUI(point);
            }
        }

        bool ended = phase == TouchPhase.Ended || phase == TouchPhase.Canceled;
        if (id == stickFinger)
        {
            if (ended) stickFinger = -1;
            else
            {
                Vector2 offset = (point - stickRect.center) / (stickRect.width * .35f);
                offset.y = -offset.y;
                Move = offset.magnitude < .12f ? Vector2.zero : Vector2.ClampMagnitude(offset, 1f);
            }
            return; // Releasing the joystick must never tap the world underneath it.
        }

        if (id != tapFinger) return;
        if (Vector2.Distance(point, tapStart) > 12f * scale)
        {
            tapCancelled = true;
            // A world touch becomes a joystick only after dragging. A short tap still interacts.
            if (AllowDrag && !ended && !tapStartedOnUI && stickFinger == -1 && (camera == null || camera.AllowsGameplay))
            {
                stickFinger = id;
                tapFinger = -1;
                float size = 112f * scale;
                stickRect = new Rect(tapStart.x - size / 2, tapStart.y - size / 2, size, size);
                Vector2 offset = (point - tapStart) / (size * .35f);
                offset.y = -offset.y;
                Move = Vector2.ClampMagnitude(offset, 1f);
                return;
            }
        }
        if (!ended) return;
        tapFinger = -1;
        if (phase == TouchPhase.Canceled || tapCancelled || Time.unscaledTime - tapStartedAt > .6f)
            return;

        if (camera != null && camera.Controls.HandleTap(tapStart, point, camera)) return;
        if (camera != null && !camera.AllowsGameplay) return;
        if (UseSceneHud) { TappedWorld = true; TapPosition = screenPosition; return; }
        if (resetRect.Contains(tapStart)) ResetPressed = resetRect.Contains(point);
        else if (helpRect.Contains(tapStart)) HelpPressed = helpRect.Contains(point);
        else if (!tapStartedOnUI && !OverUI(point))
        {
            TappedWorld = true;
            TapPosition = screenPosition;
        }
    }

    bool OverUI(Vector2 point)
    {
        if (UseSceneHud) return false;
        if (camera != null && camera.Controls.IsOverUI(point, camera)) return true;
        if (camera != null && camera.Stage == CameraFollow.ZoomStage.Clouds) return false;
        bool inventoryVisible = camera == null || camera.Stage == CameraFollow.ZoomStage.Close;
        return resetRect.Contains(point) || helpRect.Contains(point) || (inventoryVisible && OverInventory(point));
    }

    bool ReadPinch()
    {
        // A second finger can still tap while moving. Only a deliberate distance change
        // becomes a pinch; after that, suppress movement until both fingers are lifted.
        var touches = Touch.activeTouches;
        int count = 0, first = -1, second = -1;
        for (int i = 0; i < touches.Count; i++)
        {
            if (touches[i].phase == TouchPhase.Ended || touches[i].phase == TouchPhase.Canceled) continue;
            if (first < 0) first = i; else if (second < 0) second = i;
            count++;
        }
        if (camera != null && camera.Transitioning && count > 0)
        {
            suppressUntilRelease = true;
            CancelWorldGesture();
        }
        if (suppressUntilRelease)
        {
            if (count == 0) { suppressUntilRelease = trackingPinch = pinching = false; }
            return true;
        }
        if (pinching)
        {
            if (count == 0) { pinching = trackingPinch = false; }
            return true;
        }
        if (count < 2) { trackingPinch = false; return false; }
        var a = touches[first]; var b = touches[second];
        float distance = Vector2.Distance(a.screenPosition, b.screenPosition);
        if (!trackingPinch || pinchFingerA != a.touchId || pinchFingerB != b.touchId)
        {
            // Movement and a second finger's down event can arrive in the same frame.
            // Finish an earlier finger's pending drag before classifying the new pair.
            if (stickFinger == -1 && tapFinger != -1)
            {
                var earlier = a.touchId == tapFinger ? a : b;
                Vector2 point = new Vector2(earlier.screenPosition.x, Screen.height - earlier.screenPosition.y);
                if (earlier.touchId == tapFinger && Vector2.Distance(point, tapStart) > 12f * scale)
                    ReadPointer(earlier.touchId, earlier.screenPosition, earlier.phase);
            }
            trackingPinch = true;
            pinchFingerA = a.touchId; pinchFingerB = b.touchId;
            pinchStartDistance = distance;
            pinchBlocked = OverUI(new Vector2(a.screenPosition.x, Screen.height - a.screenPosition.y))
                || OverUI(new Vector2(b.screenPosition.x, Screen.height - b.screenPosition.y));
            // Two fingers starting together belong to the camera, even before the threshold.
            // Keep an already-running joystick available for the usual second-finger tap.
            pinchOwnsPointers = !pinchBlocked && stickFinger == -1;
            if (pinchOwnsPointers) CancelWorldGesture();
        }
        float change = distance - pinchStartDistance;
        if (pinchBlocked || Mathf.Abs(change) < 32f * scale) return pinchOwnsPointers;
        ZoomStep = change < 0 ? 1 : -1;
        pinching = true;
        CancelWorldGesture();
        return true;
    }

    void Layout()
    {
        Rect safe = Screen.safeArea;
        scale = Mathf.Clamp(Mathf.Min(safe.width / 900f, safe.height / 500f), .65f, 3f);
        float top = Screen.height - safe.yMax;
        resetRect = new Rect(safe.xMax - 104f * scale, top + 10f * scale, 58f * scale, 30f * scale);
        helpRect = new Rect(safe.xMax - 40f * scale, top + 10f * scale, 30f * scale, 30f * scale);
    }

    static bool OverInventory(Vector2 point)
    {
        Rect rect = SimpleInventory.GetHudRect();
        return new Rect(rect.x - 4, rect.y - 4, rect.width + 8, rect.height + 8).Contains(point);
    }

    public void Clear()
    {
        CancelWorldGesture();
        trackingPinch = pinching = suppressUntilRelease = false;
        ZoomStep = 0;
        TappedWorld = ResetPressed = HelpPressed = false;
    }

    public void CancelWorldGesture()
    {
        stickFinger = tapFinger = -1;
        Move = Vector2.zero;
        TappedWorld = false;
    }

    public void Draw()
    {
        Layout();
        if (labelStyle == null)
            labelStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
        labelStyle.fontSize = Mathf.RoundToInt(11f * scale);
        labelStyle.normal.textColor = new Color(1, 1, 1, .65f);
        Color oldBackground = GUI.backgroundColor;
        GUI.backgroundColor = new Color(1, 1, 1, .22f);
        if (stickFinger != -1)
        {
            if (circle == null) { circle = MakeCircle(false); ring = MakeCircle(true); }
            Color old = GUI.color;
            GUI.color = new Color(1, 1, 1, .12f);
            GUI.DrawTexture(stickRect, circle);
            GUI.color = new Color(1, 1, 1, .55f);
            GUI.DrawTexture(stickRect, ring);
            Vector2 center = stickRect.center + new Vector2(Move.x, -Move.y) * stickRect.width * .28f;
            float knob = 30f * scale;
            GUI.color = new Color(1, 1, 1, .75f);
            GUI.DrawTexture(new Rect(center.x - knob / 2, center.y - knob / 2, knob, knob), circle);
            GUI.color = old;
        }
        if (UseSceneHud) { GUI.backgroundColor = oldBackground; return; }
        GUI.Box(resetRect, "");
        GUI.Label(resetRect, "Reset", labelStyle);
        GUI.Box(helpRect, "");
        GUI.Label(helpRect, "?", labelStyle);
        GUI.backgroundColor = oldBackground;
    }

    static Texture2D MakeCircle(bool outline)
    {
        const int size = 96;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) {
            name = outline ? "Joystick ring" : "Joystick circle",
            hideFlags = HideFlags.HideAndDontSave,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float distance = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(size / 2f, size / 2f));
            float alpha = Mathf.Clamp01(size / 2f - 1f - distance);
            if (outline) alpha *= Mathf.Clamp01(distance - (size / 2f - 3f));
            texture.SetPixel(x, y, new Color(1, 1, 1, alpha));
        }
        texture.Apply();
        return texture;
    }

    public void Dispose()
    {
        if (circle != null) Object.Destroy(circle);
        if (ring != null) Object.Destroy(ring);
    }
}

