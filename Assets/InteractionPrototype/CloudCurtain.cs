using UnityEngine;

// Soft clouds in front of the camera. Cover 0 = clear world, 1 = cloud menu.
// CameraFollow drives Cover and draws this before drawing the menu buttons.
public class CloudCurtain : MonoBehaviour
{
    public float Cover { get; set; }
    Texture2D puff;

    public void Draw()
    {
        if (!isActiveAndEnabled || Cover <= 0f) return;
        if (puff == null) MakePuff();
        Color previous = GUI.color;
        float cover = Mathf.Clamp01(Cover);

        // Haze hides the world completely at the menu; the moving puffs provide
        // the irregular opening as they separate toward the screen edges.
        GUI.color = new Color(.81f, .90f, .97f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.55f, 1f, cover)));
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        DrawLayer(cover, new Color(.87f, .94f, .99f), .04f);
        DrawLayer(Mathf.Pow(cover, 1.3f), new Color(.97f, .99f, 1f), 0f);
        GUI.color = previous;
    }

    void DrawLayer(float amount, Color tint, float stagger)
    {
        float w = Screen.width, h = Screen.height;
        float inset = Mathf.Lerp(-.70f, .24f, Mathf.SmoothStep(0f, 1f, amount));
        tint.a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(amount / .15f));
        GUI.color = tint;
        for (int i = 0; i < 4; i++)
        {
            float along = .08f + i * .28f;
            float bulge = i % 2 == 0 ? .04f : -.02f;
            Puff((inset + bulge) * w, (along + stagger) * h, .76f * w, .65f * h);
            Puff((1f - inset - bulge) * w, (along - stagger) * h, .76f * w, .70f * h);
            Puff((along - stagger) * w, (inset - bulge) * h, .65f * w, .76f * h);
            Puff((along + stagger) * w, (1f - inset + bulge) * h, .70f * w, .76f * h);
        }
    }

    void Puff(float x, float y, float width, float height)
    {
        GUI.DrawTexture(new Rect(x - width / 2, y - height / 2, width, height), puff);
    }

    void MakePuff()
    {
        const int size = 96;
        puff = new Texture2D(size, size, TextureFormat.RGBA32, false);
        puff.name = "Procedural soft cloud";
        puff.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float radius = new Vector2((x + .5f) / size * 2f - 1f, (y + .5f) / size * 2f - 1f).magnitude;
            float alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.68f, 1f, radius));
            pixels[y * size + x] = new Color(1, 1, 1, alpha);
        }
        puff.SetPixels(pixels);
        puff.Apply(false, true);
    }

    void OnDestroy()
    {
        if (puff != null) Destroy(puff);
    }
}
