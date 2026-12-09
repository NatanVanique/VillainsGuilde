using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;
using Button = UnityEngine.UI.Button;
using Monster = MonsterReferencer.Monsters;

public sealed class ContractManager : MonoBehaviour
{
    internal const long TutorialOpenCardEntry = 947097515745281L;
    internal const long TutorialShowStatsEntry = 947097515745283L;
    internal const long TutorialHireEntry = 947097515745285L;
    [SerializeField] private Button previousButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private TMP_Text choiceTitle;

    private readonly Queue<CreateQuest_Data> pendingRewards = new();
    private readonly List<Monster> candidates = new();
    private readonly List<ContractMonsterCard> cards = new();
    private VisualReferencer visual;
    private LocalizedString currentQuestName;
    private string defaultChoiceTitle;
    private int selectedIndex;
    private float? timeScaleBeforeContracts;
    private RectTransform cardContainerRect;
    private HorizontalLayoutGroup cardLayout;
    private float lastContainerWidth = -1f;
    private float lastContainerHeight = -1f;
    private int lastLaidOutCardCount = -1;
    private bool contractCardInteractionEnabled = true;
    private HorizontalTabTransition tooltipTabs;
    private RectTransform tooltipCard;
    private Vector2 tooltipRestPosition;
    private Vector3 choiceTitleScale;
    private CanvasGroup tooltipInteraction;
    private CanvasGroup tooltipNameGroup;
    private Tween tooltipSlide;
    private Sequence monsterSlide;
    private bool closingTooltip;

    internal Button TutorialRewardInfoButton => cards.Count > 0 ? cards[0].InfoButton : null;
    internal GameObject TutorialRewardCardBackground => cards.Count > 0 ? cards[0].Background : null;

    private void Start()
    {
        visual = Main_Referencer.Instance.visual;
        var nameRect = (RectTransform)visual.nameText_ContractTolltip.transform;
        tooltipCard = (RectTransform)nameRect.parent;
        tooltipRestPosition = tooltipCard.anchoredPosition;
        tooltipInteraction = tooltipCard.gameObject.AddComponent<CanvasGroup>();
        tooltipNameGroup = nameRect.gameObject.AddComponent<CanvasGroup>();
        choiceTitleScale = choiceTitle.transform.localScale;
        tooltipTabs = new HorizontalTabTransition(
            visual.infoWindow_ContractTooltip, visual.statsWindow_ContractTooltip);
        cardContainerRect = visual.contractCardContainer_LookingForJob.GetComponent<RectTransform>();
        cardLayout = visual.contractCardContainer_LookingForJob.GetComponent<HorizontalLayoutGroup>();

        // Close both contract canvases before the rest of the setup. They may
        // be active in a prefab or inactive in the scene; either way, startup
        // should never leave a full-screen contract UI intercepting input.
        SetScreens(false, false);

        defaultChoiceTitle = choiceTitle.text;
        visual.hireButton_ContractTooltip.onClick.AddListener(HireSelected);
        visual.returnButton_ContractTooltip.onClick.AddListener(() =>
        {
            if (!TutorialReferer.IsPlaying)
                CloseTooltip(ReturnToCards);
        });
        visual.infoButton_ContractTolltip.onClick.AddListener(ShowInfo);
        visual.statsButton_ContractTolltip.onClick.AddListener(ShowStats);
        previousButton.onClick.AddListener(() => Navigate(-1));
        nextButton.onClick.AddListener(() => Navigate(1));
        AddInputBlocker(visual.lookingForJobCanvas_LookingForJob);
        AddInputBlocker(visual.contractTooltipCanvas_ContractTolltip);
    }

    private void LateUpdate()
    {
        if (cards.Count == 0 || cardContainerRect == null)
            return;

        Rect container = cardContainerRect.rect;
        if (cards.Count != lastLaidOutCardCount ||
            !Mathf.Approximately(container.width, lastContainerWidth) ||
            !Mathf.Approximately(container.height, lastContainerHeight))
            FitCardsToContainer();
    }

