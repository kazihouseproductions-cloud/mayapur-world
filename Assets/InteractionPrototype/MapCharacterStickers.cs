using UnityEngine;

// The same actors stay in the world at every zoom. Only their appearance changes.
public class MapCharacterStickers : MonoBehaviour
{
    [System.Serializable]
    public class Character
    {
        public string name;
        public Texture2D portrait;
        public Transform model;
        [Tooltip("Optional second model, used when the character sits down for supper.")]
        public Transform seatedModel;

        public Transform ActiveModel => seatedModel != null && seatedModel.gameObject.activeInHierarchy
            ? seatedModel : model;
    }

    // Place Player first so a nearby character always makes room for the player's pin.
    public Character[] characters = new Character[0];
    Renderer[][] models;
    Rect[] bubbles;
    float opacity;
    bool modelsHidden;

    void Awake()
    {
        models = new Renderer[characters.Length * 2][];
        bubbles = new Rect[characters.Length];
        for (int i = 0; i < characters.Length; i++)
        {
            var character = characters[i];
            if (character.model != null) models[2 * i] = character.model.GetComponentsInChildren<Renderer>(true);
            if (character.seatedModel != null) models[2 * i + 1] = character.seatedModel.GetComponentsInChildren<Renderer>(true);
        }
    }

    public void SetMapBlend(float blend)
    {
        if (!isActiveAndEnabled) blend = 0;
        opacity = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.50f, .88f, blend));
        bool hide = opacity >= .5f;
        if (hide == modelsHidden || models == null) return;
        modelsHidden = hide;
        foreach (var group in models)
            if (group != null)
                foreach (var part in group) part.forceRenderingOff = hide;
    }

    void OnDisable() => SetMapBlend(0);

    public void Draw(Camera view)
    {
        if (opacity <= 0 || Event.current.type != EventType.Repaint) return;
        Rect safe = Screen.safeArea;
        float scale = Mathf.Clamp(Mathf.Min(safe.width / 900f, safe.height / 500f), .65f, 3f);
        Color previous = GUI.color;
        GUI.color = new Color(1, 1, 1, opacity);
        for (int i = 0; i < characters.Length; i++)
        {
            bubbles[i] = Rect.zero;
            Character character = characters[i];
            Transform actor = character.ActiveModel;
            if (actor == null || !actor.gameObject.activeInHierarchy || character.portrait == null) continue;
            Vector3 screen = view.WorldToScreenPoint(actor.position + Vector3.up * .7f);
            if (screen.z <= 0 || !safe.Contains((Vector2)screen)) continue;
            float size = (i == 0 ? 44 : 40) * scale;
            Rect bubble = new Rect(screen.x - size / 2, Screen.height - screen.y - size - 4 * scale, size, size);
            // Keep the player's bubble in place and give an overlapping neighbour room beside it.
            for (int j = 0; j < i; j++)
            {
                Rect other = bubbles[j];
                if (other.width == 0 || !bubble.Overlaps(other)) continue;
                float left = other.xMin - size - 2 * scale;
                float right = other.xMax + 2 * scale;
                bool useRight = screen.x > other.center.x || left < safe.xMin;
                bubble.x = useRight && right + size <= safe.xMax ? right : left;
            }
            bubbles[i] = bubble;
            GUI.DrawTexture(bubble, character.portrait);
        }
        GUI.color = previous;
    }
}
