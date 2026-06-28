using System;
using TMPro;
using UnityEngine;

public class RPGNumSpawner : MonoBehaviour, IRPGPickerClickable
{
    [SerializeField] float displayScale = 1f;
    [SerializeField] int sortingOrderOffset = 2;
    [SerializeField] float textFontSize = 4f;
    [SerializeField] float clickBoundsPadding = 0.2f;

    GameObject spawnedObject;
    int spawnedValue;
    Action<int> clickCallback;
    Collider2D spawnedCollider;
    Sprite spawnedSprite;
    bool spawnedUsesText;
    bool clickEnabled;

    public int SpawnedValue => spawnedValue;
    public bool HasSpawnedNumber => spawnedObject != null;
    public bool IsClickEnabled => clickEnabled && HasSpawnedNumber;

    public void SpawnNumber(
        int value,
        Sprite sprite,
        bool clickable,
        Action<int> onClicked,
        float scaleOverride = 0f)
    {
        Clear();

        spawnedValue = value;
        clickCallback = onClicked;
        spawnedSprite = sprite;
        spawnedUsesText = sprite == null;

        float scale = scaleOverride > 0f ? scaleOverride : displayScale;

        spawnedObject = new GameObject($"Num_{value}");
        Transform numberTransform = spawnedObject.transform;
        numberTransform.SetParent(transform, false);
        numberTransform.localPosition = Vector3.zero;
        numberTransform.localRotation = Quaternion.identity;
        numberTransform.localScale = Vector3.one * scale;

        if (sprite != null)
        {
            SpriteRenderer spriteRenderer = spawnedObject.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            spriteRenderer.sortingOrder = GetBaseSortingOrder() + sortingOrderOffset;

            spawnedCollider = RPGPickerColliderBuilder.ApplySpriteCollider(
                spawnedObject,
                sprite,
                clickBoundsPadding);
        }
        else
        {
            TextMeshPro text = spawnedObject.AddComponent<TextMeshPro>();
            text.text = value.ToString();
            text.fontSize = textFontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.sortingOrder = GetBaseSortingOrder() + sortingOrderOffset;

            spawnedCollider = RPGPickerColliderBuilder.ApplyTextCollider(
                spawnedObject,
                text,
                clickBoundsPadding);
        }

        spawnedObject.AddComponent<RPGPickerClickProxy>().Initialize(this);
        SetSelectable(clickable);
    }

    public void RefreshClickCollider()
    {
        if (!HasSpawnedNumber || spawnedObject == null)
            return;

        if (spawnedUsesText)
        {
            if (!spawnedObject.TryGetComponent(out TextMeshPro text))
                return;

            text.ForceMeshUpdate();
            spawnedCollider = RPGPickerColliderBuilder.ApplyTextCollider(
                spawnedObject,
                text,
                clickBoundsPadding);
        }
        else if (spawnedSprite != null)
        {
            spawnedCollider = RPGPickerColliderBuilder.ApplySpriteCollider(
                spawnedObject,
                spawnedSprite,
                clickBoundsPadding);
        }

        if (!spawnedObject.TryGetComponent(out RPGPickerClickProxy _))
            spawnedObject.AddComponent<RPGPickerClickProxy>().Initialize(this);

        if (spawnedCollider != null)
            spawnedCollider.enabled = clickEnabled;
    }

    public void NotifyPickerClick()
    {
        if (!IsClickEnabled)
            return;

        clickCallback?.Invoke(spawnedValue);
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

        if (spawnedObject.TryGetComponent(out TextMeshPro text))
            text.color = color;
    }

    public void Clear()
    {
        spawnedValue = 0;
        clickCallback = null;
        clickEnabled = false;
        spawnedCollider = null;
        spawnedSprite = null;
        spawnedUsesText = false;

        if (spawnedObject != null)
        {
            Destroy(spawnedObject);
            spawnedObject = null;
        }
    }

    int GetBaseSortingOrder()
    {
        if (TryGetComponent(out SpriteRenderer ownRenderer))
            return ownRenderer.sortingOrder;

        SpriteRenderer parentRenderer = GetComponentInParent<SpriteRenderer>();
        return parentRenderer != null ? parentRenderer.sortingOrder : 0;
    }
}
