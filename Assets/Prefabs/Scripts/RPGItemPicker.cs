using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct InventoryItemVisual
{
    public Inventory.ItemType itemType;
    public Sprite sprite;
}

public class RPGItemPicker : MonoBehaviour
{
    [SerializeField] RPGItemWheel[] wheels = new RPGItemWheel[3];
    [SerializeField] RPGItemBox[] itemBoxes = new RPGItemBox[3];
    [SerializeField] InventoryItemVisual[] itemVisuals;
    [SerializeField] Camera pickerCamera;
    [SerializeField] Transform pickerPlaneReference;

    public event Action<int, Inventory.ItemType> ItemSelected;
    public event Action AllItemSelectionsComplete;

    public bool IsSelectionComplete { get; private set; }
    public bool IsSelectionActive { get; private set; }

    int completedWheelCount;
    int requiredSelectionCount = 3;
    bool itemPickerSkipped;

    public bool ItemPickerSkipped => itemPickerSkipped;
    public int RequiredSelectionCount => requiredSelectionCount;

    public bool IsBoxFilled(int boxIndex)
    {
        if (boxIndex < 0 || itemBoxes == null || boxIndex >= itemBoxes.Length || itemBoxes[boxIndex] == null)
            return false;

        return itemBoxes[boxIndex].HasItem;
    }

    public static int ComputeRequiredSelectionCount()
    {
        int availableCount = Inventory.Instance.CountAvailableItems();

        if (availableCount <= 0)
            return 0;

        if (availableCount <= 2)
            return availableCount;

        return 3;
    }

    public void ResetPicker()
    {
        IsSelectionComplete = false;
        IsSelectionActive = false;
        completedWheelCount = 0;
        itemPickerSkipped = false;
        requiredSelectionCount = ComputeRequiredSelectionCount();

        foreach (RPGItemBox itemBox in itemBoxes)
        {
            if (itemBox != null)
                itemBox.ClearItem();
        }

        foreach (RPGItemWheel wheel in wheels)
        {
            if (wheel != null)
                wheel.ResetWheel();
        }
    }

    public void MarkSkipped()
    {
        itemPickerSkipped = true;
        IsSelectionComplete = true;
        IsSelectionActive = false;
        requiredSelectionCount = 0;
    }

    public void BeginSelection()
    {
        AutoAssignWheelsAndBoxes(forceRefresh: true);
        WireWheels();

        ResetPicker();
        IsSelectionActive = true;

        foreach (RPGItemWheel wheel in wheels)
        {
            if (wheel == null)
                continue;

            wheel.PopulateWheel(this);
            wheel.StartSpinning();
        }

        AutoResolveUnavailableWheels();
        requiredSelectionCount = ComputeRequiredPlayerSelectionCount();

        if (itemVisuals == null || itemVisuals.Length == 0)
        {
            Debug.LogWarning(
                $"{nameof(RPGItemPicker)}: Item Visuals is empty. Assign item sprites on Item Picker or wheel items will not appear.",
                this);
        }

        TryCompleteSelection();
    }

    public void EndSelection()
    {
        IsSelectionActive = false;
    }

    public bool TryGetSprite(Inventory.ItemType itemType, out Sprite sprite)
    {
        if (itemVisuals != null)
        {
            foreach (InventoryItemVisual visual in itemVisuals)
            {
                if (visual.itemType == itemType && visual.sprite != null)
                {
                    sprite = visual.sprite;
                    return true;
                }
            }
        }

        sprite = null;
        return false;
    }

    public bool IsBoxUnavailable(int boxIndex)
    {
        if (boxIndex < 0 || itemBoxes == null || boxIndex >= itemBoxes.Length || itemBoxes[boxIndex] == null)
            return false;

        return itemBoxes[boxIndex].IsUnavailableSlot;
    }

    public bool TryGetChosenItem(int boxIndex, out Inventory.ItemType itemType, out Sprite sprite)
    {
        itemType = default;
        sprite = null;

        if (boxIndex < 0 || itemBoxes == null || boxIndex >= itemBoxes.Length || itemBoxes[boxIndex] == null)
            return false;

        RPGItemBox box = itemBoxes[boxIndex];
        if (!box.HasItem)
            return false;

        itemType = box.CurrentItemType;
        return TryGetSprite(itemType, out sprite);
    }

    void Awake()
    {
        AutoAssignWheelsAndBoxes(forceRefresh: true);
        WireWheels();
        ResolvePickerCamera();
    }

    void OnEnable()
    {
        GameDisplayAspect.DisplayApplied += HandleDisplayApplied;
    }

    void OnDisable()
    {
        GameDisplayAspect.DisplayApplied -= HandleDisplayApplied;
    }

    void HandleDisplayApplied()
    {
        ResolvePickerCamera();
        RefreshClickTargetsAfterDisplayChange();
    }

    public void RefreshClickTargetsAfterDisplayChange()
    {
        if (wheels == null)
            return;

        foreach (RPGItemWheel wheel in wheels)
        {
            if (wheel != null)
                wheel.RefreshClickColliders();
        }
    }

