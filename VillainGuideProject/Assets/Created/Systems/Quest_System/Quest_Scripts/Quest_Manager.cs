using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using Random = UnityEngine.Random;

public sealed class QuestManager : MonoBehaviour
{
    private const float VoiceMailBackgroundHeight = 750f;
    private const float VoiceMailBackgroundTweenDuration = 0.35f;
    private const float InitialVisionFadeDuration = 0.2f;

    internal QuestMail_Info OpenQuestInfo { private get; set; }
    private readonly List<QuestMail_Info> questMails = new();
    private readonly HashSet<MonsterReferencer.Monsters> monstersOnMissions = new();
    private readonly List<PendingMission> pendingMissions = new();
    private readonly HashSet<QuestMail_Info> infoPauseOwners = new();
    private readonly HashSet<QuestMail_Info> selectionPauseOwners = new();
    private float? timeScaleBeforeQuestUi;
    private int missionsSinceRecruitment;

    internal bool IsQuestUiPaused => timeScaleBeforeQuestUi.HasValue;
    internal bool HasAcceptedMissionInProgress => pendingMissions.Exists(mission => mission.accepted);

    internal bool IsAcceptedMissionInProgress(CreateQuest_Data quest) =>
        pendingMissions.Exists(mission => mission.accepted && mission.quest == quest);

    private sealed class PendingMission
    {
        public CreateQuest_Data quest;
        public MonsterReferencer.Monsters monster;
        public bool accepted;
    }

    internal void SetInfoScreenPaused(QuestMail_Info mail, bool paused)
    {
        SetPauseOwner(infoPauseOwners, mail, paused);
    }

    internal void SetMonsterSelectionPaused(QuestMail_Info mail, bool paused)
    {
        SetPauseOwner(selectionPauseOwners, mail, paused);
    }

    internal void ReleaseQuestUiPauses(QuestMail_Info mail)
    {
        if (mail == null)
            return;

        infoPauseOwners.Remove(mail);
        selectionPauseOwners.Remove(mail);
        RefreshQuestUiPause();
    }

    private void SetPauseOwner(HashSet<QuestMail_Info> owners, QuestMail_Info mail, bool paused)
    {
        if (mail == null)
            return;

        if (paused)
            owners.Add(mail);
        else
            owners.Remove(mail);
        RefreshQuestUiPause();
    }

    private void RefreshQuestUiPause()
    {
        bool shouldPause = infoPauseOwners.Count > 0 || selectionPauseOwners.Count > 0;
        if (shouldPause && !timeScaleBeforeQuestUi.HasValue)
        {
            GameplayPause.PauseClock(this);
            timeScaleBeforeQuestUi = Time.timeScale;
            Time.timeScale = 0f;
        }
        else if (!shouldPause && timeScaleBeforeQuestUi.HasValue)
        {
            GameplayPause.ResumeClock(this);
            Time.timeScale = timeScaleBeforeQuestUi.Value;
            timeScaleBeforeQuestUi = null;
        }
    }

    internal bool RecordDecision(CreateQuest_Data quest, MonsterReferencer.Monsters monster, bool accepted)
    {
        if (accepted && (monster?.monstersProfile == null ||
            !monster.monstersProfile.canBeSentOnMissions || !monstersOnMissions.Add(monster)))
            return false;

        pendingMissions.Add(new PendingMission { quest = quest, monster = monster, accepted = accepted });
        if (accepted)
            Main_Referencer.Instance.manager.monsterManager.RefreshRoster();

        return true;
    }

    internal bool HasPendingDecisions()
    {
        Main_Referencer.Instance.visual.questMailContainer_VoiceMail.GetComponentsInChildren(true, questMails);
        return questMails.Exists(mail => !mail.IsResolved && mail.QuestData != null);
    }

    internal void CompleteMissions()
    {
        ManagerReferencer managers = Main_Referencer.Instance.manager;
        foreach (PendingMission mission in pendingMissions)
        {
            bool succeeded = mission.accepted && MeetsQuestRequirements(mission.quest, mission.monster);
            managers.journalManager.RegisterNew(mission.quest, mission.monster, succeeded, attempted: mission.accepted);
        }

        pendingMissions.Clear();
        monstersOnMissions.Clear();
        managers.monsterManager.RefreshMissionAvailability();
    }

    public void RefreshDiscoveredResults()
    {
        Main_Referencer.Instance.visual.questMailContainer_VoiceMail.GetComponentsInChildren(true, questMails);
        foreach (QuestMail_Info mail in questMails)
        {
            mail.RefreshDiscoveredResults();
        }
    }

