using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(MeshRenderer), typeof(BoxCollider))]
public class SimpleInteractable : MonoBehaviour
{
    public enum InteractionType { Door, Plant, Fruit, Stove, Seeds, Water, Friend, SupperTable }
    public enum FarmStage { Empty, Planted, Growing, Ready }
    public enum StoveStage { Empty, Cooking, Ready }

    public InteractionType interactionType;
    public GameObject selectionMarker;
    [Tooltip("The group of visible cubes that can be tapped for this interaction.")]
    public Transform tapRoot;

    [Header("Farm plot")]
    public GameObject plantedSeed;
    public GameObject wateredSoil;
    public Renderer cropCube;
    public Material wateredMaterial;
    public Material ripeMaterial;
    public float growSeconds = 4f;

    [Header("Tree, seed box, or water source")]
    [FormerlySerializedAs("fruitCubes")]
    public GameObject[] pickupCubes = new GameObject[0];
    [FormerlySerializedAs("fruitRegrowSeconds")]
    public float refillSeconds = 8f;

    [Header("Stove")]
    public GameObject mealCube;
    public GameObject stoveIngredients;
    public float cookSeconds = 3f;
    public StoveStage CookingStage { get; private set; }

    [Header("Resident")]
    public string friendName;
    public GameObject receivedFoodCube;
    [Tooltip("Assigned to the four supper guests and to Nani's table.")]
    public SupperQuest supperQuest;
    public int MealsReceived { get; private set; }

    public bool Used { get; private set; }
    public FarmStage CropStage { get; private set; }
    public int ItemsLeft { get; private set; }

    MeshRenderer cubeRenderer;
    BoxCollider cubeCollider;
    float cropReadyAt;
    float refillAt;
    float mealReadyAt;
    MeshRenderer[] tapSurfaces;

    bool IsPickup => interactionType == InteractionType.Fruit
        || interactionType == InteractionType.Seeds || interactionType == InteractionType.Water;

    void Awake()
    {
        cubeRenderer = GetComponent<MeshRenderer>();
        cubeCollider = GetComponent<BoxCollider>();
        tapSurfaces = (tapRoot != null ? tapRoot : transform).GetComponentsInChildren<MeshRenderer>(true);
        ResetInteraction();
        if (IsPickup && pickupCubes.Length == 0)
            Debug.LogError(name + ": assign Pickup Cubes, or reopen the scene after compilation.", this);
    }

    void Update()
    {
        if (interactionType == InteractionType.Plant
            && CropStage == FarmStage.Growing && Time.time >= cropReadyAt)
        {
            CropStage = FarmStage.Ready;
            cropCube.sharedMaterial = ripeMaterial;
        }
        if (IsPickup && ItemsLeft == 0 && Time.time >= refillAt)
            Refill();
        if (interactionType == InteractionType.Stove && CookingStage == StoveStage.Cooking && Time.time >= mealReadyAt)
        {
            CookingStage = StoveStage.Ready;
            stoveIngredients.SetActive(false);
            mealCube.SetActive(true);
        }
    }

    public string Prompt
    {
        get
        {
            if (IsPickup)
                return ItemsLeft > 0
                    ? "E - Collect 1 " + PickupItem() + " (" + ItemsLeft + " available)"
                    : "Refilling... " + SecondsLeft(refillAt) + "s";

            switch (interactionType)
            {
                case InteractionType.Door: return "E - Open door";
                case InteractionType.Plant:
                    switch (CropStage)
                    {
                        case FarmStage.Empty: return name + " | E - Plant a seed";
                        case FarmStage.Planted: return name + " | E - Water";
                        case FarmStage.Growing: return name + " | Growing... " + SecondsLeft(cropReadyAt) + "s";
                        default: return name + " | E - Harvest";
                    }
                case InteractionType.Stove:
                    if (CookingStage == StoveStage.Cooking) return "Cooking... " + SecondsLeft(mealReadyAt) + "s";
                    if (CookingStage == StoveStage.Ready) return "E - Take cooked meal";
                    return "E - Put 1 Vegetable + 1 Fruit in stove";
                case InteractionType.Friend:
                    return (supperQuest != null ? "E - Talk to " : "E - Give a meal to ") + friendName;
                case InteractionType.SupperTable: return supperQuest.TablePrompt;
                default: return "";
            }
        }
    }

    public string Interact(SimpleInventory inventory)
    {
        if (Used) return "This door is already open.";
        if (IsPickup) return Collect(inventory);

        switch (interactionType)
        {
            case InteractionType.Door:
                Used = true;
                cubeRenderer.enabled = false;
                cubeCollider.enabled = false;
                return "Door opened. Walk inside to reveal the room.";
            case InteractionType.Plant: return UseFarm(inventory);
            case InteractionType.Stove: return Cook(inventory);
            case InteractionType.Friend: return supperQuest != null ? supperQuest.TalkTo(this) : GiveFood(inventory);
            case InteractionType.SupperTable: return supperQuest.ServeOne();
            default: return "";
        }
    }

