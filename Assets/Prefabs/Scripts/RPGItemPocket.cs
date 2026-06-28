using System;
using System.Collections;
using UnityEngine;

public class RPGItemPocket : MonoBehaviour
{
    [Tooltip("Drag the item spawner point here. RPGItemSpawner is added automatically if missing.")]
    [SerializeField] Transform itemSpawnerPoint;
    [SerializeField] float displayScale = 1f;

    RPGItemSpawner itemSpawner;
    RPGGrowReveal growReveal;
    int pocketIndex = -1;
    Inventory.ItemType currentItemType;
    bool isUnavailableSlot;

    public int PocketIndex => pocketIndex;
    public Inventory.ItemType CurrentItemType => currentItemType;
    public bool HasItem => itemSpawner != null && itemSpawner.HasSpawnedItem;
    public bool IsUnavailableSlot => isUnavailableSlot;
    public RPGItemSpawner ItemSpawner => itemSpawner;

    public bool OwnsClickable(IRPGPickerClickable clickable)
    {
        if (clickable == null || itemSpawner == null || !itemSpawner.HasSpawnedItem)
            return false;

        if (ReferenceEquals(clickable, itemSpawner))
            return true;

        if (clickable is MonoBehaviour behaviour)
        {
            Transform itemRoot = itemSpawner.transform;
            return behaviour.transform == itemRoot || behaviour.transform.IsChildOf(itemRoot);
        }

        return false;
    }

    public void SetItemsSelectable(bool selectable)
    {
        ResolveSpawner();
        itemSpawner?.SetSelectable(selectable);

        if (!selectable)
            itemSpawner?.SetHovered(false);
    }

    public void SetItemHovered(bool hovered)
    {
        itemSpawner?.SetHovered(hovered);
    }

    public void RefreshClickCollider()
    {
        ResolveSpawner();
        itemSpawner?.RefreshClickCollider();
    }

    void Awake()
    {
        EnsureGrowReveal();
    }

    public void PrepareForReveal()
    {
        EnsureGrowReveal();
        growReveal.CacheShownScale();
    }

    public void Initialize(int index)
    {
        pocketIndex = index;
        EnsureGrowReveal();
        ResolveSpawner();
    }

    public void HideImmediate()
    {
        EnsureGrowReveal();
        growReveal.HideImmediate();
    }

    public IEnumerator GrowIntoView(float duration)
    {
        EnsureGrowReveal();
        yield return growReveal.GrowIntoView(duration);
    }

    public void SetUnavailablePlaceholder(Sprite sprite)
    {
        ClearItem();
        ResolveSpawner();

        if (itemSpawner == null || sprite == null)
            return;

        isUnavailableSlot = true;
        currentItemType = Inventory.ItemType.XSign;
        itemSpawner.SpawnVisual(sprite, Inventory.ItemType.XSign, clickable: false, onClicked: null, scaleOverride: displayScale);
        itemSpawner.SetVisualTint(RPGPickerVisuals.UsedTint);
        itemSpawner.SetSelectable(false);
    }

    public void SetItem(
        Inventory.ItemType itemType,
        Sprite sprite,
        bool clickable,
        Action<Inventory.ItemType> onClicked)
    {
        ClearItem();
        ResolveSpawner();

        if (itemSpawner == null)
            return;

        isUnavailableSlot = false;
        currentItemType = itemType;
        itemSpawner.SpawnVisual(sprite, itemType, clickable, onClicked, scaleOverride: displayScale);
    }

    public void ClearItem()
    {
        isUnavailableSlot = false;
        currentItemType = default;
        itemSpawner?.Clear();
    }

    void EnsureGrowReveal()
    {
        if (growReveal != null)
            return;

        if (!TryGetComponent(out growReveal))
            growReveal = gameObject.AddComponent<RPGGrowReveal>();
    }

    void ResolveSpawner()
    {
        if (itemSpawner != null)
            return;

        if (itemSpawnerPoint == null)
            itemSpawnerPoint = transform.Find("Item spawner") ?? transform;

        if (!itemSpawnerPoint.TryGetComponent(out itemSpawner))
            itemSpawner = itemSpawnerPoint.gameObject.AddComponent<RPGItemSpawner>();
    }
}
