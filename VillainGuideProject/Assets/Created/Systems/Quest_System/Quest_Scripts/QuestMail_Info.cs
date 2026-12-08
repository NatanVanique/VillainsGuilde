
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using UnityEngine.ResourceManagement.AsyncOperations;
using DG.Tweening;

public class QuestMail_Info : MonoBehaviour
{
    [Header("Info Animation")]
    [SerializeField, Min(0f)] private float infoTweenDuration = 0.35f;
    [SerializeField] private Ease infoTweenEase = Ease.OutCubic;
    [SerializeField] private float mailDefaultY = 165.2499f;
    [SerializeField] private float mailDefaultHeight = 750f;
    [SerializeField] private float mailInfoY = -45.90763f;
    [SerializeField] private float mailInfoHeight = 1170f;

    [SerializeField] private LocalizeStringEvent mailName;
    [SerializeField] private Image messageBackground;
    [SerializeField] private Button infoButton;
    [SerializeField] private Button monstersButton;
    [SerializeField] private Button acceptButton;
    [SerializeField] private Button declineButton;
    [SerializeField] private Image timerBar;
    [SerializeField] private Gradient timerBarGradient;
    [SerializeField] private LocalizeStringEvent successChanceResultText;
    [SerializeField] private RewardIcon_Element rewardPrefab;
    [SerializeField] private Requirement_Element requirementPrefab;

    private CreateQuest_Data questData;
    private LocalizedString questName;
    private LocalizedString questDescription;
    private int infoRequestId;
    private bool resolved;
    private bool viewingInfo;
    private float responseDeadline;

    private (Sprite sprite, Color color, bool preserveAspect) unassignedMonsterIcon;

    private readonly HashSet<MonsterReferencer.Monsters> goodDiscoveries = new();
    private readonly HashSet<MonsterReferencer.Monsters> badDiscoveries = new();

    public MonsterReferencer.Monsters AssignedMonster { get; private set; }

    internal Button InfoButton => infoButton;
    internal Button MonstersButton => monstersButton;
    internal Button AcceptButton => acceptButton;
    internal Button DeclineButton => declineButton;
    internal GameObject FocusBackground => messageBackground != null ? messageBackground.gameObject : null;
    internal bool IsResolved => resolved;
    internal CreateQuest_Data QuestData => questData;

    private bool IsTutorialRecruitMail
    {
        get
        {
            Main_Referencer references = Main_Referencer.Instance;
            return references.value.curState_GameValues == ValuesReferencer.GameStates.Tutorial &&
                   questData == references.quest.tutorialRecruitQuest;
        }
    }

    private bool CanUseTutorialMissionButton(Button button)
    {
        Main_Referencer references = Main_Referencer.Instance;
        return !TutorialReferer.IsPlaying || questData != references.quest.tutorialQuest ||
               references.tutorial.IsFocusedAction(button.gameObject);
    }

    internal QuestSaveData.Mail CaptureProgress()
    {
        if (resolved || questData == null)
            return null;

        return new QuestSaveData.Mail
        {
            questId = questData.SaveId,
            assignedMonsterId = AssignedMonster?.monstersProfile.SaveId,
            remaining = IsTutorialRecruitMail ? questData.timeToAcceptSeconds :
                Mathf.Max(0f, responseDeadline - GameplayPause.TimeSeconds),
            infoOpen = viewingInfo && Main_Referencer.Instance.visual.infoVision.activeSelf
        };
    }

    internal void SetMissionComponentsActive(bool active)
    {
        infoButton.gameObject.SetActive(active);
        acceptButton.gameObject.SetActive(active);
        declineButton.gameObject.SetActive(active);
        monstersButton.gameObject.SetActive(active);
    }

    internal void RestoreProgress(
        CreateQuest_Data data,
        MonsterReferencer.Monsters assigned,
        QuestSaveData.Mail record)
    {
        Initialize(data, assigned, record.remaining);

        if (!resolved && record.infoOpen)
            OpenInfo(animate: false);
    }

    public void setInfo(CreateQuest_Data data)
    {
        Initialize(data, null, data.timeToAcceptSeconds);
    }

