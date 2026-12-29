using UnityEngine;

// Five counted item types. A small backpack marker shows which types are carried.
public class SimpleInventory : MonoBehaviour
{
    public enum Item { Seed, Water, Vegetable, Fruit, Meal }

    [System.Serializable]
    public class Slot
    {
        public Item item;
        public GameObject pocketMarker;
        public Color color = Color.white;
        public int count;
    }

    public Slot[] slots;
    public int capacityPerItem = 6;
    public bool ShowHUD { get; set; } = true;
    public event System.Action MealsChanged;
    GUIStyle slotStyle;

    void Awake()
    {
        Clear();
    }

    Slot FindSlot(Item item)
    {
        foreach (var slot in slots)
            if (slot.item == item) return slot;
        throw new System.InvalidOperationException("Inventory slot not assigned: " + item);
    }

    public int Count(Item item) => FindSlot(item).count;
    public bool Has(Item item) => Count(item) > 0;
    public bool HasRoom(Item item)
    {
        var slot = FindSlot(item);
        return slot.count < capacityPerItem;
    }

    public bool AddOne(Item item)
    {
        if (!HasRoom(item)) return false;
        var slot = FindSlot(item);
        slot.count++;
        Refresh(slot);
        if (item == Item.Meal) MealsChanged?.Invoke();
        return true;
    }

    public bool SpendOne(Item item)
    {
        if (!Has(item)) return false;
        var slot = FindSlot(item);
        slot.count--;
        Refresh(slot);
        if (item == Item.Meal) MealsChanged?.Invoke();
        return true;
    }

    public void Clear()
    {
        foreach (var slot in slots)
        {
            slot.count = 0;
            Refresh(slot);
        }
        MealsChanged?.Invoke();
    }

    void Refresh(Slot slot)
    {
        slot.pocketMarker.SetActive(slot.count > 0);
    }

    public static Rect GetHudRect()
    {
        Rect safe = Screen.safeArea;
        float width = Mathf.Min(360f, safe.width - 16f);
        return new Rect(safe.center.x - width / 2, Screen.height - safe.yMin - 34f, width, 24f);
    }

    void OnGUI()
    {
        if (!ShowHUD) return;
        if (slotStyle == null)
            slotStyle = new GUIStyle(GUI.skin.box) {
                fontSize = 11, alignment = TextAnchor.MiddleCenter
            };

        slotStyle.normal.textColor = new Color(1f, 1f, 1f, .80f);
        Rect hud = GetHudRect();
        float width = (hud.width - (slots.Length - 1) * 4f) / slots.Length;
        slotStyle.fontSize = width < 60 ? 10 : 11;
        for (int i = 0; i < slots.Length; i++)
        {
            var slot = slots[i];
            GUI.backgroundColor = new Color(slot.color.r, slot.color.g, slot.color.b, .22f);
            string label = slot.item == Item.Vegetable ? "Veg" : slot.item.ToString();
            GUI.Box(new Rect(hud.x + i * (width + 4f), hud.y, width, hud.height),
                label + " " + slot.count + "/" + capacityPerItem, slotStyle);
        }
        GUI.backgroundColor = Color.white;
    }
}
