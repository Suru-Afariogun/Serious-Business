using System;
using System.Collections.Generic;
using UnityEngine;

public class RPGTraitWheel : MonoBehaviour
{
    [Header("Wheel")]
    [SerializeField] Transform spinRoot;
    [SerializeField] float spinSpeed = 120f;
    [SerializeField] bool spinEntireWheel;
    [SerializeField] RPGTraitType traitType;
    [Tooltip("Numbers in the order they appear on this wheel's spawners.")]
    [SerializeField] int[] numbersInOrder;
    [Tooltip("Optional. Drag each number spawner point here. RPGNumSpawner is added automatically if missing.")]
    [SerializeField] Transform[] numSpawnerPoints;

    [Header("Number Visuals")]
    [Tooltip("Maps each number value to its sprite. Assign a sprite for every value used in Numbers In Order.")]
    [SerializeField] TraitNumberVisual[] numberVisuals;

    RPGNumSpawner[] numSpawners;
    int wheelIndex = -1;
    bool isSpinning;
    bool isLocked;
    int selectedValue = -1;

    public event Action<int, RPGTraitType, int> NumberChosen;

    public int WheelIndex => wheelIndex;
    public RPGTraitType TraitType => traitType;
    public bool IsLocked => isLocked;
    public int SelectedValue => selectedValue;

    public void Initialize(int index)
    {
        wheelIndex = index;

        if (spinRoot == null)
            spinRoot = transform;

        ResolveNumSpawners();
    }

    public void PopulateWheel(RPGTraitPicker picker)
    {
        ResolveNumSpawners();
        ClearSpawners();

        if (numbersInOrder == null || numSpawners == null)
            return;

        int spawnCount = Mathf.Min(numbersInOrder.Length, numSpawners.Length);

        for (int i = 0; i < spawnCount; i++)
        {
            int value = numbersInOrder[i];
            RPGNumSpawner spawner = numSpawners[i];
            if (spawner == null)
                continue;

            ResolveNumberSprite(value, picker, out Sprite sprite);
            spawner.SpawnNumber(value, sprite, clickable: true, HandleNumberClicked);
        }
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

    public bool HasNumberVisuals => numberVisuals != null && numberVisuals.Length > 0;

    void ResolveNumberSprite(int value, RPGTraitPicker picker, out Sprite sprite)
    {
        if (TryGetNumberSprite(value, out sprite))
            return;

        if (picker != null && picker.TryGetNumberSprite(value, out sprite))
            return;

        sprite = null;
    }

    public void ResetWheel()
    {
        isSpinning = false;
        isLocked = false;
        selectedValue = -1;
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

    void HandleNumberClicked(int value)
    {
        if (isLocked)
            return;

        isSpinning = false;
        isLocked = true;
        selectedValue = value;
        ApplySelectionVisuals(value);
        NumberChosen?.Invoke(wheelIndex, traitType, value);
    }

    void ApplySelectionVisuals(int chosenValue)
    {
        if (numSpawners == null)
            return;

        foreach (RPGNumSpawner spawner in numSpawners)
        {
            if (spawner == null || !spawner.HasSpawnedNumber)
                continue;

            if (spawner.SpawnedValue == chosenValue)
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
        if (spinRoot == null || numSpawnerPoints == null)
            return;

        foreach (Transform point in numSpawnerPoints)
        {
            if (point == null || point == spinRoot)
                continue;

            if (!point.IsChildOf(spinRoot))
                point.SetParent(spinRoot, true);
        }
    }

    void ResolveNumSpawners()
    {
        if (spinRoot == null)
            spinRoot = transform;

        if (numSpawnerPoints != null && numSpawnerPoints.Length > 0)
        {
            var resolved = new List<RPGNumSpawner>(numSpawnerPoints.Length);

            foreach (Transform point in numSpawnerPoints)
            {
                if (point == null)
                    continue;

                resolved.Add(GetOrAddSpawner(point));
            }

            numSpawners = resolved.ToArray();
            return;
        }

        var foundSpawners = new List<RPGNumSpawner>(spinRoot.GetComponentsInChildren<RPGNumSpawner>(true));
        foundSpawners.Sort((a, b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));
        numSpawners = foundSpawners.ToArray();
    }

    static RPGNumSpawner GetOrAddSpawner(Transform point)
    {
        if (!point.TryGetComponent(out RPGNumSpawner spawner))
            spawner = point.gameObject.AddComponent<RPGNumSpawner>();

        return spawner;
    }

    void ClearSpawners()
    {
        if (numSpawners == null)
            return;

        foreach (RPGNumSpawner spawner in numSpawners)
        {
            if (spawner != null)
                spawner.Clear();
        }
    }

    public void RefreshClickColliders()
    {
        if (numSpawners == null)
            return;

        foreach (RPGNumSpawner spawner in numSpawners)
        {
            if (spawner != null)
                spawner.RefreshClickCollider();
        }
    }
}
