using System;
using System.Collections;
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
    private readonly HashSet<MonsterReferencer.Monsters> monstersOnTimedMissions = new();
    private readonly List<TimedMission> timedMissions = new();
    private readonly HashSet<QuestMail_Info> infoPauseOwners = new();
    private readonly HashSet<QuestMail_Info> selectionPauseOwners = new();
    private float? timeScaleBeforeQuestUi;

    internal bool IsQuestUiPaused => timeScaleBeforeQuestUi.HasValue;
    internal bool HasAcceptedMissionInProgress => timedMissions.Exists(mission => mission.accepted);

    internal bool IsAcceptedMissionInProgress(CreateQuest_Data quest) =>
        timedMissions.Exists(mission => mission.accepted && mission.quest == quest);

    private sealed class TimedMission
    {
        public CreateQuest_Data quest;
        public MonsterReferencer.Monsters monster;
        public bool accepted;
        public float deadline;
        public MissionProgressEntry progressEntry;
    }

    public void StartResponseTimer(QuestMail_Info mail)
    {
        StartCoroutine(WatchResponseTimer(mail));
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

    private static IEnumerator WatchResponseTimer(QuestMail_Info mail)
    {
        while (mail != null && mail.UpdateResponseTimer())
        {
            yield return null;
        }
    }

    public void ResolveQuest(CreateQuest_Data quest, MonsterReferencer.Monsters monster, bool accepted)
    {
        StartMission(quest, monster, accepted, quest.timeToDoneSeconds);
        GameSaveSystem.RequestAutosave();
    }

    private void StartMission(CreateQuest_Data quest, MonsterReferencer.Monsters monster, bool accepted, float remaining)
    {
        if (accepted && (monster?.monstersProfile == null || !monster.monstersProfile.canBeSentOnMissions))
            return;

        if (!accepted && quest.type == CreateQuest_Data.QuestType.Route)
        {
            Main_Referencer.Instance.manager.journalManager.RegisterNew(
                quest, monster, isWinned: false, attempted: false);
            return;
        }

        if (accepted && !monstersOnTimedMissions.Add(monster))
            return;

        var mission = new TimedMission { quest = quest, monster = monster, accepted = accepted,
            deadline = GameplayPause.TimeSeconds + remaining };
        timedMissions.Add(mission);
        StartCoroutine(CompleteMissionAfterDelay(mission));
        if (accepted)
        {
            ManagerReferencer managers = Main_Referencer.Instance.manager;
            if (managers.missionProgressManager != null)
                mission.progressEntry = managers.missionProgressManager.TrackMission(quest, mission.deadline);

            managers.monsterManager.RefreshRoster();
        }
    }

    private IEnumerator CompleteMissionAfterDelay(TimedMission mission)
    {
        yield return new WaitUntil(() => !GameplayPause.IsPaused &&
            GameplayPause.TimeSeconds >= mission.deadline);

        ManagerReferencer managers = Main_Referencer.Instance.manager;
        timedMissions.Remove(mission);
        bool succeeded = mission.accepted && MeetsQuestRequirements(mission.quest, mission.monster);
        if (mission.accepted)
        {
            if (mission.progressEntry != null)
                mission.progressEntry.Complete();
            monstersOnTimedMissions.Remove(mission.monster);
            managers.monsterManager.RefreshRoster();
            managers.monsterManager.RefreshMissionAvailability();
        }

        managers.journalManager.RegisterNew(mission.quest, mission.monster, succeeded, attempted: mission.accepted);
        GameSaveSystem.RequestAutosave();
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

        if (quest.powersToWin != null && quest.powersToWin.Length > 0 &&
            Array.IndexOf(quest.powersToWin, monster.monstersProfile.mainPower) < 0)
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
        return monstersOnTimedMissions.Contains(monster);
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

        Main_Referencer references = Main_Referencer.Instance;
        TutorialReferer tutorial = references.tutorial;
        if (TutorialReferer.IsPlaying && tutorial.CurrentStage.Event == "InstanceRecruit" &&
            IsAcceptedMissionInProgress(references.quest.tutorialQuest))
            return;

        VisualReferencer visual = references.visual;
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
        {
            return false;
        }

        CreateMail().setInfo(data);
        Main_Referencer.Instance.manager.stateManager?.RegisterCallReceived();
        GameSaveSystem.RequestAutosave();
        return true;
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
        foreach (var mission in timedMissions)
        {
            data.missions.Add(new QuestSaveData.Mission
            {
                questId = mission.quest.SaveId,
                monsterId = mission.monster?.monstersProfile.SaveId,
                accepted = mission.accepted,
                remaining = Mathf.Max(0f, mission.deadline - GameplayPause.TimeSeconds)
            });
        }
    }

    internal void RestoreProgress(QuestSaveData data, QuestSaveData.Catalog catalog)
    {
        Main_Referencer refs = Main_Referencer.Instance;
        foreach (var mission in data.missions)
            StartMission(catalog.Quest(mission.questId), catalog.Monster(mission.monsterId), mission.accepted, mission.remaining);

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

    private CreateQuest_Data GetRandomSingleQuest()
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
                !IsQuestActive(reference.quest) && HasEligibleMissionMonster(reference.quest))
            {
                available.Add(reference.quest);
            }
        }

        return available.Count == 0 ? null : available[Random.Range(0, available.Count)];
    }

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
        foreach (MonsterReferencer.Monsters monster in Main_Referencer.Instance.monster.monsters)
        {
            if (monster == null || monster.monstersProfile == null || !monster.contracted ||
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

        foreach (TimedMission mission in timedMissions)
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