    internal static List<Monster> GetAvailableCandidates(CreateQuest_Data quest)
    {
        var available = new List<Monster>();
        if (quest != null && (!quest.hasCharacterReward || quest.monsterRewardOptions == null))
            return available;

        foreach (Monster monster in Main_Referencer.Instance.monster.monsters)
        {
            if (monster?.monstersProfile != null && !monster.contracted &&
                (quest == null || Array.IndexOf(quest.monsterRewardOptions, monster.monstersProfile) >= 0))
                available.Add(monster);
        }
        return available;
    }

    internal void QueueReward(CreateQuest_Data quest)
    {
        if (quest != null && quest.hasCharacterReward && GetAvailableCandidates(quest).Count > 0)
            pendingRewards.Enqueue(quest);
    }

    internal void QueueTutorialReward(CreateQuest_Data quest)
    {
        if (Main_Referencer.Instance.value.curState_GameValues != ValuesReferencer.GameStates.Tutorial ||
            quest == null || !quest.hasCharacterReward || pendingRewards.Contains(quest) ||
            GetAvailableCandidates(quest).Count == 0)
            return;

        pendingRewards.Enqueue(quest);
    }

    internal int CountAvailableChoices()
    {
        var matches = new Dictionary<Monster, List<Monster>>();
        foreach (CreateQuest_Data quest in pendingRewards)
            MatchReward(GetAvailableCandidates(quest), matches, new HashSet<Monster>());
        return matches.Count;
    }

    private static bool MatchReward(List<Monster> options, Dictionary<Monster, List<Monster>> matches,
        HashSet<Monster> visited)
    {
        foreach (Monster monster in options)
        {
            if (!visited.Add(monster))
                continue;
            if (!matches.TryGetValue(monster, out List<Monster> otherOptions) ||
                MatchReward(otherOptions, matches, visited))
            {
                matches[monster] = options;
                return true;
            }
        }
        return false;
    }

    internal void CaptureProgress(QuestSaveData data)
    {
        foreach (CreateQuest_Data quest in pendingRewards)
            data.pendingContractQuestIds.Add(quest != null ? quest.SaveId : string.Empty);
        data.contractChoosing = timeScaleBeforeContracts.HasValue;
        data.timeScaleBeforeContracts = timeScaleBeforeContracts.GetValueOrDefault(1f);
    }

    internal void RestoreProgress(QuestSaveData data, QuestSaveData.Catalog catalog)
    {
        pendingRewards.Clear();
        if (data.pendingContractQuestIds != null)
        {
            foreach (string questId in data.pendingContractQuestIds)
                pendingRewards.Enqueue(string.IsNullOrEmpty(questId) ? null : catalog.Quest(questId));
        }

        bool legacy = pendingRewards.Count == 0 && data.pendingRecruitChoices > 0;
        if (legacy)
        {
            int legacyChoices = Mathf.Min(data.pendingRecruitChoices, GetAvailableCandidates(null).Count);
            for (int i = 0; i < legacyChoices; i++)
                pendingRewards.Enqueue(null);
        }

        if (data.contractChoosing)
        {
            timeScaleBeforeContracts = legacy ? 1f : data.timeScaleBeforeContracts;
            ShowPendingChoices();
        }
        else
        {
            SetScreens(false, false);
            ReleasePause();
        }
    }

