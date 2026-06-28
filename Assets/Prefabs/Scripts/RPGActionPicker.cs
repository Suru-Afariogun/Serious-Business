using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum RPGActionType
{
    Sell,
    Distract,
    Ignore,
    Charm,
    Joke,
    Stare
}

enum ActionFlowState
{
    Ready,
    AwaitingSellItem,
    AwaitingDistractItem,
    TraitFollowUp
}

[Serializable]
public struct RPGActionButtonBinding
{
    public RPGActionType actionType;
    public Button button;
}

public class RPGActionPicker : MonoBehaviour
{
    static readonly Color ButtonEnabledColor = Color.white;
    static readonly Color ButtonDarkDisabledColor = new(0.35f, 0.35f, 0.35f, 0.55f);

    [Header("Item Pockets")]
    [SerializeField] RPGItemPocket[] itemPockets = new RPGItemPocket[3];
    [SerializeField] float pocketGrowDuration = 0.4f;
    [SerializeField] float pocketGrowStagger = 0.12f;

    [Header("Action Buttons")]
    [SerializeField] RPGActionButtonBinding[] actionButtons = new RPGActionButtonBinding[3];
    [SerializeField] float buttonGrowDuration = 0.4f;
    [SerializeField] float buttonGrowStagger = 0.12f;

    [Header("Instruction Text")]
    [SerializeField] RPGGrowReveal instructionTextBoxReveal;
    [SerializeField] float textBoxGrowDuration = 0.4f;
    [SerializeField] RPGInstructionText instructionText;

    [Header("RPG Suru")]
    [SerializeField] RPGSuru rpgSuru;

    [Header("Transitions")]
    [SerializeField] float saleSuccessDelay = 0.3f;
    [SerializeField] float switchModeDelay = 0.5f;
    [SerializeField] float returnFadeDuration = 0.5f;

    [Header("Input")]
    [SerializeField] Camera pickerCamera;
    [SerializeField] Transform pickerPlaneReference;

    RPGItemPicker itemPicker;
    ActionFlowState flowState = ActionFlowState.Ready;
    bool isActive;
    bool inputLocked;
    bool outOfItems;
    int rejectedSaleAttempts;
    readonly Dictionary<Button, (string label, RPGActionType actionType)> primaryButtonLabels = new();

    public bool IsActive => isActive;

    public event Action<RPGActionType> ActionChosen;
    public event Action<int, Inventory.ItemType> PocketItemUsed;

    public void BeginActionPhase(RPGItemPicker sourceItemPicker)
    {
        itemPicker = sourceItemPicker;
        flowState = ActionFlowState.Ready;
        rejectedSaleAttempts = 0;
        outOfItems = itemPicker != null && itemPicker.ItemPickerSkipped;
        AutoAssignReferences(forceRefresh: true);
        WireButtons();
        CachePrimaryButtonLabels();
        ResolvePickerCamera();
        HideActionUiImmediate();
        SetButtonsDarkDisabled(true);
        SetPocketItemsSelectable(false);
        isActive = true;
        inputLocked = true;

        if (instructionText != null)
            instructionText.ShowImmediate(string.Empty);
    }

    public IEnumerator PlayIntroAndRevealPockets()
    {
        yield return PopulateAndGrowPockets();
        yield return GrowInstructionTextBox();
        yield return GrowActionButtons();

        if (instructionText != null)
        {
            instructionText.ShowTyped(RPGEnemyDialogue.OpeningMessage);
            yield return WaitForInstructionText();

            string intro = outOfItems
                ? RPGEnemyDialogue.OutOfItemsMessage
                : RPGEnemyDialogue.GetIntroMessage(GetCurrentEnemyName());

            instructionText.ShowTyped(intro);
        }

        yield return WaitForInstructionText();

        inputLocked = false;
        SetButtonsNormalEnabled(true);
    }

    public void EndActionPhase()
    {
        isActive = false;
        inputLocked = true;
        flowState = ActionFlowState.Ready;
        SetButtonsDarkDisabled(true);
        SetPocketItemsSelectable(false);
        ClearPocketHovers();
        UnwireButtons();
    }

    void Awake()
    {
        AutoAssignReferences(forceRefresh: true);
        WireButtons();
        ResolvePickerCamera();
        HideActionUiImmediate();
        SetButtonsDarkDisabled(true);
        SetPocketItemsSelectable(false);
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
        if (itemPockets == null)
            return;

        foreach (RPGItemPocket pocket in itemPockets)
        {
            if (pocket != null)
                pocket.RefreshClickCollider();
        }
    }

    void Update()
    {
        if (!isActive)
            return;

        if (IsAwaitingPocketItem())
        {
            UpdatePocketItemHover();
            TryHandlePocketClick();
            return;
        }

        if (inputLocked)
        {
            if (instructionText != null && instructionText.IsTyping && RPGPickerInput.WasPrimaryClickThisFrame())
                instructionText.SkipToEnd();

            return;
        }

        if (instructionText != null && instructionText.IsTyping && RPGPickerInput.WasPrimaryClickThisFrame())
        {
            instructionText.SkipToEnd();
            return;
        }

        TryHandlePocketClick();
    }

