using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;

[RequireComponent(typeof(CharacterController), typeof(SimpleInventory))]
public class PlayerController : MonoBehaviour
{
    public Camera viewCamera;
    public float moveSpeed = 3f;
    public float interactionRange = 1.6f;
    public SimpleInteractable[] interactables;
    public SupperQuest supperQuest;

    public SimpleInventory Inventory { get; private set; }
    public float CurrentMoveSpeed => cameraRig != null && cameraRig.Stage == CameraFollow.ZoomStage.Map
        ? moveSpeed * 2f : moveSpeed;

    CharacterController controller;
    CameraFollow cameraRig;
    Vector3 startingPosition;
    SimpleInteractable nearbyObject;
    string lastAction = "Collect seeds and water, then plant in an outlined slot.";
    float messageUntil = 7f;
    bool showHelp;
    GUIStyle textStyle;
    readonly SimpleTouchControls touchControls = new SimpleTouchControls();

    void OnEnable() => EnhancedTouchSupport.Enable();
    void OnDisable() { touchControls.Clear(); EnhancedTouchSupport.Disable(); }
    void OnDestroy() => touchControls.Dispose();
    void OnApplicationFocus(bool focused) { if (!focused) touchControls.Clear(); }
    void OnApplicationPause(bool paused) { if (paused) touchControls.Clear(); }

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        Inventory = GetComponent<SimpleInventory>();
        cameraRig = viewCamera.GetComponent<CameraFollow>();
        startingPosition = transform.position;
        if (supperQuest != null) messageUntil = 0f;
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        touchControls.ReadInput(cameraRig);
        if (touchControls.ZoomStep != 0 && cameraRig != null)
        {
            cameraRig.ZoomBy(touchControls.ZoomStep);
            touchControls.CancelWorldGesture();
        }
        Inventory.ShowHUD = cameraRig == null || (cameraRig.Stage == CameraFollow.ZoomStage.Close && !cameraRig.Transitioning);
        if (cameraRig != null && !cameraRig.AllowsGameplay)
        {
            if (nearbyObject != null) nearbyObject.SetFocused(false);
            nearbyObject = null;
            return;
        }
        if (touchControls.HelpPressed || (keyboard != null && keyboard.hKey.wasPressedThisFrame)) showHelp = !showHelp;

        if (touchControls.ResetPressed || (keyboard != null && keyboard.rKey.wasPressedThisFrame))
        {
            ResetPrototype();
            return;
        }

        Vector2 input = touchControls.Move;
        if (keyboard != null)
            input += new Vector2(
                keyboard.dKey.ReadValue() + keyboard.rightArrowKey.ReadValue() - keyboard.aKey.ReadValue() - keyboard.leftArrowKey.ReadValue(),
                keyboard.wKey.ReadValue() + keyboard.upArrowKey.ReadValue() - keyboard.sKey.ReadValue() - keyboard.downArrowKey.ReadValue());
        Move(Vector2.ClampMagnitude(input, 1f));
        var nextObject = FindNearbyObject();
        if (nextObject != nearbyObject)
        {
            if (nearbyObject != null) nearbyObject.SetFocused(false);
            nearbyObject = nextObject;
            if (nearbyObject != null) nearbyObject.SetFocused(true);
        }

