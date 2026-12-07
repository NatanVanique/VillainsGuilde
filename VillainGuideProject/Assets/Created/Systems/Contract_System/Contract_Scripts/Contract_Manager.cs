using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;
using Button = UnityEngine.UI.Button;
using Monster = MonsterReferencer.Monsters;

public sealed class ContractManager : MonoBehaviour
{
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

    internal Button TutorialRewardInfoButton => cards.Count > 0 ? cards[0].InfoButton : null;
    internal GameObject TutorialRewardCardBackground => cards.Count > 0 ? cards[0].Background : null;

    private void Start()
    {
        visual = Main_Referencer.Instance.visual;
        cardContainerRect = visual.contractCardContainer_LookingForJob.GetComponent<RectTransform>();
        cardLayout = visual.contractCardContainer_LookingForJob.GetComponent<HorizontalLayoutGroup>();

        // Close both contract canvases before the rest of the setup. They may
        // be active in a prefab or inactive in the scene; either way, startup
        // should never leave a full-screen contract UI intercepting input.
        SetScreens(false, false);

        defaultChoiceTitle = choiceTitle.text;
        visual.hireButton_ContractTooltip.onClick.AddListener(HireSelected);
        visual.returnButton_ContractTooltip.onClick.AddListener(ReturnToCards);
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
            SetScreens(false, false);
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

        timeScaleBeforeContracts ??= Time.timeScale;
        Time.timeScale = 0f;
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
        selectedIndex = index;
        bool canNavigate = candidates.Count > 1;
        previousButton.gameObject.SetActive(canNavigate);
        nextButton.gameObject.SetActive(canNavigate);
        ShowInfo();

        var controls = new List<Button>();
        if (canNavigate) controls.Add(previousButton);
        controls.Add(visual.returnButton_ContractTooltip);
        controls.Add(visual.statsButton_ContractTolltip);
        controls.Add(visual.hireButton_ContractTooltip);
        if (canNavigate) controls.Add(nextButton);
        LinkNavigation(controls);
        SetScreens(false, true);
        RefreshTooltip();
        visual.statsButton_ContractTolltip.Select();
    }

    private void Navigate(int direction)
    {
        selectedIndex = (selectedIndex + direction + candidates.Count) % candidates.Count;
        RefreshTooltip();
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
        if (!visual.contractTooltipCanvas_ContractTolltip.gameObject.activeSelf || pendingRewards.Count == 0)
            return;
        Monster monster = candidates[selectedIndex];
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
        visual.infoWindow_ContractTooltip.SetActive(true);
        visual.statsWindow_ContractTooltip.SetActive(false);
        visual.statsButton_ContractTolltip.gameObject.SetActive(true);
        visual.infoButton_ContractTolltip.gameObject.SetActive(false);
        RefreshTooltipTabNavigation(visual.statsButton_ContractTolltip);
    }

    private void ShowStats()
    {
        visual.infoWindow_ContractTooltip.SetActive(false);
        visual.statsWindow_ContractTooltip.SetActive(true);
        visual.statsButton_ContractTolltip.gameObject.SetActive(false);
        visual.infoButton_ContractTolltip.gameObject.SetActive(true);
        RefreshTooltipTabNavigation(visual.infoButton_ContractTolltip);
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

        SetScreen(visual.lookingForJobCanvas_LookingForJob, boardOpen);
        SetScreen(visual.contractTooltipCanvas_ContractTolltip, tooltipOpen);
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
        if (!timeScaleBeforeContracts.HasValue) return;
        Time.timeScale = timeScaleBeforeContracts.Value;
        timeScaleBeforeContracts = null;
    }

    private void OnDisable()
    {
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