    private void Initialize(
        CreateQuest_Data data,
        MonsterReferencer.Monsters assigned,
        float remaining)
    {
        infoButton.onClick.AddListener(openInfo);
        monstersButton.onClick.AddListener(openMonsters);
        acceptButton.onClick.AddListener(AcceptQuest);
        declineButton.onClick.AddListener(DeclineQuest);

        acceptButton.interactable = false;

        Image icon = monstersButton.image;

        unassignedMonsterIcon = (
            icon.sprite,
            icon.color,
            icon.preserveAspect);

        questData = data;
        questName = questData.questName;
        questDescription = questData.questDescription;

        ApplyMailPalette();

        mailName.StringReference = questData.questName;
        mailName.RefreshString();

        AssignMonster(assigned);

        responseDeadline = GameplayPause.TimeSeconds +
            (IsTutorialRecruitMail ? questData.timeToAcceptSeconds : remaining);

        Main_Referencer.Instance.manager.questManager.StartResponseTimer(this);
    }

    private void ApplyMailPalette()
    {
        if (questData.type != CreateQuest_Data.QuestType.Route)
            return;

        VisualReferencer visual = Main_Referencer.Instance.visual;

        Image background = Array.Find(
            GetComponentsInChildren<Image>(true),
            image => image.gameObject.name == "MensageBg_Image");

        if (background != null)
            background.color = visual.routeQuestMailBackgroundColor;

        foreach (Graphic graphic in GetComponentsInChildren<Graphic>(true))
        {
            if (graphic == background || graphic is TMP_Text)
                continue;

            if (ColorsMatch(graphic.color, visual.questMailAccentSourceColor))
                graphic.color = visual.routeQuestMailAccentColor;
        }

        foreach (TMP_Text text in GetComponentsInChildren<TMP_Text>(true))
            text.color = visual.routeQuestMailTextColor;
    }

    private static bool ColorsMatch(Color left, Color right)
    {
        const float tolerance = 0.02f;

        return Mathf.Abs(left.r - right.r) <= tolerance &&
               Mathf.Abs(left.g - right.g) <= tolerance &&
               Mathf.Abs(left.b - right.b) <= tolerance &&
               Mathf.Abs(left.a - right.a) <= tolerance;
    }

    internal bool UpdateResponseTimer()
    {
        if (resolved)
            return false;

        if (IsTutorialRecruitMail)
        {
            responseDeadline = GameplayPause.TimeSeconds + questData.timeToAcceptSeconds;
            SetResponseTimerFill(1f);
            monstersButton.interactable = Main_Referencer.Instance.manager.monsterManager
                .HasTutorialSelectionCandidate(this);
            return true;
        }

        if (GameplayPause.IsPaused)
            return true;

        float remaining = responseDeadline - GameplayPause.TimeSeconds;

        float fraction = remaining > 0f
            ? Mathf.Clamp01(remaining / questData.timeToAcceptSeconds)
            : 0f;

        SetResponseTimerFill(fraction);

        if (remaining <= 0f)
        {
            DeclineQuest();
            return false;
        }

        return true;
    }

    private void SetResponseTimerFill(float fraction)
    {
        RectTransform barTransform = timerBar.rectTransform;
        barTransform.anchorMax = new Vector2(fraction, barTransform.anchorMax.y);
        timerBar.color = timerBarGradient.Evaluate(1f - fraction);
    }

    public void openInfo()
    {
        if (CanUseTutorialMissionButton(infoButton))
            OpenInfo(animate: true);
    }

    private void OpenInfo(bool animate)
    {
        viewingInfo = true;

        Main_Referencer references = Main_Referencer.Instance;

        references.manager.questManager.OpenQuestInfo = this;
        references.visual.returnInfoButton.onClick.AddListener(closeInfo);

        SetInfoState(isInfoOpen: true, animate);

        PopulateRequirementsAndRewards();
        RefreshMissionInfo();
        RefreshDiscoveredResults();

        Main_Referencer.Instance.manager.questManager.SetInfoScreenPaused(
            this,
            paused: true);
    }

