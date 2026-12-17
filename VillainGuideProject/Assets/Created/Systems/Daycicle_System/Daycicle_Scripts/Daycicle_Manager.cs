using System;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

public sealed class DaycicleManager : MonoBehaviour
{
    [SerializeField] private LocalizeStringEvent dayText;
    [SerializeField] private Button nextDayButton;

    private Main_Referencer references;
    private int lastMissionBatchDay;
    private bool advanceRequested;
    private bool initialized;

    public event Action BeforeOfficeDayStart;
    public event Action BillTime;
    public event Action DayChanged;

    private void Start()
    {
        references = Main_Referencer.Instance;
        RefreshDayText(references.value.currentDay_HourValues);
        if (nextDayButton != null)
            nextDayButton.onClick.AddListener(RequestAdvance);
    }

    internal void Initialize(GameplaySaveData gameplay = null, QuestSaveData quests = null)
    {
        if (gameplay != null)
        {
            lastMissionBatchDay = gameplay.lastMissionBatchDay;
            advanceRequested = gameplay.advanceDayRequested;

            // A timed save may already contain the current day's offers and decisions.
            if (lastMissionBatchDay == 0 &&
                (quests.mails.Count > 0 || quests.missions.Count > 0 || quests.pendingReports.Count > 0 ||
                 (gameplay.callCountDay == gameplay.day && gameplay.callsToday > 0)))
            {
                if (!TutorialReferer.IsPlaying)
                    lastMissionBatchDay = gameplay.day;
                advanceRequested = quests.mails.Count == 0;
            }
        }

        initialized = true;
    }

    internal void CaptureState(GameplaySaveData data)
    {
        data.lastMissionBatchDay = lastMissionBatchDay;
        data.advanceDayRequested = advanceRequested;
    }

    internal void RefreshDayText(int day)
    {
        dayText.StringReference.Arguments = new object[] { day };
        dayText.RefreshString();
    }

    internal void RequestAdvance()
    {
        advanceRequested = true;
        GameSaveSystem.RequestAutosave();
    }

    private void LateUpdate()
    {
        if (!initialized)
            return;

        ValuesReferencer.GameStates state = references.value.curState_GameValues;
        bool regularDay = state != ValuesReferencer.GameStates.History &&
                          state != ValuesReferencer.GameStates.Tutorial;
        if (regularDay)
        {
            if (advanceRequested && Time.timeScale > 0f)
                TryAdvanceDay();
            else if (!advanceRequested)
                GenerateDailyMissions();
        }

        if (nextDayButton != null)
        {
            bool showButton = regularDay && !advanceRequested &&
                              lastMissionBatchDay == references.value.currentDay_HourValues &&
                              !references.manager.questManager.HasPendingDecisions() &&
                              CanAdvanceDay() && Time.timeScale > 0f;
            nextDayButton.gameObject.SetActive(showButton);
        }
    }

    private bool CanAdvanceDay()
    {
        ManagerReferencer managers = references.manager;
        return !GameplayPause.IsPaused && managers.lifeManager.CurrentLives > 0 &&
               !managers.journalManager.IsPresentingEdition &&
               !managers.questManager.IsVoiceMailCoveredByPopup();
    }

    internal void TryAdvanceDay()
    {
        if (!initialized || !advanceRequested || !CanAdvanceDay() ||
            references.manager.questManager.HasPendingDecisions())
            return;

        advanceRequested = false;
        int day = ++references.value.currentDay_HourValues;
        RefreshDayText(day);

        references.manager.questManager.CompleteMissions();
        DayChanged?.Invoke();
        BeforeOfficeDayStart?.Invoke();
        BillTime?.Invoke();

        GenerateDailyMissions();
        GameSaveSystem.RequestAutosave();
    }

    private void GenerateDailyMissions()
    {
        int day = references.value.currentDay_HourValues;
        if (TutorialReferer.IsPlaying || lastMissionBatchDay == day ||
            references.manager.lifeManager.CurrentLives <= 0)
            return;

        lastMissionBatchDay = day;
        references.manager.telephoneManager.OfferDailyMissions();
        GameSaveSystem.RequestAutosave();
    }
}
