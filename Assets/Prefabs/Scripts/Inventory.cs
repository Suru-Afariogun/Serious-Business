using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Inventory : MonoBehaviour
{
    public enum ItemType
    {
        OneDollarBill,
        FiveDollarBill,
        TenDollarBill,
        Emerald,
        Scouter,
        Bomb,
        BananaPhone,
        Candy,
        XSign
    }

    public enum ItemUseState
    {
        Unused,
        Used
    }

    public static Inventory Instance
    {
        get
        {
            if (instance == null)
                CreateInstance();

            return instance;
        }
    }

    static Inventory instance;

    [SerializeField] string rpgSceneName = "rpg mode";
    const int MaxDistractUsesBeforeConsumed = 2;

    readonly Dictionary<ItemType, ItemUseState> itemStates = new();
    readonly Dictionary<ItemType, int> distractUseCounts = new();

    public static IReadOnlyList<ItemType> AllItemTypes { get; } = (ItemType[])Enum.GetValues(typeof(ItemType));

    public static event Action<ItemType> ItemUsed;

    static void CreateInstance()
    {
        var inventoryObject = new GameObject(nameof(Inventory));
        instance = inventoryObject.AddComponent<Inventory>();
        DontDestroyOnLoad(inventoryObject);
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        ResetInventory();
    }

    public ItemUseState GetItemState(ItemType itemType)
    {
        EnsureItemExists(itemType);
        return itemStates[itemType];
    }

    public bool IsAvailable(ItemType itemType)
    {
        return GetItemState(itemType) == ItemUseState.Unused;
    }

    public int CountAvailableItems()
    {
        int count = 0;

        foreach (ItemType itemType in AllItemTypes)
        {
            if (IsAvailable(itemType))
                count++;
        }

        return count;
    }

    public bool HasAnyAvailableItems()
    {
        return CountAvailableItems() > 0;
    }

    public bool CanUseItem(ItemType itemType)
    {
        return IsInRpgScene() && IsAvailable(itemType);
    }

    public int GetDistractUseCount(ItemType itemType)
    {
        EnsureItemExists(itemType);
        return distractUseCounts.TryGetValue(itemType, out int count) ? count : 0;
    }

    public bool CanUseItemForDistract(ItemType itemType)
    {
        return IsInRpgScene() &&
               IsAvailable(itemType) &&
               GetDistractUseCount(itemType) < MaxDistractUsesBeforeConsumed;
    }

    public bool HasExhaustedDistractUses(ItemType itemType)
    {
        return GetDistractUseCount(itemType) >= MaxDistractUsesBeforeConsumed;
    }

    public bool TryUseItem(ItemType itemType)
    {
        if (!CanUseItem(itemType))
            return false;

        itemStates[itemType] = ItemUseState.Used;
        ItemUsed?.Invoke(itemType);
        return true;
    }

    public bool TryRecordDistractUse(ItemType itemType)
    {
        if (!CanUseItemForDistract(itemType))
            return false;

        int nextCount = GetDistractUseCount(itemType) + 1;
        distractUseCounts[itemType] = nextCount;

        if (nextCount >= MaxDistractUsesBeforeConsumed)
        {
            itemStates[itemType] = ItemUseState.Used;
            ItemUsed?.Invoke(itemType);
        }

        return true;
    }

    public void ResetInventory()
    {
        itemStates.Clear();
        distractUseCounts.Clear();

        foreach (ItemType itemType in AllItemTypes)
            itemStates[itemType] = ItemUseState.Unused;
    }

    public static string GetDisplayName(ItemType itemType)
    {
        return itemType switch
        {
            ItemType.OneDollarBill => "1 Dollar Bill",
            ItemType.FiveDollarBill => "5 Dollar Bill",
            ItemType.TenDollarBill => "10 Dollar Bill",
            ItemType.Emerald => "Emerald",
            ItemType.Scouter => "Scouter",
            ItemType.Bomb => "Bomb",
            ItemType.BananaPhone => "Banana Phone",
            ItemType.Candy => "Candy",
            ItemType.XSign => "X Sign",
            _ => itemType.ToString()
        };
    }

    bool IsInRpgScene()
    {
        return string.Equals(
            SceneManager.GetActiveScene().name,
            rpgSceneName,
            StringComparison.OrdinalIgnoreCase);
    }

    void EnsureItemExists(ItemType itemType)
    {
        if (!itemStates.ContainsKey(itemType))
            itemStates[itemType] = ItemUseState.Unused;
    }
}