    bool IsAwaitingPocketItem()
    {
        return flowState == ActionFlowState.AwaitingSellItem ||
               flowState == ActionFlowState.AwaitingDistractItem;
    }

    void UpdatePocketItemHover()
    {
        if (pickerCamera == null)
            ResolvePickerCamera();

        RPGPickerInput.TryGetHoveredTarget(pickerCamera, ResolvePickerPlaneReference(), out IRPGPickerClickable hovered);

        if (itemPockets == null)
            return;

        foreach (RPGItemPocket pocket in itemPockets)
        {
            if (pocket == null)
                continue;

            pocket.SetItemHovered(pocket.OwnsClickable(hovered));
        }
    }

    void ClearPocketHovers()
    {
        if (itemPockets == null)
            return;

        foreach (RPGItemPocket pocket in itemPockets)
        {
            if (pocket != null)
                pocket.SetItemHovered(false);
        }
    }

    void TryHandlePocketClick()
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

        if (itemPockets != null)
        {
            foreach (RPGItemPocket pocket in itemPockets)
            {
                if (pocket?.ItemSpawner != null)
                    return pocket.ItemSpawner.transform;
            }
        }

        return transform;
    }

    IEnumerator PopulateAndGrowPockets()
    {
        if (itemPockets == null || itemPockets.Length == 0)
            yield break;

        bool showEmptySlotPlaceholders = itemPicker != null &&
            (itemPicker.ItemPickerSkipped || itemPicker.RequiredSelectionCount <= 2);

        Sprite unavailableSprite = null;
        if (itemPicker != null)
            itemPicker.TryGetSprite(Inventory.ItemType.XSign, out unavailableSprite);

        for (int i = 0; i < itemPockets.Length; i++)
        {
            RPGItemPocket pocket = itemPockets[i];
            if (pocket == null)
                continue;

            pocket.Initialize(i);

            if (itemPicker != null && itemPicker.IsBoxUnavailable(i) &&
                itemPicker.TryGetSprite(Inventory.ItemType.XSign, out Sprite unavailableSlotSprite))
            {
                pocket.SetUnavailablePlaceholder(unavailableSlotSprite);
            }
            else if (itemPicker != null &&
                itemPicker.TryGetChosenItem(i, out Inventory.ItemType itemType, out Sprite sprite))
            {
                pocket.SetItem(itemType, sprite, clickable: false, HandlePocketItemClicked);
            }
            else if (showEmptySlotPlaceholders && unavailableSprite != null)
            {
                pocket.SetUnavailablePlaceholder(unavailableSprite);
            }
        }

        for (int i = 0; i < itemPockets.Length; i++)
        {
            RPGItemPocket pocket = itemPockets[i];
            if (pocket == null)
                continue;

            yield return pocket.GrowIntoView(pocketGrowDuration);

            if (pocketGrowStagger > 0f && i < itemPockets.Length - 1)
                yield return new WaitForSecondsRealtime(pocketGrowStagger);
        }

        yield return null;
        Canvas.ForceUpdateCanvases();
        RefreshClickTargetsAfterDisplayChange();
    }

    IEnumerator WaitForInstructionText()
    {
        if (instructionText == null)
            yield break;

        yield return instructionText.WaitUntilFinishedTyping();
    }

    void HandlePocketItemClicked(Inventory.ItemType itemType)
    {
        if (!isActive)
            return;

        if (flowState == ActionFlowState.AwaitingSellItem)
        {
            StartCoroutine(CompleteSell(itemType));
            return;
        }

        if (flowState == ActionFlowState.AwaitingDistractItem)
        {
            if (ShouldShowExhaustedDistractMessage(itemType))
            {
                StartCoroutine(ShowDistractExhaustedMessage(itemType));
                return;
            }

            StartCoroutine(CompleteDistract(itemType));
        }
    }

    void HandleActionButton(RPGActionType actionType)
    {
        if (!isActive || inputLocked)
            return;

        GoodBeepSound.Play();
        ActionChosen?.Invoke(actionType);

        switch (actionType)
        {
            case RPGActionType.Sell:
                EnterAwaitingSellItem();
                break;
            case RPGActionType.Distract:
                EnterAwaitingDistractItem();
                break;
            case RPGActionType.Ignore:
                StartCoroutine(IgnoreEnemyRoutine());
                break;
            case RPGActionType.Charm:
                StartCoroutine(CharmRoutine());
                break;
            case RPGActionType.Joke:
                StartCoroutine(JokeRoutine());
                break;
            case RPGActionType.Stare:
                StartCoroutine(StareRoutine());
                break;
        }
    }

    void EnterAwaitingSellItem()
    {
        flowState = ActionFlowState.AwaitingSellItem;
        SetButtonsDarkDisabled(true);
        SetPocketItemsSelectableForSell(true);
        ClearPocketHovers();
    }

    void EnterAwaitingDistractItem()
    {
        ClearPocketHovers();

        if (HasAnySelectableDistractItem())
        {
            flowState = ActionFlowState.AwaitingDistractItem;
            SetButtonsDarkDisabled(true);
            SetPocketItemsSelectableForDistract(true);
            return;
        }

        if (HasAnyExhaustedDistractPocket())
            StartCoroutine(ShowDistractExhaustedPromptThenTraitFollowUp());
        else
            ApplyTraitFollowUpLabels();
    }

    bool HasAnyExhaustedDistractPocket()
    {
        if (itemPockets == null)
            return false;

        foreach (RPGItemPocket pocket in itemPockets)
        {
            if (pocket != null && ShouldShowExhaustedDistractMessage(pocket.CurrentItemType, pocket))
                return true;
        }

        return false;
    }

    bool HasAnySelectableDistractItem()
    {
        if (itemPockets == null)
            return false;

        foreach (RPGItemPocket pocket in itemPockets)
        {
            if (pocket != null && CanSelectPocketForDistract(pocket))
                return true;
        }

        return false;
    }

    void CachePrimaryButtonLabels()
    {
        primaryButtonLabels.Clear();

        if (actionButtons == null)
            return;

        foreach (RPGActionButtonBinding binding in actionButtons)
        {
            if (binding.button == null)
                continue;

            TMP_Text label = binding.button.GetComponentInChildren<TMP_Text>(true);
            string text = label != null ? label.text : binding.actionType.ToString();
            primaryButtonLabels[binding.button] = (text, binding.actionType);
        }
    }

    void ApplyTraitFollowUpLabels()
    {
        flowState = ActionFlowState.TraitFollowUp;
        SetPocketItemsSelectable(false);

        if (actionButtons == null)
            return;

        foreach (RPGActionButtonBinding binding in actionButtons)
        {
            if (binding.button == null)
                continue;

            if (!primaryButtonLabels.TryGetValue(binding.button, out var primary))
                primary = (binding.actionType.ToString(), binding.actionType);

            switch (primary.actionType)
            {
                case RPGActionType.Sell:
                    SetActionButtonLabel(binding.button, "Charm", RPGActionType.Charm);
                    break;
                case RPGActionType.Distract:
                    SetActionButtonLabel(binding.button, "Joke", RPGActionType.Joke);
                    break;
                case RPGActionType.Ignore:
                    SetActionButtonLabel(binding.button, "Stare", RPGActionType.Stare);
                    break;
            }
        }

        SetButtonsNormalEnabled(true);
        WireButtons();
    }

    void RestorePrimaryActionLabels()
    {
        flowState = ActionFlowState.Ready;

        if (actionButtons == null)
            return;

        foreach (RPGActionButtonBinding binding in actionButtons)
        {
            if (binding.button == null)
                continue;

            if (!primaryButtonLabels.TryGetValue(binding.button, out var primary))
                continue;

            SetActionButtonLabel(binding.button, primary.label, primary.actionType);
        }

        WireButtons();
    }

    void SetActionButtonLabel(Button button, string label, RPGActionType actionType)
    {
        if (actionButtons == null || button == null)
            return;

        for (int i = 0; i < actionButtons.Length; i++)
        {
            if (actionButtons[i].button != button)
                continue;

            actionButtons[i].actionType = actionType;

            TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
            if (text != null)
                text.text = label;

            return;
        }
    }

    void SetPocketItemsSelectableForSell(bool selectable)
    {
        ApplyPocketSelectFilter(selectable, CanSelectPocketForSell);
    }

    void SetPocketItemsSelectableForDistract(bool selectable)
    {
        ApplyPocketSelectFilter(selectable, CanInteractPocketForDistract);
    }

    void SetPocketItemsSelectable(bool selectable)
    {
        ApplyPocketSelectFilter(selectable, pocket => selectable && pocket.HasItem && !pocket.IsUnavailableSlot);
    }

    void ApplyPocketSelectFilter(bool selectable, Func<RPGItemPocket, bool> canSelect)
    {
        if (itemPockets == null)
            return;

        foreach (RPGItemPocket pocket in itemPockets)
        {
            if (pocket == null)
                continue;

            pocket.SetItemsSelectable(selectable && canSelect(pocket));
        }
    }

    bool CanSelectPocketForSell(RPGItemPocket pocket)
    {
        return pocket.HasItem &&
               !pocket.IsUnavailableSlot &&
               Inventory.Instance.CanUseItem(pocket.CurrentItemType);
    }

    bool CanSelectPocketForDistract(RPGItemPocket pocket)
    {
        return pocket.HasItem &&
               !pocket.IsUnavailableSlot &&
               Inventory.Instance.CanUseItemForDistract(pocket.CurrentItemType) &&
               RPGEnemyItemPreferences.CanDistractWith(pocket.CurrentItemType);
    }

    bool CanInteractPocketForDistract(RPGItemPocket pocket)
    {
        if (!pocket.HasItem || pocket.IsUnavailableSlot)
            return false;

        if (CanSelectPocketForDistract(pocket))
            return true;

        return ShouldShowExhaustedDistractMessage(pocket.CurrentItemType, pocket);
    }

    static bool ShouldShowExhaustedDistractMessage(Inventory.ItemType itemType, RPGItemPocket pocket = null)
    {
        if (pocket != null && (!pocket.HasItem || pocket.IsUnavailableSlot))
            return false;

        return RPGEnemyItemPreferences.CanDistractWith(itemType) &&
               Inventory.Instance.HasExhaustedDistractUses(itemType);
    }

    IEnumerator CompleteSell(Inventory.ItemType itemType)
    {
        inputLocked = true;
        flowState = ActionFlowState.Ready;
        SetPocketItemsSelectable(false);
        ClearPocketHovers();

        string enemyName = GetCurrentEnemyName();
        string itemName = Inventory.GetDisplayName(itemType);

        if (!RPGEnemyItemPreferences.WillAcceptSale(enemyName, itemType))
        {
            rejectedSaleAttempts++;

            if (rejectedSaleAttempts >= 2)
            {
                yield return HandleSecondRejectedSale(enemyName, itemName);
                yield break;
            }

            if (instructionText != null)
                yield return instructionText.ShowTypedLines(
                    RPGEnemyDialogue.GetRejectedSaleLines(enemyName, itemName));

            BadBeepSound.Play();
            yield return PlaySuruFailReaction();

            inputLocked = false;
            SetButtonsNormalEnabled(true);
            yield break;
        }

        float bonusSeconds = RPGEnemyItemPreferences.GetSellTimeBonus(enemyName, itemType);
        PlatformerSession.Instance.AddClockBonus(bonusSeconds);

        int pocketIndex = FindPocketIndex(itemType);
        if (Inventory.Instance.TryUseItem(itemType) && pocketIndex >= 0)
            PocketItemUsed?.Invoke(pocketIndex, itemType);

        if (instructionText != null)
            instructionText.ShowTyped("Sale successful!");

        GoodBeepSound.Play();
        yield return WaitForInstructionText();
        yield return PlaySuruSuccessReaction();

        if (bonusSeconds > 0f)
            yield return ShowClockChangeMessage(bonusSeconds);

        yield return new WaitForSecondsRealtime(saleSuccessDelay);

        EndActionPhase();
        PlatformerSession.Instance.CompleteEncounterSatisfied(returnFadeDuration, itemType);
    }

    IEnumerator CompleteDistract(Inventory.ItemType itemType)
    {
        inputLocked = true;
        flowState = ActionFlowState.Ready;
        SetPocketItemsSelectable(false);
        ClearPocketHovers();

        if (!RPGEnemyItemPreferences.CanDistractWith(itemType))
        {
            BadBeepSound.Play();
            yield return PlaySuruFailReaction();
            inputLocked = false;
            SetButtonsNormalEnabled(true);
            yield break;
        }

        int pocketIndex = FindPocketIndex(itemType);
        if (!Inventory.Instance.TryRecordDistractUse(itemType))
        {
            if (ShouldShowExhaustedDistractMessage(itemType))
                yield return ShowDistractExhaustedMessageRoutine(itemType);
            else
            {
                BadBeepSound.Play();
                yield return PlaySuruFailReaction();
            }

            inputLocked = false;
            SetButtonsNormalEnabled(true);
            yield break;
        }

        if (pocketIndex >= 0 && !Inventory.Instance.IsAvailable(itemType))
            PocketItemUsed?.Invoke(pocketIndex, itemType);

        string enemyName = GetCurrentEnemyName();

        if (instructionText != null)
        {
            if (itemType == Inventory.ItemType.Bomb)
                yield return ShowBombDistractLines(enemyName);
            else
                yield return instructionText.ShowTypedLines(
                    RPGEnemyDialogue.GetDistractLines(enemyName, itemType));
        }

        if (!Inventory.Instance.IsAvailable(itemType) && instructionText != null)
        {
            yield return instructionText.ShowTypedLines(
                RPGEnemyDialogue.GetDistractDepletedLines(itemType));
        }

        yield return PlaySuruSuccessReaction();
        GoodBeepSound.Play();
        yield return new WaitForSecondsRealtime(switchModeDelay);

        EndActionPhase();
        PlatformerSession.Instance.CompleteEncounterDistracted(returnFadeDuration);
    }

    IEnumerator IgnoreEnemyRoutine()
    {
        inputLocked = true;
        flowState = ActionFlowState.Ready;
        SetButtonsDarkDisabled(true);
        SetPocketItemsSelectable(false);
        ClearPocketHovers();

        BadBeepSound.Play();
        PlatformerSession.Instance.AddClockPenalty(5f);

        if (instructionText != null)
        {
            yield return instructionText.ShowTypedLines(
                RPGEnemyDialogue.GetIgnoreLines(GetCurrentEnemyName()));
        }

        yield return PlaySuruFailReaction();

        yield return ShowClockChangeMessage(-5f);
        yield return new WaitForSecondsRealtime(switchModeDelay);

        EndActionPhase();
        PlatformerSession.Instance.BeginReturnToPlatformer(returnFadeDuration);
    }

    IEnumerator CharmRoutine()
    {
        inputLocked = true;
        SetButtonsDarkDisabled(true);
        SetPocketItemsSelectable(false);
        ClearPocketHovers();

        string enemyName = GetCurrentEnemyName();
        int playerCharm = GetPlayerCharm();
        int enemyCharm = GetEnemyCharm();

        if (instructionText != null)
        {
            instructionText.ShowTyped($"You told {enemyName} they looked amazing");
            yield return WaitForInstructionText();
        }

        if (playerCharm >= enemyCharm)
        {
            if (instructionText != null)
            {
                yield return instructionText.ShowTypedLines(new[]
                {
                    $"{enemyName} liked your comment",
                    "They let you go"
                });
            }

            yield return PlaySuruSuccessReaction();
            yield return FinishAndSwitchDistracted();
            yield break;
        }

        if (instructionText != null)
        {
            yield return instructionText.ShowTypedLines(new[]
            {
                $"{enemyName} thinks you are trying to lie your way out of this",
                "They don't trust you"
            });
        }

        yield return PlaySuruFailReaction();
        BadBeepSound.Play();
        RestorePrimaryActionLabels();
        inputLocked = false;
        SetButtonsNormalEnabled(true);
    }

    IEnumerator JokeRoutine()
    {
        inputLocked = true;
        SetButtonsDarkDisabled(true);
        SetPocketItemsSelectable(false);
        ClearPocketHovers();

        string enemyName = GetCurrentEnemyName();
        string playerInput = string.Empty;

        if (instructionText != null)
        {
            instructionText.ShowImmediate(string.Empty);
            yield return instructionText.CollectPlayerTextInput();
            playerInput = instructionText.LastCollectedInput;

            instructionText.ShowTyped($"You asked {enemyName} {playerInput}");
            yield return WaitForInstructionText();
            yield return instructionText.WaitForPlayerConfirm();

            instructionText.ShowTyped($"{enemyName} asked why?");
            yield return WaitForInstructionText();
            yield return instructionText.WaitForPlayerConfirm();

            instructionText.ShowTyped($"because {playerInput}");
            yield return WaitForInstructionText();
            yield return instructionText.WaitForPlayerConfirm();
        }

        int playerWit = GetPlayerWit();
        int enemyGoof = GetEnemyGoof();

        if (playerWit >= enemyGoof)
        {
            if (instructionText != null)
            {
                yield return instructionText.ShowTypedLines(new[]
                {
                    $"{enemyName} is laughing very hard",
                    "~(was the joke really that good)~",
                    "You kept moving"
                });
            }

            yield return PlaySuruSuccessReaction();
            yield return FinishAndSwitchDistracted();
            yield break;
        }

        if (instructionText != null)
        {
            yield return instructionText.ShowTypedLines(new[]
            {
                $"{enemyName} thinks your jokes are worse than bad breath",
                $"{enemyName} walked away in dissapointment"
            });
        }

        yield return PlaySuruFailReaction();
        BadBeepSound.Play();
        yield return FinishAndReturnWithPenalty(5f);
    }

    IEnumerator StareRoutine()
    {
        inputLocked = true;
        SetButtonsDarkDisabled(true);
        SetPocketItemsSelectable(false);
        ClearPocketHovers();

        string enemyName = GetCurrentEnemyName();
        int playerGrit = GetPlayerGrit();
        int enemySmarts = GetEnemySmarts();

        if (instructionText != null)
        {
            instructionText.ShowTyped($" You stared into {enemyName}'s eyes");
            yield return WaitForInstructionText();
        }

        if (playerGrit >= enemySmarts)
        {
            if (instructionText != null)
            {
                yield return instructionText.ShowTypedLines(new[]
                {
                    $"{enemyName} is scared",
                    $"{enemyName} ran away"
                });
            }

            yield return PlaySuruSuccessReaction();
            yield return FinishAndSwitchDistracted();
            yield break;
        }

        if (instructionText != null)
        {
            yield return instructionText.ShowTypedLines(new[]
            {
                $"{enemyName} stares back",
                "You are unsetteled",
                "You run in fear"
            });
        }

        yield return PlaySuruFailReaction();
        BadBeepSound.Play();
        yield return FinishAndReturnWithPenalty(3f);
    }

    IEnumerator FinishAndSwitchDistracted()
    {
        GoodBeepSound.Play();
        yield return new WaitForSecondsRealtime(switchModeDelay);
        EndActionPhase();
        PlatformerSession.Instance.CompleteEncounterDistracted(returnFadeDuration);
    }

    IEnumerator FinishAndReturnWithPenalty(float penaltySeconds)
    {
        PlatformerSession.Instance.AddClockPenalty(penaltySeconds);
        yield return ShowClockChangeMessage(-penaltySeconds);
        yield return new WaitForSecondsRealtime(switchModeDelay);
        EndActionPhase();
        PlatformerSession.Instance.BeginReturnToPlatformer(returnFadeDuration);
    }

    IEnumerator ShowDistractExhaustedMessage(Inventory.ItemType itemType)
    {
        inputLocked = true;
        flowState = ActionFlowState.Ready;
        SetPocketItemsSelectable(false);
        ClearPocketHovers();

        yield return ShowDistractExhaustedMessageRoutine(itemType);

        inputLocked = false;
        SetButtonsNormalEnabled(true);
    }

    IEnumerator ShowDistractExhaustedPromptThenTraitFollowUp()
    {
        inputLocked = true;
        flowState = ActionFlowState.Ready;
        SetPocketItemsSelectable(false);
        ClearPocketHovers();

        Inventory.ItemType? exhaustedItemType = FindFirstExhaustedDistractPocketItemType();
        if (exhaustedItemType.HasValue)
            yield return ShowDistractExhaustedMessageRoutine(exhaustedItemType.Value);
        else if (instructionText != null)
        {
            yield return instructionText.ShowTypedLines(RPGEnemyDialogue.GetExhaustedDistractLinesGeneric());
            BadBeepSound.Play();
            yield return PlaySuruFailReaction();
        }

        inputLocked = false;
        ApplyTraitFollowUpLabels();
    }

    IEnumerator ShowDistractExhaustedMessageRoutine(Inventory.ItemType itemType)
    {
        if (instructionText == null)
            yield break;

        yield return instructionText.ShowTypedLines(RPGEnemyDialogue.GetExhaustedDistractLines(itemType));
        BadBeepSound.Play();
        yield return PlaySuruFailReaction();
    }

    Inventory.ItemType? FindFirstExhaustedDistractPocketItemType()
    {
        if (itemPockets == null)
            return null;

        foreach (RPGItemPocket pocket in itemPockets)
        {
            if (pocket != null && ShouldShowExhaustedDistractMessage(pocket.CurrentItemType, pocket))
                return pocket.CurrentItemType;
        }

        return null;
    }

    IEnumerator ShowBombDistractLines(string enemyName)
    {
        IReadOnlyList<string> lines = RPGEnemyDialogue.GetDistractLines(enemyName, Inventory.ItemType.Bomb);
        RPGSuru suru = ResolveRpgSuru();

        for (int i = 0; i < lines.Count; i++)
        {
            string line = lines[i];

            if (RPGEnemyDialogue.IsBombDistractBoomLine(line))
            {
                BadBeepSound.BeginLoop();

                if (suru != null)
                    yield return suru.PlayBombFailShakeDuring(ShowInstructionLine(line));
                else
                    yield return ShowInstructionLine(line);

                BadBeepSound.EndLoop();
                continue;
            }

            instructionText.ShowTyped(line);
            yield return WaitForInstructionText();

            if (i < lines.Count - 1)
                yield return new WaitForSecondsRealtime(instructionText.PauseBetweenLines);
        }
    }

    IEnumerator ShowInstructionLine(string line)
    {
        instructionText.ShowTyped(line);
        yield return WaitForInstructionText();
    }

    IEnumerator ShowClockChangeMessage(float deltaSeconds)
    {
        if (instructionText == null || Mathf.Approximately(deltaSeconds, 0f))
            yield break;

        string message = deltaSeconds > 0f
            ? RPGEnemyDialogue.GetClockBonusMessage(deltaSeconds)
            : RPGEnemyDialogue.GetClockPenaltyMessage(Mathf.Abs(deltaSeconds));

        if (string.IsNullOrEmpty(message))
            yield break;

        instructionText.ShowTyped(message);
        yield return WaitForInstructionText();
    }

    IEnumerator HandleSecondRejectedSale(string enemyName, string itemName)
    {
        string enemyTypeId = GetCurrentEnemyName();

        if (IsEnemyType(enemyTypeId, "Place Holder Dude"))
        {
            if (instructionText != null)
            {
                yield return instructionText.ShowTypedLines(
                    RPGEnemyDialogue.GetPlaceHolderSecondRejectLines());
            }

            yield return PlaySuruFailReaction();
            yield return new WaitForSecondsRealtime(switchModeDelay);

            EndActionPhase();
            GoodBeepSound.Play();
            PlatformerSession.Instance.CompleteEncounterPlaceHolderReject(returnFadeDuration);
            yield break;
        }

        if (instructionText != null)
        {
            if (IsEnemyType(enemyTypeId, "Apple Gal"))
            {
                instructionText.ShowTyped(RPGEnemyDialogue.AppleGalSecondRejectMessage);
                yield return WaitForInstructionText();
            }
            else if (IsEnemyType(enemyTypeId, "Cone Kid"))
            {
                instructionText.ShowTyped(RPGEnemyDialogue.ConeKidSecondRejectMessage);
                yield return WaitForInstructionText();
            }
            else
            {
                yield return instructionText.ShowTypedLines(
                    RPGEnemyDialogue.GetRejectedSaleLines(enemyName, itemName));
            }
        }

        yield return PlaySuruFailReaction();
        BadBeepSound.Play();

        inputLocked = false;
        SetButtonsNormalEnabled(true);
    }

    static bool IsEnemyType(string enemyTypeId, string expectedTypeId)
    {
        return !string.IsNullOrWhiteSpace(enemyTypeId) &&
               enemyTypeId.Equals(expectedTypeId, StringComparison.OrdinalIgnoreCase);
    }

    IEnumerator PlaySuruFailReaction()
    {
        RPGSuru suru = ResolveRpgSuru();
        if (suru == null)
            yield break;

        yield return suru.PlayFailReaction();
    }

    IEnumerator PlaySuruSuccessReaction()
    {
        RPGSuru suru = ResolveRpgSuru();
        if (suru == null)
            yield break;

        yield return suru.PlaySuccessReaction();
    }

    RPGSuru ResolveRpgSuru()
    {
        if (rpgSuru != null)
            return rpgSuru;

        return RPGSuru.GetActive();
    }

    static int GetPlayerCharm()
    {
        return RPGTraitPoints.Instance.GetPoints(RPGTraitType.Charm);
    }

    static int GetPlayerWit()
    {
        return RPGTraitPoints.Instance.GetPoints(RPGTraitType.Wit);
    }

    static int GetPlayerGrit()
    {
        return RPGTraitPoints.Instance.GetPoints(RPGTraitType.Grit);
    }

    static int GetEnemyCharm()
    {
        RPGEnemyStats stats = RPGEnemyStats.GetActive();
        return stats != null ? stats.Charm : 0;
    }

    static int GetEnemyGoof()
    {
        RPGEnemyStats stats = RPGEnemyStats.GetActive();
        return stats != null ? stats.Goof : 0;
    }

    static int GetEnemySmarts()
    {
        RPGEnemyStats stats = RPGEnemyStats.GetActive();
        return stats != null ? stats.Smarts : 0;
    }

    static string GetCurrentEnemyName()
    {
        PlatformerSession.EncounterContext encounter = PlatformerSession.Instance.CurrentEncounter;
        if (encounter == null || string.IsNullOrWhiteSpace(encounter.EnemyTypeId))
            return "the enemy";

        return encounter.EnemyTypeId;
    }

    int FindPocketIndex(Inventory.ItemType itemType)
    {
        if (itemPockets == null)
            return -1;

        for (int i = 0; i < itemPockets.Length; i++)
        {
            RPGItemPocket pocket = itemPockets[i];
            if (pocket != null && pocket.HasItem && !pocket.IsUnavailableSlot && pocket.CurrentItemType == itemType)
                return i;
        }

        return -1;
    }

    IEnumerator GrowInstructionTextBox()
    {
        if (instructionTextBoxReveal == null)
            yield break;

        yield return instructionTextBoxReveal.GrowIntoView(textBoxGrowDuration);
    }

    IEnumerator GrowActionButtons()
    {
        if (actionButtons == null || actionButtons.Length == 0)
            yield break;

        for (int i = 0; i < actionButtons.Length; i++)
        {
            Button button = actionButtons[i].button;
            if (button == null)
                continue;

            RPGGrowReveal reveal = GetOrAddGrowReveal(button.transform);
            yield return reveal.GrowIntoView(buttonGrowDuration);

            if (buttonGrowStagger > 0f && i < actionButtons.Length - 1)
                yield return new WaitForSecondsRealtime(buttonGrowStagger);
        }
    }

    void HideActionUiImmediate()
    {
        HidePocketsImmediate();

        if (instructionTextBoxReveal != null)
            instructionTextBoxReveal.HideImmediate();

        if (actionButtons == null)
            return;

        foreach (RPGActionButtonBinding binding in actionButtons)
        {
            if (binding.button == null)
                continue;

            GetOrAddGrowReveal(binding.button.transform).HideImmediate();
        }
    }

    void HidePocketsImmediate()
    {
        if (itemPockets == null)
            return;

        foreach (RPGItemPocket pocket in itemPockets)
        {
            if (pocket != null)
                pocket.HideImmediate();
        }
    }

    static RPGGrowReveal GetOrAddGrowReveal(Transform target)
    {
        if (!target.TryGetComponent(out RPGGrowReveal reveal))
            reveal = target.gameObject.AddComponent<RPGGrowReveal>();

        reveal.CacheShownScale();
        return reveal;
    }

    void SetButtonsDarkDisabled(bool darkDisabled)
    {
        if (actionButtons == null)
            return;

        foreach (RPGActionButtonBinding binding in actionButtons)
        {
            if (binding.button == null)
                continue;

            binding.button.interactable = !darkDisabled;

            if (binding.button.TryGetComponent(out Image image))
                image.color = darkDisabled ? ButtonDarkDisabledColor : ButtonEnabledColor;
        }
    }

    void SetButtonsNormalEnabled(bool enabled)
    {
        if (actionButtons == null)
            return;

        foreach (RPGActionButtonBinding binding in actionButtons)
        {
            if (binding.button == null)
                continue;

            binding.button.interactable = enabled;

            if (binding.button.TryGetComponent(out Image image))
                image.color = ButtonEnabledColor;
        }
    }

    void AutoAssignReferences(bool forceRefresh = false)
    {
        var foundPockets = new List<RPGItemPocket>(GetComponentsInChildren<RPGItemPocket>(true));
        foundPockets.Sort((a, b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));

        if (forceRefresh || itemPockets == null || itemPockets.Length == 0 || HasNullEntry(itemPockets))
            itemPockets = foundPockets.ToArray();

        if (instructionText == null)
            instructionText = GetComponentInChildren<RPGInstructionText>(true);

        if (rpgSuru == null)
            rpgSuru = RPGSuru.GetActive();

        if (instructionTextBoxReveal == null && instructionText != null)
            instructionTextBoxReveal = GetOrAddGrowReveal(instructionText.transform);

        if (forceRefresh || actionButtons == null || actionButtons.Length == 0 || HasNullButtonEntry(actionButtons))
            AutoAssignActionButtons();

        PrepareActionUiForReveal();
    }

    void PrepareActionUiForReveal()
    {
        if (itemPockets != null)
        {
            foreach (RPGItemPocket pocket in itemPockets)
            {
                if (pocket != null)
                    pocket.PrepareForReveal();
            }
        }

        if (instructionTextBoxReveal != null)
            instructionTextBoxReveal.CacheShownScale();

        if (actionButtons == null)
            return;

        foreach (RPGActionButtonBinding binding in actionButtons)
        {
            if (binding.button == null)
                continue;

            GetOrAddGrowReveal(binding.button.transform).CacheShownScale();
        }
    }

    void AutoAssignActionButtons()
    {
        var bindings = new List<RPGActionButtonBinding>();
        Button[] buttons = GetComponentsInChildren<Button>(true);

        foreach (Button button in buttons)
        {
            if (button == null)
                continue;

            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label == null || !TryParseActionType(label.text, out RPGActionType actionType))
                continue;

            bindings.Add(new RPGActionButtonBinding
            {
                actionType = actionType,
                button = button
            });
        }

        bindings.Sort((a, b) => a.actionType.CompareTo(b.actionType));
        actionButtons = bindings.ToArray();
    }

    static bool TryParseActionType(string label, out RPGActionType actionType)
    {
        if (string.IsNullOrWhiteSpace(label))
        {
            actionType = default;
            return false;
        }

        string normalized = label.Trim();

        if (normalized.Equals("sell", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("charm", StringComparison.OrdinalIgnoreCase))
        {
            actionType = normalized.Equals("charm", StringComparison.OrdinalIgnoreCase)
                ? RPGActionType.Charm
                : RPGActionType.Sell;
            return true;
        }

        if (normalized.Equals("distract", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("joke", StringComparison.OrdinalIgnoreCase))
        {
            actionType = normalized.Equals("joke", StringComparison.OrdinalIgnoreCase)
                ? RPGActionType.Joke
                : RPGActionType.Distract;
            return true;
        }

        if (normalized.Equals("ignore", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("stare", StringComparison.OrdinalIgnoreCase))
        {
            actionType = normalized.Equals("stare", StringComparison.OrdinalIgnoreCase)
                ? RPGActionType.Stare
                : RPGActionType.Ignore;
            return true;
        }

        actionType = default;
        return false;
    }

    void WireButtons()
    {
        UnwireButtons();

        if (actionButtons == null)
            return;

        foreach (RPGActionButtonBinding binding in actionButtons)
        {
            if (binding.button == null)
                continue;

            RPGActionType capturedAction = binding.actionType;
            binding.button.onClick.AddListener(() => HandleActionButton(capturedAction));
        }
    }

    void UnwireButtons()
    {
        if (actionButtons == null)
            return;

        foreach (RPGActionButtonBinding binding in actionButtons)
        {
            if (binding.button != null)
                binding.button.onClick.RemoveAllListeners();
        }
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

    static bool HasNullEntry<T>(T[] array) where T : class
    {
        foreach (T entry in array)
        {
            if (entry == null)
                return true;
        }

        return false;
    }

    static bool HasNullButtonEntry(RPGActionButtonBinding[] bindings)
    {
        foreach (RPGActionButtonBinding binding in bindings)
        {
            if (binding.button == null)
                return true;
        }

        return bindings.Length == 0;
    }
}