    public void ShowPendingChoices()
    {
        SetChoiceTitle(null);
        foreach (ContractMonsterCard card in cards)
        {
            card.gameObject.SetActive(false);
            Destroy(card.gameObject);
        }
        cards.Clear();
        candidates.Clear();

        while (pendingRewards.Count > 0)
        {
            CreateQuest_Data quest = pendingRewards.Peek();
            candidates.AddRange(GetAvailableCandidates(quest));
            if (candidates.Count > 0)
            {
                SetChoiceTitle(quest);
                break;
            }
            pendingRewards.Dequeue();
        }

        if (candidates.Count == 0)
        {
            SetScreens(false, false);
            ReleasePause();
            return;
        }

        Main_Referencer.Instance.manager.questManager.CloseVoiceMailForPopup();
        timeScaleBeforeContracts ??= Time.timeScale;
        Time.timeScale = 0f;
        GameplayPause.PauseClock(this);
        var buttons = new Button[candidates.Count];
        selectedIndex = 0;
        for (int i = 0; i < candidates.Count; i++)
        {
            int index = i;
            ContractMonsterCard card = Instantiate(visual.contractCard_LookingForJob,
                visual.contractCardContainer_LookingForJob.transform).GetComponent<ContractMonsterCard>();
            card.Bind(candidates[i].monstersProfile, () => OpenTooltip(index));
            card.SetInteractionEnabled(contractCardInteractionEnabled);
            cards.Add(card);
            buttons[i] = card.InfoButton;
        }

        LinkNavigation(buttons);
        ReturnToCards();
        Canvas.ForceUpdateCanvases();
        FitCardsToContainer();
        for (int i = 0; i < cards.Count; i++)
            cards[i].PlayEntry(Mathf.Min(i, 5) * 0.04f);
    }

    internal void SetContractCardInteraction(bool enabled)
    {
        contractCardInteractionEnabled = enabled;
        foreach (ContractMonsterCard card in cards)
        {
            if (card != null)
                card.SetInteractionEnabled(enabled);
        }
    }

    public void removeInteractionContract() => SetContractCardInteraction(false);

    public void addinteractincontract() => SetContractCardInteraction(true);

