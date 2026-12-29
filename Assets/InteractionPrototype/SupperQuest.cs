using UnityEngine;

// One invitation, four place settings. Each delivery fills the next plate.
public class SupperQuest : MonoBehaviour
{
    [System.Serializable]
    public class PlaceSetting
    {
        public GameObject guestAtHome;
        public GameObject guestAtTable;
        public GameObject servedMeal;
    }

    public SimpleInteractable chiku;
    public SimpleInventory backpack;
    public PlaceSetting[] places;
    public TextMesh tableLabel;

    const int MealsNeeded = 4;
    const int NotStarted = -1;
    const string SaveKey = "Mayapur.InteractionPrototype.NanisSupper.v1";

    // -1 = before the invitation, 0..3 = serving, 4 = everyone is at the table.
    int delivered = NotStarted;
    bool backpackChanged;

    public string Objective
    {
        get
        {
            if (delivered == NotStarted) return "Meet Chiku by the first farm.";
            if (delivered == MealsNeeded) return "Supper is ready at Nani's!";
            return "Nani's table (green house): " + delivered + "/4 meals served";
        }
    }

    public string TablePrompt => delivered == NotStarted ? "Talk to Chiku by the farm"
        : delivered == MealsNeeded ? "Supper for four"
        : "E - Place one cooked meal (" + delivered + "/4)";

    void Start()
    {
        delivered = Mathf.Clamp(PlayerPrefs.GetInt(SaveKey, NotStarted), NotStarted, MealsNeeded);
        int packed = Mathf.Clamp(PlayerPrefs.GetInt(SaveKey + ".packed", 0), 0, backpack.capacityPerItem);
        for (int i = 0; i < packed; i++) backpack.AddOne(SimpleInventory.Item.Meal);
        backpack.MealsChanged += OnMealsChanged;
        ShowTable();
    }

    void OnDestroy() => backpack.MealsChanged -= OnMealsChanged;
    void OnMealsChanged() => backpackChanged = true;
    void LateUpdate() { if (backpackChanged) SaveProgress(); }
    void OnApplicationPause(bool paused) { if (paused && backpackChanged) SaveProgress(); }
    void OnApplicationQuit() { if (backpackChanged) SaveProgress(); }

    public string TalkTo(SimpleInteractable guest)
    {
        if (delivered == NotStarted)
        {
            if (guest != chiku) return guest.friendName + ": Chiku is by the farm. Go say hello!";
            SetDelivered(0);
            return "Chiku: Let's have supper together! Cook four meals and put them on Nani's table in the green house.";
        }
        return guest == chiku
            ? "Chiku: One fruit and one vegetable make one meal. I'll meet you at Nani's!"
            : guest.friendName + ": Bring the cooked meals to Nani's table. " + delivered + " of 4 are ready.";
    }

    public string ServeOne()
    {
        if (delivered == NotStarted) return "Talk to Chiku by the first farm to start supper.";
        if (delivered == MealsNeeded) return "Chiku, Nani, Friend 1 and Friend 2 are having supper together.";
        if (!backpack.SpendOne(SimpleInventory.Item.Meal))
            return "Bring a cooked meal. Tap the stove again to take it out.";

        SetDelivered(delivered + 1);
        return delivered == MealsNeeded
            ? "Nani: Supper is ready! All four of us are here."
            : "One meal on the table. " + delivered + " of 4 served.";
    }

    public void ResetQuest()
    {
        SetDelivered(NotStarted);
    }

    void SetDelivered(int count)
    {
        delivered = count;
        SaveProgress();
        ShowTable();
    }

    // One checkpoint covers both sides of the hand-in: the backpack and the table.
    void SaveProgress()
    {
        PlayerPrefs.SetInt(SaveKey, delivered);
        PlayerPrefs.SetInt(SaveKey + ".packed", backpack.Count(SimpleInventory.Item.Meal));
        PlayerPrefs.Save();
        backpackChanged = false;
    }

    void ShowTable()
    {
        bool supperIsReady = delivered == MealsNeeded;
        for (int i = 0; i < places.Length; i++)
        {
            PlaceSetting place = places[i];
            place.servedMeal.SetActive(i < delivered);
            place.guestAtHome.SetActive(!supperIsReady);
            place.guestAtTable.SetActive(supperIsReady);
        }
        tableLabel.text = supperIsReady ? "SUPPER FOR FOUR" : "NANI'S TABLE  " + Mathf.Max(0, delivered) + "/4";
    }
}