    internal void RefreshOpenQuestRewards()
    {
        if (OpenQuestInfo != null && Main_Referencer.Instance.visual.infoVision.activeInHierarchy)
            OpenQuestInfo.PopulateRequirementsAndRewards();
    }

    private static bool MeetsQuestRequirements(CreateQuest_Data quest, MonsterReferencer.Monsters monster)
    {
        if (monster == null || monster.monstersProfile == null)
        {
            return false;
        }

        var passed = new HashSet<CreateMonster_Data.StatsTypes>();
        if (quest.statusRequirements != null)
        {
            foreach (CreateQuest_Data.statusRequirementsValues requirement in quest.statusRequirements)
            {
                if (requirement != null && monster.GetStatValue(requirement.requerimenttype) >= requirement.requerimentValue)
                {
                    passed.Add(requirement.requerimenttype);
                }
            }
        }

        return passed.Count >= quest.statsToWin;
    }

    public bool IsMonsterInProgress(MonsterReferencer.Monsters monster)
    {
        return monstersOnMissions.Contains(monster);
    }

    public bool IsMonsterOnMission(MonsterReferencer.Monsters monster)
    {
        if (IsMonsterInProgress(monster))
        {
            return true;
        }

        Main_Referencer.Instance.visual.questMailContainer_VoiceMail
            .GetComponentsInChildren(true, questMails);

        foreach (QuestMail_Info mail in questMails)
        {
            if (mail.AssignedMonster == monster)
            {
                return true;
            }
        }

        return false;
    }

    public void Start()
    {
        Main_Referencer.Instance.visual.closeVoiceMailButton.onClick.AddListener(CloseVoiceMail);
    }

    public void OpenVoiceMail()
    {
        if (IsVoiceMailCoveredByPopup())
            return;

        VisualReferencer visual = Main_Referencer.Instance.visual;
        visual.voiceMailCanvas_voiceMail.SetActive(true);
        CanvasGroup initialVisionGroup = visual.firstVision.GetComponent<CanvasGroup>();
        DOTween.Kill(initialVisionGroup);
        initialVisionGroup.alpha = 0f;
        visual.firstVision.SetActive(true);
        AnimateVoiceMailBackground(isOpening: true, initialVisionGroup: initialVisionGroup);
        var telephone = Main_Referencer.Instance.manager.telephoneManager;
        telephone.StopRinging();
        telephone.SetPhoneState(isOpen: true, playSound: true);
    }
    
    internal bool TutorialPhoneLocked { get; set; }

    public void CloseVoiceMail()
    {
        if (!TutorialPhoneLocked)
            CloseVoiceMailPanel();
    }

    internal void CloseTutorialVoiceMail()
    {
        TutorialPhoneLocked = false;
        VisualReferencer visual = Main_Referencer.Instance.visual;
        bool voiceMailOpen = visual.voiceMailCanvas_voiceMail.activeSelf;
        bool phoneOpen = visual.openPhone.activeSelf;
        if (!voiceMailOpen && !phoneOpen)
            return;

        if (visual.infoVision.activeSelf && OpenQuestInfo != null)
            OpenQuestInfo.closeInfo();
        CloseVoiceMailPanel();
    }

    internal void CloseVoiceMailForPopup()
    {
        Main_Referencer references = Main_Referencer.Instance;
        VisualReferencer visual = references.visual;
        if (!visual.voiceMailCanvas_voiceMail.activeSelf)
            return;

        if (OpenQuestInfo != null)
            OpenQuestInfo.CloseInfoImmediately();
        DOTween.Kill(visual.firstVision.GetComponent<CanvasGroup>());
        DOTween.Kill(visual.voiceMailBackground.rectTransform);
        visual.voiceMailCanvas_voiceMail.SetActive(false);
        references.manager.telephoneManager.SetPhoneState(isOpen: false, playSound: true);
    }

    internal bool IsVoiceMailCoveredByPopup()
    {
        Main_Referencer references = Main_Referencer.Instance;
        VisualReferencer visual = references.visual;
        return visual.journalCanvas_Journal.activeInHierarchy ||
               visual.failedContainer.activeInHierarchy ||
               visual.defeatContainer.activeInHierarchy ||
               visual.lookingForJobCanvas_LookingForJob.gameObject.activeInHierarchy ||
               visual.contractTooltipCanvas_ContractTolltip.gameObject.activeInHierarchy ||
               references.manager.billManager.IsOpen;
    }

    private void OnDisable()
    {
        infoPauseOwners.Clear();
        selectionPauseOwners.Clear();
        RefreshQuestUiPause();
    }