    private void FitCardsToContainer()
    {
        if (cardContainerRect == null || cards.Count == 0 || !cardContainerRect.gameObject.activeInHierarchy)
            return;

        Canvas.ForceUpdateCanvases();
        Rect container = cardContainerRect.rect;
        if (container.width <= 0f || container.height <= 0f)
            return;

        int count = cards.Count;
        float paddingWidth = cardLayout != null ? cardLayout.padding.horizontal : 0f;
        float paddingHeight = cardLayout != null ? cardLayout.padding.vertical : 0f;
        float spacing = cardLayout != null ? cardLayout.spacing : 0f;
        float availableHeight = Mathf.Max(0f, container.height - paddingHeight);
        float availableWidth = Mathf.Max(0f, container.width - paddingWidth - spacing * (count - 1));

        RectTransform prefabRect = visual.contractCard_LookingForJob.GetComponent<RectTransform>();
        Vector2 prefabSize = prefabRect != null ? prefabRect.sizeDelta : new Vector2(224.22f, 338.9f);
        float aspectRatio = prefabSize.x / Mathf.Max(1f, prefabSize.y);
        float cardHeight = Mathf.Min(availableHeight, availableWidth / (count * aspectRatio));
        float cardScale = cardHeight / Mathf.Max(1f, prefabSize.y);
        if (cardScale <= 0f || float.IsNaN(cardScale) || float.IsInfinity(cardScale))
            return;

        if (cardLayout != null)
        {
            cardLayout.childControlWidth = true;
            cardLayout.childControlHeight = true;
            cardLayout.childForceExpandWidth = false;
            cardLayout.childForceExpandHeight = false;
            cardLayout.childScaleWidth = true;
            cardLayout.childScaleHeight = true;
        }

        foreach (ContractMonsterCard card in cards)
        {
            RectTransform rect = (RectTransform)card.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = prefabSize;
            card.SetLayoutScale(cardScale);

            UnityEngine.UI.LayoutElement layoutElement = card.GetComponent<UnityEngine.UI.LayoutElement>();
            if (layoutElement == null)
                layoutElement = card.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            layoutElement.minWidth = layoutElement.preferredWidth = prefabSize.x;
            layoutElement.minHeight = layoutElement.preferredHeight = prefabSize.y;
            layoutElement.flexibleWidth = layoutElement.flexibleHeight = 0f;
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(cardContainerRect);
        lastContainerWidth = container.width;
        lastContainerHeight = container.height;
        lastLaidOutCardCount = count;
    }

    private void SetChoiceTitle(CreateQuest_Data quest)
    {
        if (currentQuestName != null)
            currentQuestName.StringChanged -= UpdateChoiceTitle;
        choiceTitle.text = defaultChoiceTitle;
        currentQuestName = quest != null ? quest.questName : null;
        if (currentQuestName != null && !currentQuestName.IsEmpty)
            currentQuestName.StringChanged += UpdateChoiceTitle;
    }

    private void UpdateChoiceTitle(string value) => choiceTitle.text = value;

    private void ReturnToCards()
    {
        SetScreens(true, false);
        if (cards.Count > 0)
            cards[selectedIndex].InfoButton.Select();
    }

    private void OpenTooltip(int index)
    {
        if (!visual.lookingForJobCanvas_LookingForJob.gameObject.activeInHierarchy ||
            (TutorialReferer.IsPlaying && (index != 0 || !AllowsTutorialAction(TutorialOpenCardEntry))))
            return;

        selectedIndex = index;
        bool canNavigate = !TutorialReferer.IsPlaying && candidates.Count > 1;
        previousButton.gameObject.SetActive(canNavigate);
        nextButton.gameObject.SetActive(canNavigate);
        SetStatsVisible(false, animate: false);

        var controls = new List<Button>();
        if (canNavigate) controls.Add(previousButton);
        controls.Add(visual.returnButton_ContractTooltip);
        controls.Add(visual.statsButton_ContractTolltip);
        controls.Add(visual.hireButton_ContractTooltip);
        if (canNavigate) controls.Add(nextButton);
        LinkNavigation(controls);
        SetScreens(false, true);
        RefreshTutorialTooltipControls();
        Canvas.ForceUpdateCanvases();
        RefreshTooltip();
        tooltipCard.anchoredPosition = new Vector2(tooltipRestPosition.x, TooltipHiddenY());
        AnimateTooltip(tooltipRestPosition.y, 0.34f, Ease.OutCubic);
        visual.statsButton_ContractTolltip.Select();
    }

    private void Navigate(int direction)
    {
        if (closingTooltip || monsterSlide != null || candidates.Count < 2)
            return;

        tooltipTabs.Complete();
        GameObject window = visual.statsWindow_ContractTooltip.activeSelf
            ? visual.statsWindow_ContractTooltip : visual.infoWindow_ContractTooltip;
        var windowRect = (RectTransform)window.transform;
        var windowGroup = window.GetComponent<CanvasGroup>();
        var nameRect = (RectTransform)tooltipNameGroup.transform;
        Vector2 namePosition = nameRect.anchoredPosition;
        Vector2 windowPosition = windowRect.anchoredPosition;
        Vector2 offset = Vector2.right * (windowRect.rect.width * 0.16f * direction);
        const float phaseDuration = 0.16f;

        void MoveContent(float displacement, float opacity)
        {
            nameRect.anchoredPosition = namePosition + offset * displacement;
            windowRect.anchoredPosition = windowPosition + offset * displacement;
            tooltipNameGroup.alpha = windowGroup.alpha = opacity;
        }

        monsterSlide = DOTween.Sequence()
            .SetLink(tooltipCard.gameObject)
            .SetUpdate(true)
            .Append(DOVirtual.Float(0f, 1f, phaseDuration, progress => MoveContent(-progress, 1f - progress))
                .SetEase(Ease.InCubic))
            .AppendCallback(() =>
            {
                MoveContent(1f, 0f);
                selectedIndex = (selectedIndex + direction + candidates.Count) % candidates.Count;
                RefreshTooltip();
            })
            .Append(DOVirtual.Float(0f, 1f, phaseDuration, progress => MoveContent(1f - progress, progress))
                .SetEase(Ease.OutCubic))
            .OnKill(() =>
            {
                if (tooltipCard != null)
                    MoveContent(0f, 1f);
                monsterSlide = null;
            });
    }

    private float TooltipHiddenY()
    {
        var viewport = (RectTransform)tooltipCard.parent;
        return -(viewport.rect.height + tooltipCard.rect.height * Mathf.Abs(tooltipCard.localScale.y)) * 0.5f;
    }

    private Tween AnimateTooltip(float targetY, float duration, Ease ease)
    {
        tooltipSlide?.Kill();
        tooltipSlide = DoTweenEffects_Commands.DoTweenAnchorPosY(tooltipCard, targetY, duration, ease)
            .SetUpdate(true)
            .SetLink(tooltipCard.gameObject)
            .OnKill(() => tooltipSlide = null);
        return tooltipSlide;
    }

    private void CloseTooltip(Action onClosed)
    {
        if (closingTooltip || !tooltipCard.gameObject.activeInHierarchy)
            return;

        closingTooltip = true;
        tooltipInteraction.interactable = false;
        AnimateTooltip(TooltipHiddenY(), 0.28f, Ease.InCubic).OnComplete(() =>
        {
            tooltipSlide = null;
            onClosed();
        });
    }

    private void RefreshTooltip()
    {
        Monster monster = candidates[selectedIndex];
        CreateMonster_Data profile = monster.monstersProfile;
        visual.nameText_ContractTolltip.StringReference = profile.monsterName;
        visual.descriptionText_ContractTolltip.StringReference = profile.monsterDescription;
        visual.bigImage_ContractTolltip.sprite = profile.bigImage;
        visual.iconImage__ContractTolltip.sprite = profile.icon;
        foreach (VisualReferencer.StatSlider stat in visual.statsSlider_ContractTolltip)
            stat.slider.SetValueWithoutNotify(monster.GetStatValue(stat.statType));
    }

    private void HireSelected()
    {
        if (closingTooltip || monsterSlide != null || pendingRewards.Count == 0 ||
            !tooltipCard.gameObject.activeInHierarchy || !AllowsTutorialAction(TutorialHireEntry))
            return;

        Monster monster = candidates[selectedIndex];
        CloseTooltip(() => HireMonster(monster));
    }

    private void HireMonster(Monster monster)
    {
        if (monster.contracted)
        {
            ShowPendingChoices();
            return;
        }
        monster.contracted = true;
        monster.contractedDay = Main_Referencer.Instance.value.currentDay_HourValues;
        monster.happiness = 1f;
        pendingRewards.Dequeue();
        ManagerReferencer managers = Main_Referencer.Instance.manager;
        managers.monsterManager.RefreshRoster();
        managers.questManager.RefreshOpenQuestRewards();
        ShowPendingChoices();
        GameSaveSystem.RequestAutosave();
    }

    private void ShowInfo()
    {
        if (!TutorialReferer.IsPlaying)
            SetStatsVisible(false);
    }

    private void ShowStats()
    {
        if (AllowsTutorialAction(TutorialShowStatsEntry))
            SetStatsVisible(true);
    }

    private static bool AllowsTutorialAction(long entry) => !TutorialReferer.IsPlaying ||
        Main_Referencer.Instance.tutorial.CurrentDialogueId == entry;

    internal void RefreshTutorialTooltipControls()
    {
        if (visual == null)
            return;

        visual.returnButton_ContractTooltip.interactable = !TutorialReferer.IsPlaying;
        visual.infoButton_ContractTolltip.interactable = !TutorialReferer.IsPlaying;
        visual.statsButton_ContractTolltip.interactable = AllowsTutorialAction(TutorialShowStatsEntry);
        visual.hireButton_ContractTooltip.interactable = AllowsTutorialAction(TutorialHireEntry);
    }

    private void SetStatsVisible(bool visible, bool animate = true)
    {
        if (animate && (closingTooltip || monsterSlide != null))
            return;

        if (animate)
            tooltipTabs.ShowAlternate(visible);
        else
            tooltipTabs.Reset();

        visual.statsButton_ContractTolltip.gameObject.SetActive(!visible);
        visual.infoButton_ContractTolltip.gameObject.SetActive(visible);
        RefreshTooltipTabNavigation(visible ? visual.infoButton_ContractTolltip : visual.statsButton_ContractTolltip);
    }

    private void RefreshTooltipTabNavigation(Button activeTab)
    {
        if (!visual.contractTooltipCanvas_ContractTolltip.gameObject.activeInHierarchy)
            return;

        var controls = new List<Button>();
        if (previousButton.gameObject.activeSelf) controls.Add(previousButton);
        controls.Add(visual.returnButton_ContractTooltip);
        controls.Add(activeTab);
        controls.Add(visual.hireButton_ContractTooltip);
        if (nextButton.gameObject.activeSelf) controls.Add(nextButton);
        LinkNavigation(controls);
        activeTab.Select();
    }

    private void SetScreens(bool boardOpen, bool tooltipOpen)
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        Main_Referencer references = Main_Referencer.Instance;
        if (references != null && references.value != null)
            references.value.SetPopupOpen(gameObject, boardOpen || tooltipOpen);

        Canvas board = visual.lookingForJobCanvas_LookingForJob;
        bool openingBoard = boardOpen && !board.gameObject.activeSelf;
        SetScreen(board, boardOpen);
        if (openingBoard)
        {
            choiceTitle.transform.DOKill();
            choiceTitle.transform.localScale = choiceTitleScale;
            DoTweenEffects_Commands.DoTweenPop(choiceTitle.transform, 0.3f, 1.8f, 0.75f)
                .SetUpdate(true)
                .SetLink(choiceTitle.gameObject);
        }
        SetScreen(visual.contractTooltipCanvas_ContractTolltip, tooltipOpen);
        if (!tooltipOpen)
        {
            tooltipSlide?.Kill();
            monsterSlide?.Kill();
            tooltipCard.anchoredPosition = tooltipRestPosition;
            closingTooltip = false;
            tooltipInteraction.interactable = true;
            SetStatsVisible(false, animate: false);
        }
    }

