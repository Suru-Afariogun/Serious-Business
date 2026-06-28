using System;
using System.Collections.Generic;
using UnityEngine;

public class RPGItemWheel : MonoBehaviour
{
    [Header("Wheel")]
    [Tooltip("The object that rotates when Spin Entire Wheel is off. Drag the Spin Root GameObject here.")]
    [SerializeField] Transform spinRoot;
    [SerializeField] float spinSpeed = 120f;
    [Tooltip("When on, the whole wheel (background + items) spins. When off, only Spin Root and its children spin.")]
    [SerializeField] bool spinEntireWheel;
    [Tooltip("Items in the order they should appear on this wheel's spawners.")]
    [SerializeField] Inventory.ItemType[] itemsInOrder;
    [Tooltip("Optional. Drag each item spawner point here. RPGItemSpawner is added automatically if missing.")]
    [SerializeField] Transform[] itemSpawnerPoints;

    RPGItemSpawner[] itemSpawners;
    int wheelIndex = -1;
    bool isSpinning;
    bool isLocked;
    Func<Inventory.ItemType, bool> availabilityCheck;

    public event Action<int, Inventory.ItemType> ItemChosen;

    public int WheelIndex => wheelIndex;
    public bool IsLocked => isLocked;

    public bool SpinEntireWheel
    {
        get => spinEntireWheel;
        set => spinEntireWheel = value;
    }

    public void Initialize(int index, Func<Inventory.ItemType, bool> isItemAvailable)
    {
        wheelIndex = index;
        availabilityCheck = isItemAvailable;

        if (spinRoot == null)
            spinRoot = transform;

        ResolveItemSpawners();
    }

    public void PopulateWheel(RPGItemPicker picker)
    {
        ResolveItemSpawners();
        ClearSpawners();

        if (itemsInOrder == null || itemSpawners == null)
            return;

        int spawnCount = Mathf.Min(itemsInOrder.Length, itemSpawners.Length);

        for (int i = 0; i < spawnCount; i++)
        {
            Inventory.ItemType itemType = itemsInOrder[i];
            RPGItemSpawner spawner = itemSpawners[i];
            if (spawner == null)
                continue;

            if (!picker.TryGetSprite(itemType, out Sprite sprite))
            {
                Debug.LogWarning(
                    $"{nameof(RPGItemWheel)} on {name}: No sprite assigned for {itemType} in Item Picker Item Visuals.",
                    this);
                continue;
            }

            bool isAvailable = availabilityCheck == null || availabilityCheck(itemType);
            spawner.SpawnVisual(sprite, itemType, isAvailable, HandleItemClicked);

            if (!isAvailable)
            {
                spawner.SetVisualTint(RPGPickerVisuals.UsedTint);
                spawner.SetSelectable(false);
            }
        }
    }

    public bool HasAnyAvailableItem()
    {
        if (itemsInOrder == null || itemsInOrder.Length == 0)
            return false;

        foreach (Inventory.ItemType itemType in itemsInOrder)
        {
            if (availabilityCheck == null || availabilityCheck(itemType))
                return true;
        }

        return false;
    }

    public void LockWheelWithoutSelection()
    {
        isSpinning = false;
        isLocked = true;

        if (itemSpawners == null)
            return;

        foreach (RPGItemSpawner spawner in itemSpawners)
        {
            if (spawner == null || !spawner.HasSpawnedItem)
                continue;

            spawner.SetVisualTint(RPGPickerVisuals.UsedTint);
            spawner.SetSelectable(false);
        }
    }

    public void ResetWheel()
    {
        isSpinning = false;
        isLocked = false;
        ClearSpawners();
        ResetSpinRotation();
    }

    public void StartSpinning()
    {
        if (isLocked)
            return;

        if (!spinEntireWheel)
            ValidateSpawnerHierarchy();

        isSpinning = true;
    }

    void HandleItemClicked(Inventory.ItemType itemType)
    {
        if (isLocked)
            return;

        if (availabilityCheck != null && !availabilityCheck(itemType))
            return;

        isSpinning = false;
        isLocked = true;
        ApplySelectionVisuals(itemType);
        ItemChosen?.Invoke(wheelIndex, itemType);
    }

    void ApplySelectionVisuals(Inventory.ItemType chosenItemType)
    {
        if (itemSpawners == null)
            return;

        foreach (RPGItemSpawner spawner in itemSpawners)
        {
            if (spawner == null || !spawner.HasSpawnedItem)
                continue;

            if (spawner.SpawnedItemType.Equals(chosenItemType))
            {
                spawner.SetVisualTint(RPGPickerVisuals.SelectedTint);
                spawner.SetSelectable(false);
            }
            else
            {
                spawner.SetVisualTint(RPGPickerVisuals.UnselectedTint);
                spawner.SetSelectable(false);
            }
        }
    }

    void Update()
    {
        if (!isSpinning)
            return;

        Transform spinTarget = GetSpinTarget();
        if (spinTarget == null)
            return;

        spinTarget.Rotate(0f, 0f, -spinSpeed * Time.unscaledDeltaTime);
    }

    Transform GetSpinTarget()
    {
        if (spinEntireWheel)
            return transform;

        if (spinRoot != null)
            return spinRoot;

        return transform;
    }

    void ResetSpinRotation()
    {
        if (spinEntireWheel)
        {
            transform.localRotation = Quaternion.identity;

            if (spinRoot != null && spinRoot != transform)
                spinRoot.localRotation = Quaternion.identity;

            return;
        }

        if (spinRoot != null)
            spinRoot.localRotation = Quaternion.identity;
    }

    void ValidateSpawnerHierarchy()
    {
        if (spinRoot == null || itemSpawnerPoints == null)
            return;

        foreach (Transform point in itemSpawnerPoints)
        {
            if (point == null || point == spinRoot)
                continue;

            if (!point.IsChildOf(spinRoot))
                point.SetParent(spinRoot, true);
        }
    }

    void ResolveItemSpawners()
    {
        if (spinRoot == null)
            spinRoot = transform;

        if (itemSpawnerPoints != null && itemSpawnerPoints.Length > 0)
        {
            var resolved = new List<RPGItemSpawner>(itemSpawnerPoints.Length);

            foreach (Transform point in itemSpawnerPoints)
            {
                if (point == null)
                    continue;

                resolved.Add(GetOrAddSpawner(point));
            }

            itemSpawners = resolved.ToArray();
            return;
        }

        var foundSpawners = new List<RPGItemSpawner>(spinRoot.GetComponentsInChildren<RPGItemSpawner>(true));
        foundSpawners.Sort((a, b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));
        itemSpawners = foundSpawners.ToArray();
    }

    static RPGItemSpawner GetOrAddSpawner(Transform point)
    {
        if (!point.TryGetComponent(out RPGItemSpawner spawner))
            spawner = point.gameObject.AddComponent<RPGItemSpawner>();

        return spawner;
    }

    void ClearSpawners()
    {
        if (itemSpawners == null)
            return;

        foreach (RPGItemSpawner spawner in itemSpawners)
        {
            if (spawner != null)
                spawner.Clear();
        }
    }

    public void RefreshClickColliders()
    {
        if (itemSpawners == null)
            return;

        foreach (RPGItemSpawner spawner in itemSpawners)
        {
            if (spawner != null)
                spawner.RefreshClickCollider();
        }
    }
}