    private void CloseVoiceMailPanel()
    {
        Main_Referencer.Instance.manager.monsterManager.CloseSelection();
        VisualReferencer visual = Main_Referencer.Instance.visual;
        CanvasGroup initialVisionGroup = visual.firstVision.GetComponent<CanvasGroup>();
        DOTween.Kill(initialVisionGroup);
        initialVisionGroup.DOFade(0f, InitialVisionFadeDuration)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                visual.firstVision.SetActive(false);
                AnimateVoiceMailBackground(isOpening: false, deactivateCanvasOnComplete: true);
            });
        Main_Referencer.Instance.manager.telephoneManager.SetPhoneState(isOpen: false, playSound: true);
    }

    private void AnimateVoiceMailBackground(
        bool isOpening,
        CanvasGroup initialVisionGroup = null,
        bool deactivateCanvasOnComplete = false
    )
    {
        RectTransform background = Main_Referencer.Instance.visual.voiceMailBackground.rectTransform;
        DOTween.Kill(background);

        float startHeight = VoiceMailBackgroundHeight;
        float targetHeight = 0f;
        if (isOpening)
        {
            startHeight = 0f;
            targetHeight = VoiceMailBackgroundHeight;
        }

        Vector2 size = background.sizeDelta;
        background.sizeDelta = new Vector2(size.x, startHeight);
        Sequence animation = DOTween.Sequence().SetTarget(background);
        animation.Append(
            background.DOSizeDelta(
                    new Vector2(background.sizeDelta.x, targetHeight),
                    VoiceMailBackgroundTweenDuration
                )
                .SetEase(Ease.OutCubic)
        );

        if (isOpening && initialVisionGroup != null)
        {
            animation.Insert(
                VoiceMailBackgroundTweenDuration * 0.5f,
                initialVisionGroup.DOFade(1f, InitialVisionFadeDuration)
            );
        }

        if (deactivateCanvasOnComplete)
        {
            animation.OnComplete(() =>
                Main_Referencer.Instance.visual.voiceMailCanvas_voiceMail.SetActive(false)
            );
        }

        animation.SetUpdate(true);

    }
    
    public bool AddQuest(CreateQuest_Data.QuestType type)
    {
        if (Main_Referencer.Instance.value.curState_GameValues == ValuesReferencer.GameStates.Tutorial)
            return false;

        CreateQuest_Data data = null;

        if (type == CreateQuest_Data.QuestType.Single)
        {
            data = GetRandomSingleQuest();
        }
        else if (type == CreateQuest_Data.QuestType.Route)
        {
            data = GetNextUncalledRouteQuest();
        }

        if (data == null)
            return false;

        OfferQuest(data);
        return true;
    }

    internal bool TryAddRecruitmentQuest()
    {
        Main_Referencer references = Main_Referencer.Instance;
        int interval = Mathf.Max(1, references.value.recruitmentMissionInterval_QuestValues);
        if (references.value.curState_GameValues == ValuesReferencer.GameStates.Tutorial ||
            missionsSinceRecruitment < interval - 1)
            return false;

        int remainingCandidates = ContractManager.GetAvailableCandidates(null).Count;
        if (remainingCandidates == 0 ||
            references.manager.contractManager.CountAvailableChoices() >= remainingCandidates)
            return false;

        CreateQuest_Data quest = GetRandomSingleQuest(recruitment: true);
        if (quest == null)
            return false;

        OfferQuest(quest);
        return true;
    }

    private void OfferQuest(CreateQuest_Data data)
    {
        CreateMail().setInfo(data);
        if (HasRecruitmentReward(data) || ContractManager.GetAvailableCandidates(null).Count == 0)
            missionsSinceRecruitment = 0;
        else if (missionsSinceRecruitment < int.MaxValue)
            missionsSinceRecruitment++;

        Main_Referencer.Instance.manager.stateManager?.RegisterCallReceived();
        GameSaveSystem.RequestAutosave();
    }

    private QuestMail_Info CreateMail()
    {
        return Instantiate(
            Main_Referencer.Instance.visual.questMail_VoiceMail,
            Main_Referencer.Instance.visual.questMailContainer_VoiceMail.transform
        ).GetComponent<QuestMail_Info>();
    }

    internal void CaptureProgress(QuestSaveData data)
    {
        Main_Referencer refs = Main_Referencer.Instance;
        data.nextRouteIndex = 0;
        data.missionsSinceRecruitment = missionsSinceRecruitment;
        data.voiceMailOpen = refs.visual.openPhone.activeSelf && !refs.visual.selectionCanvas_MonsterSelection.activeSelf;
        refs.visual.questMailContainer_VoiceMail.GetComponentsInChildren(true, questMails);
        foreach (var mail in questMails)
        {
            var record = mail.CaptureProgress();
            if (record != null)
            {
                record.selectedMonsterId = refs.manager.monsterManager.GetSelectedMonsterId(mail);
                data.mails.Add(record);
            }
        }
        foreach (var mission in pendingMissions)
        {
            data.missions.Add(new QuestSaveData.Mission
            {
                questId = mission.quest.SaveId,
                monsterId = mission.monster?.monstersProfile.SaveId,
                accepted = mission.accepted
            });
        }
    }

    internal void RestoreProgress(QuestSaveData data, QuestSaveData.Catalog catalog)
    {
        Main_Referencer refs = Main_Referencer.Instance;
        missionsSinceRecruitment = Mathf.Max(0, data.missionsSinceRecruitment);
        foreach (var mission in data.missions)
            RecordDecision(catalog.Quest(mission.questId), catalog.Monster(mission.monsterId), mission.accepted);

        VisualReferencer visual = refs.visual;
        visual.voiceMailCanvas_voiceMail.SetActive(data.voiceMailOpen);
        visual.firstVision.SetActive(true);
        visual.firstVision.GetComponent<CanvasGroup>().alpha = 1f;
        visual.infoVision.SetActive(false);
        QuestMail_Info selectedMail = null;
        MonsterReferencer.Monsters selection = null;
        foreach (var record in data.mails)
        {
            QuestMail_Info mail = CreateMail();
            mail.RestoreProgress(catalog.Quest(record.questId), catalog.Monster(record.assignedMonsterId), record);
            if (!string.IsNullOrEmpty(record.selectedMonsterId) && !mail.IsResolved)
            {
                selectedMail = mail;
                selection = catalog.Monster(record.selectedMonsterId);
            }
        }
        if (selectedMail != null)
            refs.manager.monsterManager.RestoreSelection(selectedMail, selection);
    }

    private CreateQuest_Data GetRandomSingleQuest(bool recruitment = false)
    {
        QuestReferencer.QuestReference[] singleQuests = Main_Referencer.Instance.quest.singleQuests;
        if (singleQuests == null || singleQuests.Length == 0)
        {
            return null;
        }

        int popularity = Main_Referencer.Instance.value.popularityLevel_Popularity;
        var available = new List<CreateQuest_Data>();
        foreach (QuestReferencer.QuestReference reference in singleQuests)
        {
            if (reference?.quest != null && reference.quest.minPopularity <= popularity &&
                HasRecruitmentReward(reference.quest) == recruitment &&
                !IsQuestActive(reference.quest) && HasEligibleMissionMonster(reference.quest))
            {
                available.Add(reference.quest);
            }
        }

        return available.Count == 0 ? null : available[Random.Range(0, available.Count)];
    }

    private static bool HasRecruitmentReward(CreateQuest_Data quest) =>
        quest.hasCharacterReward && ContractManager.GetAvailableCandidates(quest).Count > 0;

    private CreateQuest_Data GetNextUncalledRouteQuest()
    {
        QuestReferencer.QuestRoute[] routes = Main_Referencer.Instance.quest.routeQuests;
        int popularity = Main_Referencer.Instance.value.popularityLevel_Popularity;
        foreach (QuestReferencer.QuestRoute route in routes ?? Array.Empty<QuestReferencer.QuestRoute>())
        {
            foreach (QuestReferencer.QuestReference reference in route?.quests ?? Array.Empty<QuestReferencer.QuestReference>())
            {
                if (reference?.quest == null || reference.questCompleted)
                    continue;

                if (reference.quest.minPopularity > popularity)
                    return null;

                if (IsQuestActive(reference.quest))
                    return null;

                if (!HasEligibleMissionMonster(reference.quest))
                    return null;

                return reference.quest;
            }
        }

        return null;
    }

    private bool HasEligibleMissionMonster(CreateQuest_Data quest)
    {
        Main_Referencer references = Main_Referencer.Instance;
        int day = references.value.currentDay_HourValues;
        foreach (MonsterReferencer.Monsters monster in references.monster.monsters)
        {
            if (monster == null || monster.monstersProfile == null || !monster.IsAvailable(day) ||
                !monster.monstersProfile.canBeSentOnMissions || IsMonsterOnMission(monster))
                continue;

            if (MeetsQuestRequirements(quest, monster))
                return true;
        }

        return false;
    }

    private bool IsQuestActive(CreateQuest_Data quest)
    {
        if (quest == null)
            return false;

        foreach (PendingMission mission in pendingMissions)
        {
            if (mission.quest == quest)
                return true;
        }

        Main_Referencer.Instance.visual.questMailContainer_VoiceMail
            .GetComponentsInChildren(true, questMails);
        foreach (QuestMail_Info mail in questMails)
        {
            if (mail != null && !mail.IsResolved && mail.QuestData == quest)
                return true;
        }

        return false;
    }
}