    private static void SetScreen(Canvas canvas, bool open)
    {
        if (canvas == null)
            return;

        if (open)
        {
            // Activate the object first so opening also works when the Canvas
            // GameObject was serialized inactive in the scene or prefab.
            canvas.gameObject.SetActive(true);
            canvas.enabled = true;
        }
        else
        {
            canvas.enabled = false;
            canvas.gameObject.SetActive(false);
        }
    }

    private void ReleasePause()
    {
        GameplayPause.ResumeClock(this);
        if (!timeScaleBeforeContracts.HasValue) return;
        Time.timeScale = timeScaleBeforeContracts.Value;
        timeScaleBeforeContracts = null;
    }

    private void OnDisable()
    {
        tooltipSlide?.Kill();
        monsterSlide?.Kill();
        Main_Referencer references = Main_Referencer.Instance;
        if (references != null && references.value != null)
            references.value.SetPopupOpen(gameObject, false);
        ReleasePause();
    }

    private void OnDestroy()
    {
        if (currentQuestName != null)
            currentQuestName.StringChanged -= UpdateChoiceTitle;
    }

    private static void AddInputBlocker(Canvas canvas)
    {
        if (canvas == null || canvas.transform.Find("InputBlocker") != null)
            return;

        var blocker = new GameObject("InputBlocker", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        var rect = (RectTransform)blocker.transform;
        rect.SetParent(canvas.transform, false);
        rect.SetAsFirstSibling();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        blocker.GetComponent<UnityEngine.UI.Image>().color = new Color(0f, 0f, 0f, 0.35f);
    }

    private static void LinkNavigation(IReadOnlyList<Button> buttons)
    {
        for (int i = 0; i < buttons.Count; i++)
        {
            Button previous = buttons[(i + buttons.Count - 1) % buttons.Count];
            Button next = buttons[(i + 1) % buttons.Count];
            buttons[i].navigation = new UnityEngine.UI.Navigation
            {
                mode = UnityEngine.UI.Navigation.Mode.Explicit,
                selectOnLeft = previous,
                selectOnRight = next,
                selectOnUp = previous,
                selectOnDown = next
            };
        }
    }
}
