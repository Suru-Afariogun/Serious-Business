using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct TraitNumberVisual
{
    public int value;
    public Sprite sprite;
}

public class RPGTraitPicker : MonoBehaviour
{
    [SerializeField] RPGTraitWheel[] wheels = new RPGTraitWheel[3];
    [Header("Number Visuals")]
    [Tooltip("Optional shared sprites for all trait wheels. Per-wheel Number Visuals take priority when assigned.")]
    [SerializeField] TraitNumberVisual[] numberVisuals;
    [SerializeField] Camera pickerCamera;
    [SerializeField] Transform pickerPlaneReference;

    public event Action<int, RPGTraitType, int> TraitPointsSelected;
    public event Action AllTraitSelectionsComplete;

    public bool IsSelectionComplete { get; private set; }
    public bool IsSelectionActive { get; private set; }

    int completedWheelCount;

    public void ResetPicker()
    {
        IsSelectionComplete = false;
        IsSelectionActive = false;
        completedWheelCount = 0;

        foreach (RPGTraitWheel wheel in wheels)
        {
            if (wheel != null)
                wheel.ResetWheel();
        }
    }

    public void BeginSelection()
    {
        AutoAssignWheels(forceRefresh: true);
        WireWheels();

        ResetPicker();
        IsSelectionActive = true;

        foreach (RPGTraitWheel wheel in wheels)
        {
            if (wheel == null)
                continue;

            wheel.PopulateWheel(this);
            wheel.StartSpinning();
        }

        if (!HasAnyNumberVisuals())
        {
            Debug.LogWarning(
                $"{nameof(RPGTraitPicker)}: Number Visuals is empty. Assign number sprites on each Trait Wheel or on Trait Picker.",
                this);
        }
    }

    bool HasAnyNumberVisuals()
    {
        if (numberVisuals != null && numberVisuals.Length > 0)
            return true;

        foreach (RPGTraitWheel wheel in wheels)
        {
            if (wheel != null && wheel.HasNumberVisuals)
                return true;
        }

        return false;
    }

    public void EndSelection()
    {
        IsSelectionActive = false;
    }

    public bool TryGetNumberSprite(int value, out Sprite sprite)
    {
        if (numberVisuals != null)
        {
            foreach (TraitNumberVisual visual in numberVisuals)
            {
                if (visual.value == value && visual.sprite != null)
                {
                    sprite = visual.sprite;
                    return true;
                }
            }
        }

        sprite = null;
        return false;
    }

    void Awake()
    {
        AutoAssignWheels(forceRefresh: true);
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

        foreach (RPGTraitWheel wheel in wheels)
        {
            if (wheel != null)
                wheel.RefreshClickColliders();
        }
    }

    void Update()
    {
        if (!IsSelectionActive)
            return;

        TryHandleClick();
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

    void TryHandleClick()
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
            foreach (RPGTraitWheel wheel in wheels)
            {
                if (wheel != null)
                    return wheel.transform;
            }
        }

        return transform;
    }

    void AutoAssignWheels(bool forceRefresh = false)
    {
        var foundWheels = new List<RPGTraitWheel>(GetComponentsInChildren<RPGTraitWheel>(true));
        foundWheels.Sort((a, b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));

        if (forceRefresh || wheels == null || wheels.Length == 0 || HasNullEntry(wheels))
            wheels = foundWheels.ToArray();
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
            wheels[i].Initialize(wheelIndex);
            wheels[i].NumberChosen -= HandleWheelNumberChosen;
            wheels[i].NumberChosen += HandleWheelNumberChosen;
        }
    }

    void HandleWheelNumberChosen(int wheelIndex, RPGTraitType traitType, int value)
    {
        RPGTraitPoints.Instance.SetPoints(traitType, value);
        TraitPointsSelected?.Invoke(wheelIndex, traitType, value);

        completedWheelCount++;

        if (completedWheelCount >= wheels.Length && wheels.Length > 0)
        {
            IsSelectionComplete = true;
            IsSelectionActive = false;
            AllTraitSelectionsComplete?.Invoke();
        }
    }
}