    void Update()
    {
        if (!IsSelectionActive)
            return;

        TryHandleItemClick();
    }

    void ResolvePickerCamera()
    {
        if (pickerCamera != null)
            return;

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas != null && canvas.worldCamera != null)
            pickerCamera = canvas.worldCamera;
        else
            pickerCamera = Camera.main;
    }

    void TryHandleItemClick()
    {
        if (pickerCamera == null)
            ResolvePickerCamera();

        if (!RPGPickerInput.TryProcessClick(pickerCamera, ResolvePickerPlaneReference(), out _))
            return;
    }

    Transform ResolvePickerPlaneReference()
    {
        if (pickerPlaneReference != null)
            return pickerPlaneReference;

        if (wheels != null)
        {
            foreach (RPGItemWheel wheel in wheels)
            {
                if (wheel != null)
                    return wheel.transform;
            }
        }

        return transform;
    }

    void AutoAssignWheelsAndBoxes(bool forceRefresh = false)
    {
        var foundWheels = new List<RPGItemWheel>(GetComponentsInChildren<RPGItemWheel>(true));
        foundWheels.Sort((a, b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));

        var foundBoxes = new List<RPGItemBox>(GetComponentsInChildren<RPGItemBox>(true));
        foundBoxes.Sort((a, b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));

        if (forceRefresh || wheels == null || wheels.Length == 0 || HasNullEntry(wheels))
            wheels = foundWheels.ToArray();

        if (forceRefresh || itemBoxes == null || itemBoxes.Length == 0 || HasNullEntry(itemBoxes))
            itemBoxes = foundBoxes.ToArray();
    }

    static bool HasNullEntry<T>(T[] array) where T : class
    {
        if (array == null)
            return true;

        foreach (T entry in array)
        {
            if (entry == null)
                return true;
        }

        return false;
    }

    void WireWheels()
    {
        for (int i = 0; i < wheels.Length; i++)
        {
            if (wheels[i] == null)
                continue;

            int wheelIndex = i;
            wheels[i].Initialize(wheelIndex, IsItemAvailable);
            wheels[i].ItemChosen -= HandleWheelItemChosen;
            wheels[i].ItemChosen += HandleWheelItemChosen;
        }

        for (int i = 0; i < itemBoxes.Length; i++)
        {
            if (itemBoxes[i] != null)
                itemBoxes[i].Initialize(i);
        }
    }

    bool IsItemAvailable(Inventory.ItemType itemType)
    {
        return Inventory.Instance.IsAvailable(itemType);
    }

    void HandleWheelItemChosen(int wheelIndex, Inventory.ItemType itemType)
    {
        if (wheelIndex < 0 || wheelIndex >= itemBoxes.Length || itemBoxes[wheelIndex] == null)
            return;

        if (!TryGetSprite(itemType, out Sprite sprite))
        {
            Debug.LogWarning(
                $"{nameof(RPGItemPicker)}: No sprite assigned for {itemType} in Item Visuals.",
                this);
            return;
        }

        itemBoxes[wheelIndex].SetItem(itemType, sprite);
        ItemSelected?.Invoke(wheelIndex, itemType);

        completedWheelCount++;

        TryCompleteSelection();
    }

    int CountActionableWheels()
    {
        if (wheels == null)
            return 0;

        int count = 0;

        foreach (RPGItemWheel wheel in wheels)
        {
            if (wheel != null && wheel.HasAnyAvailableItem())
                count++;
        }

        return count;
    }

    int ComputeRequiredPlayerSelectionCount()
    {
        int availableItems = Inventory.Instance.CountAvailableItems();
        if (availableItems <= 0)
            return 0;

        int actionableWheels = CountActionableWheels();
        if (actionableWheels <= 0)
            return 0;

        if (availableItems <= 2)
            return Mathf.Min(availableItems, actionableWheels);

        return Mathf.Min(3, actionableWheels);
    }

    void AutoResolveUnavailableWheels()
    {
        if (wheels == null)
            return;

        if (!TryGetSprite(Inventory.ItemType.XSign, out Sprite xSignSprite))
        {
            Debug.LogWarning(
                $"{nameof(RPGItemPicker)}: No sprite assigned for X Sign in Item Visuals.",
                this);
        }

        for (int i = 0; i < wheels.Length; i++)
        {
            RPGItemWheel wheel = wheels[i];
            if (wheel == null || wheel.HasAnyAvailableItem())
                continue;

            wheel.LockWheelWithoutSelection();

            if (i >= itemBoxes.Length || itemBoxes[i] == null || xSignSprite == null)
                continue;

            itemBoxes[i].SetUnavailableItem(Inventory.ItemType.XSign, xSignSprite);
        }
    }

    void TryCompleteSelection()
    {
        if (!IsSelectionActive)
            return;

        if (requiredSelectionCount <= 0 || completedWheelCount >= requiredSelectionCount)
        {
            IsSelectionComplete = true;
            IsSelectionActive = false;
            AllItemSelectionsComplete?.Invoke();
        }
    }
}
