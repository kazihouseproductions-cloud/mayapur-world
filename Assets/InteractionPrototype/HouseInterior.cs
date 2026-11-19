using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class HouseInterior : MonoBehaviour
{
    public Transform player;
    public Renderer[] wallsAndRoof;
    public Renderer[] insideLabels = new Renderer[0];
    public Renderer[] upperFloorVisuals = new Renderer[0];
    public float upperFloorRevealHeight = 2.15f;
    public bool PlayerIsInside { get; private set; }
    public bool UpperFloorVisible { get; private set; } = true;

    BoxCollider room;

    void Awake()
    {
        room = GetComponent<BoxCollider>();
        ShowInterior(false, true);
    }

    void LateUpdate()
    {
        // Check the player's position in this house's local space.
        // This also catches reset/teleport without relying on trigger events.
        Vector3 localPosition = transform.InverseTransformPoint(player.position);
        bool inside = new Bounds(room.center, room.size).Contains(localPosition);

        bool showUpper = upperFloorVisuals.Length == 0 || !inside || localPosition.y >= upperFloorRevealHeight;
        if (inside != PlayerIsInside || showUpper != UpperFloorVisible)
            ShowInterior(inside, showUpper);
    }

    void ShowInterior(bool inside, bool showUpper)
    {
        PlayerIsInside = inside;
        UpperFloorVisible = showUpper;

        // Only rendering changes. Wall colliders still define the room.
        foreach (var part in wallsAndRoof)
            part.enabled = !inside;
        foreach (var label in insideLabels)
            label.enabled = inside && (upperFloorVisuals.Length == 0 || !showUpper);
        // Floor and stair colliders stay enabled when their renderers are hidden.
        foreach (var part in upperFloorVisuals)
            part.enabled = showUpper && (part.GetComponent<TextMesh>() == null || inside);
    }

    void OnDisable()
    {
        ShowInterior(false, true);
    }
}