    string UseFarm(SimpleInventory inventory)
    {
        switch (CropStage)
        {
            case FarmStage.Empty:
                if (!inventory.SpendOne(SimpleInventory.Item.Seed))
                    return "Collect a Seed from the SEEDS box first.";
                CropStage = FarmStage.Planted;
                plantedSeed.SetActive(true);
                return "Seed planted. Collect Water, then bring it here.";
            case FarmStage.Planted:
                if (!inventory.SpendOne(SimpleInventory.Item.Water))
                    return "Collect Water from the WATER source first.";
                CropStage = FarmStage.Growing;
                plantedSeed.SetActive(false);
                wateredSoil.SetActive(true);
                cropCube.enabled = true;
                cropCube.sharedMaterial = wateredMaterial;
                cropReadyAt = Time.time + growSeconds;
                return "Watered. The crop turns yellow when ready.";
            case FarmStage.Growing:
                return "Still growing. Collect fruit while you wait.";
            default:
                if (!inventory.AddOne(SimpleInventory.Item.Vegetable))
                    return "Vegetable stack is full. This crop will wait here.";
                CropStage = FarmStage.Empty;
                cropCube.enabled = false;
                wateredSoil.SetActive(false);
                return "+1 Vegetable carried. Collect another Seed to plant again.";
        }
    }

    SimpleInventory.Item PickupItem()
    {
        if (interactionType == InteractionType.Seeds) return SimpleInventory.Item.Seed;
        if (interactionType == InteractionType.Water) return SimpleInventory.Item.Water;
        return SimpleInventory.Item.Fruit;
    }

    string Collect(SimpleInventory inventory)
    {
        if (ItemsLeft == 0) return "Empty for now. Visible cubes return after the refill.";
        var item = PickupItem();
        // Do not remove a world item unless the player can carry it.
        if (!inventory.AddOne(item)) return item + " stack is full. Use some first.";
        ItemsLeft--;
        pickupCubes[ItemsLeft].SetActive(false);
        if (ItemsLeft == 0) refillAt = Time.time + refillSeconds;
        return "+1 " + item + " in your backpack.";
    }

    string Cook(SimpleInventory inventory)
    {
        if (CookingStage == StoveStage.Cooking)
            return "Food is cooking. Tap again when the meal is ready.";
        if (CookingStage == StoveStage.Ready)
        {
            if (!inventory.AddOne(SimpleInventory.Item.Meal)) return "Meal stack is full. The food will wait on the stove.";
            mealCube.SetActive(false);
            CookingStage = StoveStage.Empty;
            return "+1 Meal taken out of the stove and packed.";
        }
        if (!inventory.Has(SimpleInventory.Item.Vegetable) || !inventory.Has(SimpleInventory.Item.Fruit))
            return "Need 1 Vegetable AND 1 Fruit. Your items are kept.";

        inventory.SpendOne(SimpleInventory.Item.Vegetable);
        inventory.SpendOne(SimpleInventory.Item.Fruit);
        stoveIngredients.SetActive(true);
        mealCube.SetActive(false);
        CookingStage = StoveStage.Cooking;
        mealReadyAt = Time.time + cookSeconds;
        return "Ingredients put in the stove. Cooking...";
    }

    string GiveFood(SimpleInventory inventory)
    {
        if (!inventory.SpendOne(SimpleInventory.Item.Meal))
            return friendName + ": Bring me a cooked meal!";
        MealsReceived++;
        receivedFoodCube.SetActive(true);
        return friendName + ": Thank you for the food!";
    }

    public void SetFocused(bool focused)
    {
        if (selectionMarker != null) selectionMarker.SetActive(focused);
    }

    public bool OwnsTapSurface(Transform surface)
    {
        return surface.IsChildOf(tapRoot != null ? tapRoot : transform);
    }

    public bool TryGetTapDistance(Ray ray, out float distance)
    {
        // Greybox visuals do not all have colliders. Test their visible bounds instead.
        distance = float.PositiveInfinity;
        foreach (var surface in tapSurfaces)
        {
            if (!surface.enabled || !surface.gameObject.activeInHierarchy || surface.GetComponent<TextMesh>() != null) continue;
            if (surface.bounds.IntersectRay(ray, out float hit) && hit < distance) distance = hit;
        }
        return !float.IsPositiveInfinity(distance);
    }

    void Refill()
    {
        ItemsLeft = pickupCubes.Length;
        foreach (var cube in pickupCubes) cube.SetActive(true);
    }

    static int SecondsLeft(float time) => Mathf.Max(0, Mathf.CeilToInt(time - Time.time));

    public void ResetInteraction()
    {
        Used = false;
        MealsReceived = 0;
        SetFocused(false);
        cubeRenderer.enabled = true;
        cubeCollider.enabled = true;
        CropStage = FarmStage.Empty;
        cropReadyAt = refillAt = 0f;
        mealReadyAt = 0f;
        CookingStage = StoveStage.Empty;
        if (plantedSeed != null) plantedSeed.SetActive(false);
        if (wateredSoil != null) wateredSoil.SetActive(false);
        if (cropCube != null) cropCube.enabled = false;
        Refill();
        if (mealCube != null) mealCube.SetActive(false);
        if (stoveIngredients != null) stoveIngredients.SetActive(false);
        if (receivedFoodCube != null) receivedFoodCube.SetActive(false);
    }
}
