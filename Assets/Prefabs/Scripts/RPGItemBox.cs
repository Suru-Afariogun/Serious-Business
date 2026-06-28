using UnityEngine;

public class RPGItemBox : MonoBehaviour
{
    [Tooltip("Drag the item spawner point here. RPGItemSpawner is added automatically if missing.")]
    [SerializeField] Transform itemSpawnerPoint;
    [SerializeField] float displayScale = 1f;

    RPGItemSpawner itemSpawner;
    int boxIndex = -1;
    Inventory.ItemType currentItemType;
    bool isUnavailableSlot;

    public int BoxIndex => boxIndex;
    public Inventory.ItemType CurrentItemType => currentItemType;
    public bool HasItem => itemSpawner != null && itemSpawner.HasSpawnedItem;
    public bool IsUnavailableSlot => isUnavailableSlot;

    public void Initialize(int index)
    {
        boxIndex = index;
        ResolveSpawner();
    }

    public void SetItem(Inventory.ItemType itemType, Sprite sprite)
    {
        ClearItem();
        ResolveSpawner();

        if (itemSpawner == null)
            return;

        isUnavailableSlot = false;
        currentItemType = itemType;
        itemSpawner.SpawnVisual(sprite, itemType, clickable: false, onClicked: null, scaleOverride: displayScale);
    }

    public void SetUnavailableItem(Inventory.ItemType itemType, Sprite sprite)
    {
        ClearItem();
        ResolveSpawner();

        if (itemSpawner == null || sprite == null)
            return;

        isUnavailableSlot = true;
        currentItemType = itemType;
        itemSpawner.SpawnVisual(sprite, itemType, clickable: false, onClicked: null, scaleOverride: displayScale);
        itemSpawner.SetVisualTint(RPGPickerVisuals.UsedTint);
    }

    public void ClearItem()
    {
        isUnavailableSlot = false;
        currentItemType = default;
        itemSpawner?.Clear();
    }

    void ResolveSpawner()
    {
        if (itemSpawner != null)
            return;

        if (itemSpawnerPoint == null)
            itemSpawnerPoint = transform;

        if (!itemSpawnerPoint.TryGetComponent(out itemSpawner))
            itemSpawner = itemSpawnerPoint.gameObject.AddComponent<RPGItemSpawner>();
    }
}