    internal void PopulateRequirementsAndRewards()
    {
        VisualReferencer visual = Main_Referencer.Instance.visual;

        Transform requirementContent = visual.requirementsContent;
        Transform rewardContent = visual.rewardsIconsContent;

        ClearContent(requirementContent);
        ClearContent(rewardContent);

        if (questData.timeToDoneSeconds > 0f)
        {
            int totalSeconds = Mathf.CeilToInt(questData.timeToDoneSeconds);

            string time = $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";

            Requirement_Element requirement = Instantiate(
                requirementPrefab,
                requirementContent);

            requirement.SetRequirement(
                Requirement_Element.RequirementType.TimeToDone,
                time);
        }

        if (questData.haspopularityXpReward)
        {
            AddReward(
                rewardContent,
                RewardIcon_Element.RewardType.ReputationXp,
                questData.popularityXpEarned.ToString());
        }

        if (questData.hasCharacterXpReward)
        {
            AddReward(
                rewardContent,
                RewardIcon_Element.RewardType.CharacterXp,
                questData.characterXpEarned.ToString());
        }

        if (questData.hasCoinsReward)
        {
            AddReward(
                rewardContent,
                RewardIcon_Element.RewardType.Coins,
                questData.coinsEarned.ToString());
        }

        if (ContractManager.GetAvailableCandidates(questData).Count > 0)
        {
            AddReward(
                rewardContent,
                RewardIcon_Element.RewardType.Character,
                "1");
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(
            (RectTransform)rewardContent);
    }

    private void AddReward(
        Transform content,
        RewardIcon_Element.RewardType type,
        string text)
    {
        RewardIcon_Element reward = Instantiate(rewardPrefab, content);
        reward.SetReward(type, text);
    }

    private static void ClearContent(Transform content)
    {
        for (int i = content.childCount - 1; i >= 0; i--)
        {
            GameObject item = content.GetChild(i).gameObject;

            item.SetActive(false);
            Destroy(item);
        }
    }

    private void RefreshMissionInfo()
    {
        VisualReferencer visual = Main_Referencer.Instance.visual;

        int requestId = ++infoRequestId;

        AsyncOperationHandle<string> titleOperation =
            questName.GetLocalizedStringAsync();

        AsyncOperationHandle<string> descriptionOperation =
            questDescription.GetLocalizedStringAsync();

        titleOperation.Completed += operation =>
        {
            if (requestId == infoRequestId)
                visual.missionTitleText.text = operation.Result;
        };

        descriptionOperation.Completed += operation =>
        {
            if (requestId == infoRequestId)
                visual.missionDescriptionText.text = operation.Result;
        };
    }

    public void closeInfo() => CloseInfo(animate: true);

    internal void CloseInfoImmediately() => CloseInfo(animate: false);

    private void CloseInfo(bool animate)
    {
        viewingInfo = false;

        QuestManager quests = Main_Referencer.Instance.manager.questManager;
        quests.SetInfoScreenPaused(this, paused: false);
        quests.OpenQuestInfo = null;

        Main_Referencer.Instance.visual.returnInfoButton.onClick.RemoveListener(
            closeInfo);

        infoRequestId++;

        SetInfoState(isInfoOpen: false, animate);
    }

    public void openMonsters()
    {
        if (!CanUseTutorialMissionButton(monstersButton))
            return;

        ManagerReferencer managers = Main_Referencer.Instance.manager;

        if (managers.monsterManager.OpenSelection(this, deferDisplay: true))
        {
            managers.roomManager.RestoreScreen(
                -1,
                hideNavigation: true);

            managers.monsterManager.ShowSelectionAfterRoomTransition();
        }
    }

    public void AssignMonster(MonsterReferencer.Monsters monster)
    {
        if (monster?.monstersProfile != null &&
            !monster.monstersProfile.canBeSentOnMissions)
        {
            monster = null;
        }

        AssignedMonster = monster;

        bool hasMonster = monster != null;

        acceptButton.interactable = hasMonster;

        Image icon = monstersButton.image;

        icon.sprite = hasMonster
            ? monster.monstersProfile.icon
            : unassignedMonsterIcon.sprite;

        icon.color = hasMonster
            ? Color.white
            : unassignedMonsterIcon.color;

        icon.preserveAspect = hasMonster ||
                             unassignedMonsterIcon.preserveAspect;

        RefreshDiscoveredResults();
    }

    public void RefreshDiscoveredResults()
    {
        Main_Referencer references = Main_Referencer.Instance;
        if (references == null)
            return;

        JournalManager journal = references.manager != null
            ? references.manager.journalManager
            : null;

        if (successChanceResultText == null)
        {
            Debug.LogError("Quest mail is missing its SuccessChanceResult_Text LocalizeStringEvent reference.", this);
            return;
        }

        bool? result = AssignedMonster == null || journal == null
            ? null
            : journal.GetLatestDiscoveredResult(questData, AssignedMonster);

        successChanceResultText.StringReference = new LocalizedString(
            "Voicemail",
            result switch
            {
                true => "ChanceGood_Voicemail",
                false => "ChanceBad_Voicemail",
                null => "ChanceUnknown_Voicemail"
            });

        successChanceResultText.RefreshString();

        if (viewingInfo && journal != null)
        {
            journal.GetDiscoveredMonsters(
                questData,
                goodDiscoveries,
                badDiscoveries);

            ShowDiscoveryIcons(
                references.visual.goodDiscoveriesContent,
                goodDiscoveries);

            ShowDiscoveryIcons(
                references.visual.badDiscoveriesContent,
                badDiscoveries);
        }
    }

    private void ShowDiscoveryIcons(
        RectTransform content,
        HashSet<MonsterReferencer.Monsters> discoveries)
    {
        ClearContent(content);

        if (discoveries.Count == 0)
            return;

        float slotWidth = Mathf.Min(
            content.rect.width / discoveries.Count,
            content.rect.height);

        float iconSize = slotWidth * 0.9f;

        int index = 0;

        foreach (MonsterReferencer.Monsters monster in discoveries)
        {
            var iconObject = new GameObject(
                monster.monstersProfile.name,
                typeof(RectTransform),
                typeof(Image));

            var iconTransform = (RectTransform)iconObject.transform;

            iconTransform.SetParent(content, false);

            iconTransform.anchorMin = iconTransform.anchorMax =
                new Vector2(0f, 0.5f);

            iconTransform.sizeDelta = new Vector2(
                iconSize,
                iconSize);

            iconTransform.anchoredPosition = new Vector2(
                slotWidth * (index + 0.5f),
                0f);

            var image = iconObject.GetComponent<Image>();

            image.sprite = monster.monstersProfile.icon;
            image.preserveAspect = true;
            image.raycastTarget = false;

            index++;
        }
    }

    private void AcceptQuest()
    {
        if (AssignedMonster != null && CanUseTutorialMissionButton(acceptButton))
            ResolveQuest(accepted: true);
    }

    private void DeclineQuest()
    {
        if (IsTutorialRecruitMail)
            return;

        ResolveQuest(accepted: false);
    }

    private void ResolveQuest(bool accepted)
    {
        if (resolved)
            return;

        resolved = true;

        Main_Referencer references = Main_Referencer.Instance;

        if (viewingInfo)
            closeInfo();

        MonsterReferencer.Monsters monster = AssignedMonster;

        AssignedMonster = null;

        gameObject.SetActive(false);
        Destroy(gameObject);

        references.manager.questManager.ResolveQuest(
            questData,
            monster,
            accepted && (IsTutorialRecruitMail || GameplayPause.TimeSeconds < responseDeadline));

        references.manager.monsterManager.OnQuestMailResolved(this);
    }

    public void SetInfoState(bool isInfoOpen) =>
        SetInfoState(isInfoOpen, animate: true);

    private void SetInfoState(bool isInfoOpen, bool animate)
    {
        VisualReferencer visual = Main_Referencer.Instance.visual;

        RectTransform background =
            visual.voiceMailBackground.rectTransform;

        if (isInfoOpen)
        {
            visual.infoVision.SetActive(true);
            visual.firstVision.SetActive(false);
        }
        else
        {
            visual.infoVision.SetActive(false);
            visual.firstVision.SetActive(true);
        }

        float targetY;
        float targetHeight;

        if (isInfoOpen)
        {
            targetY = mailInfoY;
            targetHeight = mailInfoHeight;
        }
        else
        {
            targetY = mailDefaultY;
            targetHeight = mailDefaultHeight;
        }

        if (animate)
        {
            DoTweenEffects_Commands.DoTweenAnchorPosYAndHeight(
                background,
                targetY,
                targetHeight,
                infoTweenDuration,
                infoTweenEase);
        }
        else
        {
            background.anchoredPosition = new Vector2(
                background.anchoredPosition.x,
                targetY);

            background.sizeDelta = new Vector2(
                background.sizeDelta.x,
                targetHeight);
        }
    }

    private void OnDestroy()
    {
        if (Main_Referencer.Instance != null &&
            Main_Referencer.Instance.manager.questManager != null)
        {
            Main_Referencer.Instance.manager.questManager
                .ReleaseQuestUiPauses(this);
        }
    }
}
