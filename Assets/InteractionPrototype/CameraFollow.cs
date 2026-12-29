using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public enum ZoomStage { Close, Map, Clouds }

    public Transform player;
    public Transform worldCenter;
    public GameObject clouds;
    public GameObject[] localLabels = new GameObject[0];
    public GameObject[] mapLabels = new GameObject[0];
    public Vector3 worldSize = new Vector3(120, 24, 108);
    public Vector3 mapAngles = new Vector3(30, 0, 0);
    public Vector3 cloudAngles = new Vector3(65, 0, 0);
    public float mapSize = 40f;
    [Range(10f, 35f)] public float mapFieldOfView = 18f;
    public float cloudSize = 70f;
    public float transitionSeconds = .9f;

    public ZoomStage Stage { get; private set; }
    public bool Transitioning => progress < 1f;
    public bool AllowsGameplay => Stage != ZoomStage.Clouds && !Transitioning;
    public bool MenuVisible => Stage == ZoomStage.Clouds && !Transitioning;
    public bool SmoothMotion { get; set; } = true;
    public bool ShowLabels { get; set; } = true;
    public CameraControls Controls { get; } = new CameraControls();

    Camera view;
    CloudCurtain curtain;
    MapCharacterStickers stickers;
    Vector3 closeFocusOffset, fromFocus;
    Quaternion closeRotation, fromRotation;
    float closeSize, closeDistance, fromSize, progress = 1f, previousTimeScale = 1f;
    float focusDistance, fromDistance, perspective, fromPerspective, originalNearClip, originalFarClip;
    float cloudCover, fromCloudCover;
    bool pausedWorld;

    void Awake()
    {
        view = GetComponent<Camera>();
        stickers = GetComponent<MapCharacterStickers>();
        curtain = clouds != null ? clouds.GetComponent<CloudCurtain>() : null;
        // Capture the existing shot exactly; zooming back in restores this framing.
        Vector3 closeOffset = transform.position - player.position;
        closeRotation = transform.rotation;
        closeSize = view.orthographicSize;
        closeDistance = closeOffset.magnitude;
        closeFocusOffset = closeOffset + transform.forward * closeDistance;
        fromFocus = player.position + closeFocusOffset;
        fromRotation = transform.rotation;
        fromSize = closeSize;
        focusDistance = fromDistance = closeDistance;
        originalNearClip = view.nearClipPlane;
        originalFarClip = view.farClipPlane;
        if (clouds != null) clouds.SetActive(false);
    }

    public void ZoomBy(int direction)
    {
        if (Transitioning || Controls.SettingsOpen) return;
        SetStage((ZoomStage)Mathf.Clamp((int)Stage + direction, 0, 2));
    }

    public void SetStage(ZoomStage next)
    {
        if (Stage == next) return;
        fromFocus = transform.position + transform.forward * focusDistance;
        fromRotation = transform.rotation;
        fromSize = view.orthographicSize;
        fromDistance = focusDistance;
        fromPerspective = perspective;
        fromCloudCover = cloudCover;
        Stage = next;
        progress = SmoothMotion ? 0f : 1f;
        Controls.CloseSettings();

        if (next == ZoomStage.Clouds)
        {
            if (!pausedWorld) previousTimeScale = Time.timeScale;
            pausedWorld = true;
            Time.timeScale = 0f;
            if (clouds != null) clouds.SetActive(true);
        }
        else RestoreWorldTime();
    }

    void LateUpdate()
    {
        Vector3 center = worldCenter != null ? worldCenter.position : Vector3.zero;
        Quaternion angle = Stage == ZoomStage.Close ? closeRotation
            : Quaternion.Euler(Stage == ZoomStage.Map ? mapAngles : cloudAngles);
        float mapDistance = FittedMapDistance(Quaternion.Euler(mapAngles));
        float distance = Stage == ZoomStage.Close ? closeDistance
            : Stage == ZoomStage.Map ? mapDistance : Mathf.Max(200f, mapDistance + 50f);
        Vector3 targetFocus = Stage == ZoomStage.Close ? player.position + closeFocusOffset : center;
        float size = Stage == ZoomStage.Close ? closeSize
            : Stage == ZoomStage.Map ? distance * MapLensSlope() : Mathf.Max(cloudSize, 65f / view.aspect);

        progress = Mathf.Min(1f, progress + Time.unscaledDeltaTime / Mathf.Max(.01f, transitionSeconds));
        float blend = Mathf.SmoothStep(0, 1, progress);
        // Orbit a shared focus instead of rotating while sliding on a straight line.
        // Proportional zoom keeps the pullback from shrinking everything at the start.
        view.orthographicSize = ZoomLerp(fromSize, size, blend);
        focusDistance = ZoomLerp(fromDistance, distance, blend);
        Quaternion rotation = Quaternion.Slerp(fromRotation, angle, blend);
        // Shift focus as space opens up, so the player does not slide away early.
        float focusBlend = Mathf.Approximately(fromSize, size) ? blend
            : Mathf.InverseLerp(fromSize, size, view.orthographicSize);
        Vector3 focus = Vector3.Lerp(fromFocus, targetFocus, focusBlend);
        transform.SetPositionAndRotation(focus - rotation * Vector3.forward * focusDistance, rotation);
        perspective = Mathf.Lerp(fromPerspective, Stage == ZoomStage.Map ? 1f : 0f, blend);
        ApplyProjection();
        cloudCover = Mathf.Lerp(fromCloudCover, Stage == ZoomStage.Clouds ? 1f : 0f, blend);
        if (curtain != null) curtain.Cover = cloudCover;
        if (clouds != null && Stage != ZoomStage.Clouds && !Transitioning) clouds.SetActive(false);
        SetLabels(localLabels, ShowLabels && !Transitioning && Stage == ZoomStage.Close);
        SetLabels(mapLabels, ShowLabels && !Transitioning && Stage == ZoomStage.Map);
        if (stickers != null) stickers.SetMapBlend(perspective);
    }

    float MapLensSlope() => Mathf.Tan(Mathf.Clamp(mapFieldOfView, 10f, 35f) * .5f * Mathf.Deg2Rad);

    static float ZoomLerp(float from, float to, float amount) => from * Mathf.Pow(to / from, amount);

    float FittedMapDistance(Quaternion angle)
    {
        // Back the camera away until every corner fits, including tall landmarks.
        Vector3 half = worldSize * .5f;
        float slope = MapLensSlope();
        float distance = mapSize / slope;
        for (int x = -1; x <= 1; x += 2)
        for (int y = -1; y <= 1; y += 2)
        for (int z = -1; z <= 1; z += 2)
        {
            Vector3 corner = Quaternion.Inverse(angle) * new Vector3(x * half.x, y * half.y, z * half.z);
            float room = Mathf.Max(Mathf.Abs(corner.y), Mathf.Abs(corner.x) / view.aspect) * 1.08f;
            distance = Mathf.Max(distance, room / slope - corner.z);
        }
        return distance;
    }

    void ApplyProjection()
    {
        float size = view.orthographicSize;
        // A distant map needs a deeper near plane for accurate depth and tap rays.
        view.nearClipPlane = Mathf.Max(originalNearClip, focusDistance * .01f);
        view.farClipPlane = Mathf.Max(originalFarClip, focusDistance + worldSize.magnitude);
        view.orthographic = perspective <= 0f;
        view.fieldOfView = 2f * Mathf.Atan(size / focusDistance) * Mathf.Rad2Deg;
        view.ResetProjectionMatrix();
        if (perspective <= 0f || perspective >= 1f) return;

        // Match both lenses at the focus distance before blending. This prevents
        // the map from suddenly shrinking when orthographic becomes perspective.
        float width = size * view.aspect;
        Matrix4x4 flat = Matrix4x4.Ortho(-width, width, -size, size, view.nearClipPlane, view.farClipPlane);
        Matrix4x4 depth = Matrix4x4.Perspective(view.fieldOfView, view.aspect, view.nearClipPlane, view.farClipPlane);
        Matrix4x4 blended = new Matrix4x4();
        for (int i = 0; i < 16; i++)
            blended[i] = Mathf.Lerp(flat[i], depth[i] / focusDistance, perspective);
        view.projectionMatrix = blended;
    }

    void SetLabels(GameObject[] labels, bool visible)
    {
        foreach (var label in labels)
        {
            if (label == null) continue;
            if (label.activeSelf != visible) label.SetActive(visible);
            if (visible) label.transform.rotation = transform.rotation;
        }
    }

    void RestoreWorldTime()
    {
        if (!pausedWorld) return;
        Time.timeScale = previousTimeScale;
        pausedWorld = false;
    }

    void OnDisable()
    {
        RestoreWorldTime();
        if (stickers != null) stickers.SetMapBlend(0);
        if (view != null)
        {
            view.nearClipPlane = originalNearClip;
            view.farClipPlane = originalFarClip;
            view.ResetProjectionMatrix();
        }
    }
    void OnGUI()
    {
        if (stickers != null) stickers.Draw(view);
        if (curtain != null) curtain.Draw();
        Controls.Draw(this);
    }
}
