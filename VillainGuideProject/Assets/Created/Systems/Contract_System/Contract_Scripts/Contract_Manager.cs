using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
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

    private void Start()
    {
        visual = Main_Referencer.Instance.visual;
        defaultChoiceTitle = choiceTitle.text;
        visual.hireButton_ContractTooltip.onClick.AddListener(HireSelected);
        visual.returnButton_ContractTooltip.onClick.AddListener(ReturnToCards);
        visual.infoButton_ContractTolltip.onClick.AddListener(ShowInfo);
        visual.statsButton_ContractTolltip.onClick.AddListener(ShowStats);
        previousButton.onClick.AddListener(() => Navigate(-1));
        nextButton.onClick.AddListener(() => Navigate(1));
        AddInputBlocker(visual.lookingForJobCanvas_LookingForJob);
        AddInputBlocker(visual.contractTooltipCanvas_ContractTolltip);
        SetScreens(false, false);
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
        if (quest.hasCharacterReward && GetAvailableCandidates(quest).Count > 0)
            pendingRewards.Enqueue(quest);
    }

    internal int CountAvailableChoices()
    {
        // Match rewards to distinct monsters so a shared candidate counts only once.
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
            cards.Add(card);
            buttons[i] = card.InfoButton;
        }

        LinkNavigation(buttons);
        ReturnToCards();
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
        cards[selectedIndex].InfoButton.Select();
    }

    private void OpenTooltip(int index)
    {
        selectedIndex = index;
        bool canNavigate = candidates.Count > 1;
        previousButton.gameObject.SetActive(canNavigate);
        nextButton.gameObject.SetActive(canNavigate);
        var controls = new List<Button>();
        if (canNavigate)
            controls.Add(previousButton);
        controls.Add(visual.returnButton_ContractTooltip);
        controls.Add(visual.infoButton_ContractTolltip);
        controls.Add(visual.statsButton_ContractTolltip);
        controls.Add(visual.hireButton_ContractTooltip);
        if (canNavigate)
            controls.Add(nextButton);
        LinkNavigation(controls);

        ShowInfo();
        SetScreens(false, true);
        RefreshTooltip();
        visual.infoButton_ContractTolltip.Select();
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
    }

    private void ShowStats()
    {
        visual.infoWindow_ContractTooltip.SetActive(false);
        visual.statsWindow_ContractTooltip.SetActive(true);
    }

    private void SetScreens(bool boardOpen, bool tooltipOpen)
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
        SetScreen(visual.lookingForJobCanvas_LookingForJob, boardOpen);
        SetScreen(visual.contractTooltipCanvas_ContractTolltip, tooltipOpen);
    }

    private static void SetScreen(Canvas canvas, bool open)
    {
        canvas.enabled = open;
        canvas.gameObject.SetActive(open);
    }

    private void ReleasePause()
    {
        if (!timeScaleBeforeContracts.HasValue)
            return;
        Time.timeScale = timeScaleBeforeContracts.Value;
        timeScaleBeforeContracts = null;
    }

    private void OnDisable() => ReleasePause();

    private void OnDestroy()
    {
        if (currentQuestName != null)
            currentQuestName.StringChanged -= UpdateChoiceTitle;
    }

    private static void AddInputBlocker(Canvas canvas)
    {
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