        if (touchControls.TappedWorld)
            TapWorld(touchControls.TapPosition);
        else if (keyboard != null && keyboard.eKey.wasPressedThisFrame && nearbyObject != null)
        {
            lastAction = nearbyObject.Interact(Inventory);
            messageUntil = Time.time + 4f;
        }
    }

    void Move(Vector2 input)
    {
        // Match the movement keys to the diagonal camera.
        Vector3 forward = viewCamera.transform.forward;
        forward.y = 0f;
        forward.Normalize();
        Vector3 right = viewCamera.transform.right;
        right.y = 0f;
        right.Normalize();

        Vector3 direction = right * input.x + forward * input.y;
        // SimpleMove supplies gravity and stops against the cubes' colliders.
        controller.SimpleMove(direction * CurrentMoveSpeed);
    }

    void TapWorld(Vector2 screenPosition)
    {
        Ray ray = viewCamera.ScreenPointToRay(screenPosition);
        SimpleInteractable tapped = null;
        // Camera distance changes with zoom; CanReach still limits the player's reach.
        float distance = float.PositiveInfinity;
        foreach (var item in interactables)
        {
            if (item == null || item.Used || !item.gameObject.activeInHierarchy) continue;
            if (item.TryGetTapDistance(ray, out float hitDistance) && hitDistance < distance)
            {
                tapped = item;
                distance = hitDistance;
            }
        }
        if (tapped == null) return;

        // Hidden cutaway walls still block walking, but must not block a tap into the room.
        foreach (var hit in Physics.RaycastAll(ray, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform.IsChildOf(transform) || tapped.OwnsTapSurface(hit.transform)) continue;
            var visible = hit.collider.GetComponent<Renderer>();
            if (visible != null && visible.enabled) return;
        }

        lastAction = CanReach(tapped) ? tapped.Interact(Inventory) : "Walk closer to that object.";
        messageUntil = Time.time + 4f;
    }

    bool CanReach(SimpleInteractable item)
    {
        // Nearby on the map is not necessarily nearby on the same floor.
        if (Mathf.Abs(item.transform.position.y - (transform.position.y + .45f)) > 1.25f) return false;
        Vector3 difference = item.transform.position - transform.position;
        difference.y = 0f;
        if (difference.magnitude > interactionRange) return false;
        Vector3 from = transform.position + Vector3.up * .45f;
        return !Physics.Linecast(from, item.transform.position, out RaycastHit hit,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            || hit.collider.gameObject == item.gameObject;
    }

    SimpleInteractable FindNearbyObject()
    {
        SimpleInteractable closest = null;
        float closestDistance = interactionRange;

        foreach (var item in interactables)
        {
            if (item == null || !item.gameObject.activeInHierarchy || item.Used) continue;

            Vector3 difference = item.transform.position - transform.position;
            difference.y = 0f;
            float distance = difference.magnitude;

            if (distance < closestDistance)
            {
                if (!CanReach(item)) continue;

                closestDistance = distance;
                closest = item;
            }
        }

        return closest;
    }

    void ResetPrototype()
    {
        // Move Player clear before restoring the door's collider.
        controller.enabled = false;
        transform.position = startingPosition;
        controller.enabled = true;

        foreach (var item in interactables)
            item.ResetInteraction();

        Inventory.Clear();
        if (supperQuest != null) supperQuest.ResetQuest();
        touchControls.Clear();
        if (cameraRig != null) cameraRig.SetStage(CameraFollow.ZoomStage.Close);

        nearbyObject = null;
        lastAction = supperQuest != null ? "Reset. Tap Chiku by the farm to begin." : "Backpack and village reset.";
        messageUntil = Time.time + 4f;
    }

    void OnGUI()
    {
        if (cameraRig != null && (cameraRig.Stage == CameraFollow.ZoomStage.Clouds || cameraRig.Transitioning)) return;
        if (textStyle == null)
            textStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, wordWrap = true };

        textStyle.normal.textColor = new Color(1f, 1f, 1f, .72f);
        Rect safe = Screen.safeArea;
        float left = safe.xMin + 12;
        float top = Screen.height - safe.yMax + (safe.width < 600 ? 45 : 9);
        float belowHint = top + (safe.width < 600 ? 36 : 24);
        string hint = safe.width < 600 ? "Drag: move   Tap: use\nPinch / scroll / +/-: zoom" : "Drag: move   Tap: use   Pinch / scroll / +/-: zoom";
        GUI.Label(new Rect(left, top, Mathf.Min(380, safe.width - 24), 30), hint, textStyle);
        if (supperQuest != null && (cameraRig == null || cameraRig.Stage == CameraFollow.ZoomStage.Close))
        {
            GUI.Label(new Rect(left, belowHint, Mathf.Min(360, safe.width - 24), 18), supperQuest.Objective, textStyle);
            belowHint += 18;
        }
        if (showHelp)
        {
            GUI.backgroundColor = new Color(1f, 1f, 1f, .20f);
            float width = Mathf.Min(340, safe.width - 20);
            GUI.Box(new Rect(safe.xMin + 10, belowHint, width, 63), "");
            GUI.Label(new Rect(safe.xMin + 17, belowHint + 5, width - 14, 55),
                "Drag anywhere to move. Tap objects. WASD / E also work.\nCollect seed > plant > water > harvest. Pick fruit.\nTap stove: load ingredients, wait, then tap to take the meal.", textStyle);
            GUI.backgroundColor = Color.white;
        }
        else if (Time.time < messageUntil)
            GUI.Label(new Rect(left, belowHint, Mathf.Min(400, safe.width - 24), 36), lastAction, textStyle);

        if (nearbyObject != null)
        {
            textStyle.alignment = TextAnchor.MiddleCenter;
            textStyle.normal.textColor = new Color(1f, 1f, 1f, .9f);
            GUI.Label(new Rect(left, SimpleInventory.GetHudRect().y - 27, safe.width - 24, 23), nearbyObject.Prompt.Replace("E - ", "Tap / E - "), textStyle);
            textStyle.alignment = TextAnchor.UpperLeft;
        }
        touchControls.Draw();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactionRange);
    }
}
