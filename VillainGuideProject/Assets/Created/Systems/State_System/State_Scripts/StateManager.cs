using UnityEngine;

[DisallowMultipleComponent]
public sealed class StateManager : MonoBehaviour
{
    private Main_Referencer references;
    private int trackedDay = -1;
    private bool firstCallReceivedToday;

    internal bool FirstCallReceivedToday => firstCallReceivedToday;

    private void Start()
    {
        if (!TryGetReferences())
        {
            enabled = false;
            return;
        }

        references.manager.stateManager ??= this;
        trackedDay = references.value.currentDay_HourValues;
        RefreshState();
    }

    private void Update()
    {
        if (GameplayPause.IsPaused)
            return;

        if (!TryGetReferences())
        {
            return;
        }

        SyncDay();
        RefreshState();
    }

    internal void RegisterCallReceived()
    {
        if (!TryGetReferences())
        {
            return;
        }

        SyncDay();
        firstCallReceivedToday = true;
        RefreshState();
    }

    internal void RestoreState(GameplaySaveData data)
    {
        if (!TryGetReferences())
        {
            return;
        }

        trackedDay = references.value.currentDay_HourValues;
        firstCallReceivedToday = data.firstCallReceivedToday;
        RefreshState();
    }

    private void SyncDay()
    {
        int currentDay = references.value.currentDay_HourValues;
        if (currentDay == trackedDay)
        {
            return;
        }

        trackedDay = currentDay;
        firstCallReceivedToday = false;
    }

    private bool TryGetReferences()
    {
        references ??= Main_Referencer.Instance;
        return references != null && references.value != null && references.manager != null;
    }

    private void RefreshState()
    {
        ValuesReferencer.GameStates currentState = references.value.curState_GameValues;
        if (currentState == ValuesReferencer.GameStates.History ||
            currentState == ValuesReferencer.GameStates.Tutorial)
        {
            return;
        }

        ManagerReferencer managers = references.manager;
        bool isTense = (managers.billManager != null && managers.billManager.IsOpen) ||
                       (managers.journalManager != null && managers.journalManager.IsOpen);

        references.value.curState_GameValues = isTense
            ? ValuesReferencer.GameStates.Tense
            : firstCallReceivedToday
                ? ValuesReferencer.GameStates.Working
                : ValuesReferencer.GameStates.Normal;
    }
}
