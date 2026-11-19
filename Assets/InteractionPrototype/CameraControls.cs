using UnityEngine;

// Layout and drawing only. SimpleTouchControls forwards a completed UI tap here.
public class CameraControls
{
    public bool SettingsOpen { get; private set; }
    public Rect ZoomIn { get; private set; }
    public Rect ZoomOut { get; private set; }
    public Rect Continue { get; private set; }
    public Rect Settings { get; private set; }
    public Rect Motion { get; private set; }
    public Rect Labels { get; private set; }
    public Rect Back { get; private set; }
    Rect panel, stageLabel;
    float scale;
    GUIStyle text, title;

    public void CloseSettings() => SettingsOpen = false;

    public void Layout()
    {
        Rect safe = Screen.safeArea;
        scale = Mathf.Clamp(Mathf.Min(safe.width / 900f, safe.height / 500f), .65f, 3f);
        float top = Screen.height - safe.yMax;
        ZoomIn = new Rect(safe.xMax - 186 * scale, top + 10 * scale, 30 * scale, 30 * scale);
        ZoomOut = new Rect(safe.xMax - 148 * scale, top + 10 * scale, 30 * scale, 30 * scale);
        stageLabel = new Rect(safe.xMax - 236 * scale, top + 10 * scale, 45 * scale, 30 * scale);
        float width = Mathf.Min(340 * scale, safe.width - 32 * scale);
        float height = (SettingsOpen ? 280 : 240) * scale;
        panel = new Rect(safe.center.x - width / 2, top + (safe.height - height) / 2, width, height);
        float left = panel.x + 28 * scale, buttonWidth = width - 56 * scale;
        Continue = new Rect(left, panel.y + 112 * scale, buttonWidth, 42 * scale);
        Settings = new Rect(left, panel.y + 166 * scale, buttonWidth, 42 * scale);
        Motion = new Rect(left, panel.y + 88 * scale, buttonWidth, 42 * scale);
        Labels = new Rect(left, panel.y + 142 * scale, buttonWidth, 42 * scale);
        Back = new Rect(left, panel.y + 212 * scale, buttonWidth, 38 * scale);
    }

    public bool IsOverUI(Vector2 point, CameraFollow camera)
    {
        Layout();
        return camera.Stage == CameraFollow.ZoomStage.Clouds ? panel.Contains(point)
            : ZoomIn.Contains(point) || ZoomOut.Contains(point) || stageLabel.Contains(point);
    }

    public bool HandleTap(Vector2 start, Vector2 end, CameraFollow camera)
    {
        Layout();
        bool Hit(Rect rect) => rect.Contains(start) && rect.Contains(end);
        if (camera.Transitioning) return IsOverUI(start, camera);
        if (camera.MenuVisible)
        {
            if (SettingsOpen)
            {
                if (Hit(Motion)) camera.SmoothMotion = !camera.SmoothMotion;
                else if (Hit(Labels)) camera.ShowLabels = !camera.ShowLabels;
                else if (Hit(Back)) SettingsOpen = false;
            }
            else if (Hit(Continue)) camera.SetStage(CameraFollow.ZoomStage.Close);
            else if (Hit(Settings)) SettingsOpen = true;
            return panel.Contains(start);
        }
        if (Hit(ZoomIn)) { camera.ZoomBy(-1); return true; }
        if (Hit(ZoomOut)) { camera.ZoomBy(1); return true; }
        return IsOverUI(start, camera);
    }

    public void Draw(CameraFollow camera)
    {
        Layout();
        if (text == null)
        {
            text = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            title = new GUIStyle(text) { fontStyle = FontStyle.Bold };
        }
        text.fontSize = Mathf.RoundToInt(13 * scale);
        title.fontSize = Mathf.RoundToInt(24 * scale);
        text.normal.textColor = title.normal.textColor = Color.white;

        if (camera.Stage != CameraFollow.ZoomStage.Clouds)
        {
            Button(ZoomIn, "+", camera.Stage != CameraFollow.ZoomStage.Close && !camera.Transitioning);
            Button(ZoomOut, "-", !camera.Transitioning);
            GUI.Label(stageLabel, ((int)camera.Stage + 1) + " / 3", text);
        }
        if (!camera.MenuVisible) return;

        Fill(panel, new Color(.12f, .19f, .23f, .93f));
        GUI.Label(new Rect(panel.x, panel.y + 26 * scale, panel.width, 40 * scale), SettingsOpen ? "Settings" : "Mayapur World", title);
        if (SettingsOpen)
        {
            Button(Motion, "Camera motion: " + (camera.SmoothMotion ? "Smooth" : "Instant"));
            Button(Labels, "Place labels: " + (camera.ShowLabels ? "On" : "Off"));
            Button(Back, "Back");
        }
        else
        {
            GUI.Label(new Rect(panel.x, panel.y + 66 * scale, panel.width, 25 * scale), "Above the clouds", text);
            Button(Continue, "Continue");
            Button(Settings, "Settings");
        }
    }

    void Button(Rect rect, string label, bool enabled = true)
    {
        Fill(rect, new Color(1, 1, 1, enabled ? .16f : .05f));
        Color old = GUI.color;
        GUI.color = new Color(1, 1, 1, enabled ? 1 : .35f);
        GUI.Label(rect, label, text);
        GUI.color = old;
    }

    static void Fill(Rect rect, Color color)
    {
        Color old = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = old;
    }
}
