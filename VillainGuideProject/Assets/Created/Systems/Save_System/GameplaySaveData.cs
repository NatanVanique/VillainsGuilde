using System;
using UnityEngine;

[Serializable]
public sealed class GameplaySaveData
{
    public int day;
    public int hour;
    public float secondsIntoHour;
    public long balance;
    public int popularityLevel;
    public int popularityXp;
    public int lives;
    public int displayedLives;
    public bool healthPanelOpen;
    public bool failedPanelOpen;
    public bool defeatPanelOpen;
    public float defeatSecondsRemaining;
    public bool defeatArrowVisible;
    public float defeatArrowElapsed;

    public int scheduledBillDay;
    public int openBillDay;
    public bool billPenaltyPending;
    public float timeScaleBeforeBill = 1f;

    public int roomScreen;
    public bool roomNavigationHidden;
    public bool hasPopUp;
    public bool firstCallReceivedToday;
    public bool jobBoardActive;
    public bool jobBoardEnabled;
    public bool contractTooltipActive;
    public bool contractTooltipEnabled;

    public int lastRouteQuestDay;
    public float secondsToPhoneTick;
    public bool phoneOpen;
    public bool phoneRinging;
    public float ringSecondsRemaining;
    public int callCountDay = -1;
    public int callsToday;
    public bool hasSavedGameState;
    public ValuesReferencer.GameStates gameState;
    public int tutorialStage = 1;

    public static GameplaySaveData Capture(Main_Referencer references)
    {
        ValuesReferencer values = references.value;
        ManagerReferencer managers = references.manager;
        VisualReferencer visual = references.visual;
        GameplaySaveData data = new()
        {
            day = values.currentDay_HourValues,
            hour = values.currentHour_HourValues,
            secondsIntoHour = managers.dayCicleManager.SecondsIntoHour,
            balance = managers.moneyManager.Balance,
            popularityLevel = values.popularityLevel_Popularity,
            popularityXp = values.popularityXp_Popularity,
            hasSavedGameState = true,
            gameState = values.curState_GameValues,
            tutorialStage = references.tutorial != null
                ? references.tutorial.curStage_StageTutorial
                : 1,
            roomScreen = managers.roomManager.CurrentScreen,
            roomNavigationHidden = managers.roomManager.NavigationHidden,
            hasPopUp = values.hasPopUp_GameValues,
            firstCallReceivedToday = managers.stateManager != null && managers.stateManager.FirstCallReceivedToday,
            jobBoardActive = visual.lookingForJobCanvas_LookingForJob.gameObject.activeSelf,
            jobBoardEnabled = visual.lookingForJobCanvas_LookingForJob.enabled,
            contractTooltipActive = visual.contractTooltipCanvas_ContractTolltip.gameObject.activeSelf,
            contractTooltipEnabled = visual.contractTooltipCanvas_ContractTolltip.enabled
        };
        managers.lifeManager.CaptureState(data);
        managers.billManager.CaptureState(data);
        managers.telephoneManager.CaptureState(data);
        return data;
    }

    public void Restore(Main_Referencer references)
    {
        ValuesReferencer values = references.value;
        ManagerReferencer managers = references.manager;
        VisualReferencer visual = references.visual;
        values.currentDay_HourValues = day;
        values.currentHour_HourValues = hour;
        managers.dayCicleManager.SecondsIntoHour = secondsIntoHour;
        managers.dayCicleManager.RefreshDayText(day);
        managers.moneyManager.RestoreBalance(balance);
        values.popularityLevel_Popularity = popularityLevel;
        values.popularityXp_Popularity = popularityXp;
        values.curState_GameValues = hasSavedGameState
            ? gameState
            : ValuesReferencer.GameStates.Normal;
        if (references.tutorial != null)
        {
            int stageCount = references.tutorial.tutorialStages_StageTutorial?.Length ?? 0;
            references.tutorial.curStage_StageTutorial = stageCount > 0
                ? Mathf.Clamp(tutorialStage, 1, stageCount)
                : 1;
        }
        visual.lookingForJobCanvas_LookingForJob.enabled = jobBoardEnabled;
        visual.contractTooltipCanvas_ContractTolltip.enabled = contractTooltipEnabled;
        visual.lookingForJobCanvas_LookingForJob.gameObject.SetActive(jobBoardActive);
        visual.contractTooltipCanvas_ContractTolltip.gameObject.SetActive(contractTooltipActive);
        values.hasPopUp_GameValues = hasPopUp;
        managers.lifeManager.RestoreState(this);
        managers.roomManager.RestoreScreen(roomScreen, roomNavigationHidden);
        managers.telephoneManager.RestoreState(this);
        managers.stateManager?.RestoreState(this);
    }
}
