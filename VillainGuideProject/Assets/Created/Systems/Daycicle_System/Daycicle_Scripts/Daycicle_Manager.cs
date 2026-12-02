using System;
using TMPro;
using UnityEngine;

public sealed class DaycicleManager : MonoBehaviour
{
    private const int DefaultMorningHour = 6;

    [Header("System Variables")]
    private float curtime;

    internal float SecondsIntoHour
    {
        get => curtime;
        set => curtime = Mathf.Max(0f, value);
    }

    public event Action BeforeOfficeDayStart;
    public event Action BillTime;
    public event Action DayChanged;

    public float NormalizedDayProgress
    {
        get
        {
            float secondsPerHour = Mathf.Max(
                0.01f,
                Main_Referencer.Instance.value.dayInMinutes_HourValues * 60f / 24f);

            float hourProgress = Mathf.Clamp01(curtime / secondsPerHour);
            return Mathf.Clamp01(
                (Main_Referencer.Instance.value.currentHour_HourValues + hourProgress) / 24f);
        }
    }

    private void Start()
    {
        RefreshDayText(Main_Referencer.Instance.value.currentDay_HourValues);
    }

    internal void RefreshDayText(int day)
    {
        TMP_Text dayText = Main_Referencer.Instance.visual.dayText_Daycicle;
        if (dayText != null)
            dayText.text = $"Day: {day}";
    }

    private void Update()
    {
        HourUpdate();
    }

    private void HourUpdate()
    {
        if (Main_Referencer.Instance.value.curState_GameValues == ValuesReferencer.GameStates.History)
            return;

        float secondsPerHour = Mathf.Max(
            0.01f,
            Main_Referencer.Instance.value.dayInMinutes_HourValues * 60f / 24f);

        curtime += Time.deltaTime;

        if (curtime >= secondsPerHour) HourAdd();
    }

    private void HourAdd()
    {
        if (Main_Referencer.Instance.value.currentHour_HourValues >= 23)
        {
            DayAdd();
        }
        else Main_Referencer.Instance.value.currentHour_HourValues++;
        curtime = 0;
        ValuesReferencer values = Main_Referencer.Instance.value;
        int morningHour = values.beforeOfficeDayStartHour_TimeCalls;
        if (morningHour < 1 || morningHour > 23)
            morningHour = DefaultMorningHour;

        if (values.currentHour_HourValues == morningHour)
        {
            BeforeOfficeDayStart?.Invoke();
        }

        int billHour = Mathf.Clamp(values.billHour_TimeCalls, morningHour, 23);
        if (values.currentHour_HourValues == billHour)
        {
            BillTime?.Invoke();
        }
    }
    
    private void DayAdd()
    {
        ValuesReferencer values = Main_Referencer.Instance.value;
        values.currentHour_HourValues = 0;
        values.currentDay_HourValues++;
        RefreshDayText(values.currentDay_HourValues);
        DayChanged?.Invoke();
        GameSaveSystem.RequestAutosave();
    }
}
