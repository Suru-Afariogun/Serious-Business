using System;
using UnityEngine;

public class RPGItemSpawner : MonoBehaviour, IRPGPickerClickable
{
    [SerializeField] float displayScale = 1f;
    [SerializeField] int sortingOrderOffset = 2;
    [SerializeField] float hoverScaleMultiplier = 1.15f;
    [SerializeField] float clickBoundsPadding = 0.2f;

    GameObject spawnedObject;
    Inventory.ItemType spawnedItemType;
    Action<Inventory.ItemType> clickCallback;
    Collider2D spawnedCollider;
    Sprite spawnedSprite;
    bool clickEnabled;
    float baseItemScale;
    bool isHovered;

    public Inventory.ItemType SpawnedItemType => spawnedItemType;
    public bool HasSpawnedItem => spawnedObject != null;
    public bool IsClickEnabled => clickEnabled && HasSpawnedItem;

    public void SpawnVisual(
        Sprite sprite,
        Inventory.ItemType itemType,
        bool clickable,
        Action<Inventory.ItemType> onClicked,
        float scaleOverride = 0f)
    {
        Clear();

        spawnedItemType = itemType;
        clickCallback = onClicked;
        spawnedSprite = sprite;

        if (sprite == null)
            return;

        float scale = scaleOverride > 0f ? scaleOverride : displayScale;
        baseItemScale = scale;
        isHovered = false;

        spawnedObject = new GameObject(itemType.ToString());
        Transform itemTransform = spawnedObject.transform;
        itemTransform.SetParent(transform, false);
        itemTransform.localPosition = Vector3.zero;
        itemTransform.localRotation = Quaternion.identity;
        itemTransform.localScale = Vector3.one * baseItemScale;

        SpriteRenderer spriteRenderer = spawnedObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = sprite;
        spriteRenderer.sortingOrder = GetBaseSortingOrder() + sortingOrderOffset;

        spawnedCollider = RPGPickerColliderBuilder.ApplySpriteCollider(
            spawnedObject,
            sprite,
            clickBoundsPadding);

        spawnedObject.AddComponent<RPGPickerClickProxy>().Initialize(this);

        SetSelectable(clickable);
    }

    public void RefreshClickCollider()
    {
        if (!HasSpawnedItem || spawnedObject == null || spawnedSprite == null)
            return;

        spawnedCollider = RPGPickerColliderBuilder.ApplySpriteCollider(
            spawnedObject,
            spawnedSprite,
            clickBoundsPadding);

        if (!spawnedObject.TryGetComponent(out RPGPickerClickProxy _))
            spawnedObject.AddComponent<RPGPickerClickProxy>().Initialize(this);

        if (spawnedCollider != null)
            spawnedCollider.enabled = clickEnabled;
    }

    public void NotifyPickerClick()
    {
        if (!IsClickEnabled)
            return;

        clickCallback?.Invoke(spawnedItemType);
    }

    public void SetHovered(bool hovered)
    {
        if (!HasSpawnedItem || isHovered == hovered)
            return;

        isHovered = hovered;
        ApplyItemScale();
    }

    public void SetSelectable(bool selectable)
    {
        clickEnabled = selectable;

        if (spawnedCollider != null)
            spawnedCollider.enabled = selectable;
    }

    public void SetVisualTint(Color color)
    {
        if (spawnedObject == null)
            return;

        if (spawnedObject.TryGetComponent(out SpriteRenderer spriteRenderer))
            spriteRenderer.color = color;
    }

    public void Clear()
    {
        spawnedItemType = default;
        clickCallback = null;
        clickEnabled = false;
        spawnedCollider = null;
        spawnedSprite = null;
        isHovered = false;
        baseItemScale = 0f;

        if (spawnedObject != null)
        {
            Destroy(spawnedObject);
            spawnedObject = null;
        }
    }

    void ApplyItemScale()
    {
        if (spawnedObject == null)
            return;

        float multiplier = isHovered ? hoverScaleMultiplier : 1f;
        spawnedObject.transform.localScale = Vector3.one * baseItemScale * multiplier;
    }

    int GetBaseSortingOrder()
    {
        if (TryGetComponent(out SpriteRenderer ownRenderer))
            return ownRenderer.sortingOrder;

        SpriteRenderer parentRenderer = GetComponentInParent<SpriteRenderer>();
        return parentRenderer != null ? parentRenderer.sortingOrder : 0;
    }
}

public class RPGPickerClickProxy : MonoBehaviour, IRPGPickerClickable
{
    IRPGPickerClickable owner;

    public bool IsClickEnabled => owner != null && owner.IsClickEnabled;

    public void Initialize(IRPGPickerClickable clickOwner)
    {
        owner = clickOwner;
    }

    public void NotifyPickerClick()
    {
        owner?.NotifyPickerClick();
    }
}
