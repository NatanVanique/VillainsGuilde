
using System;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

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
        CacheClockReferences();

        RefreshDayText(Main_Referencer.Instance.value.currentDay_HourValues);
        RefreshClock();
        RefreshClockText();
    }

    private void CacheClockReferences()
    {
        VisualReferencer visual = Main_Referencer.Instance.visual;

        if (visual.hourClockBg_Daycicle == null)
        {
            GameObject clockBackground = GameObject.Find("HourClockBg_Image");

            if (clockBackground != null)
                visual.hourClockBg_Daycicle = clockBackground.GetComponent<Image>();
        }

        if (visual.hourClockPointer_Daycicle == null)
        {
            GameObject clockPointer = GameObject.Find("Pointer_Image");

            if (clockPointer != null)
                visual.hourClockPointer_Daycicle = clockPointer.GetComponent<RectTransform>();
        }

        if (visual.hourText_Daycicle == null)
        {
            GameObject hourText = GameObject.Find("Hour_Text");

            if (hourText != null)
                visual.hourText_Daycicle = hourText.GetComponent<TMP_Text>();
        }

        if (visual.formatText_Daycicle == null)
        {
            GameObject formatText = GameObject.Find("Format_Text");

            if (formatText != null)
                visual.formatText_Daycicle = formatText.GetComponent<TMP_Text>();
        }
    }

    private void RefreshClock()
    {
        float progress = NormalizedDayProgress;
        VisualReferencer visual = Main_Referencer.Instance.visual;

        if (visual.hourClockBg_Daycicle != null)
            visual.hourClockBg_Daycicle.fillAmount = 1f - progress;

        if (visual.hourClockPointer_Daycicle != null)
            visual.hourClockPointer_Daycicle.localRotation =
                Quaternion.Euler(0f, 0f, -360f * progress);
    }

    private void RefreshClockText()
    {
        int totalMinutes = Mathf.FloorToInt(NormalizedDayProgress * 24f * 60f);
        int hour = (totalMinutes / 60) % 24;
        int minute = totalMinutes % 60;
        int hour12 = hour % 12;

        if (hour12 == 0)
            hour12 = 12;

        VisualReferencer visual = Main_Referencer.Instance.visual;

        if (visual.hourText_Daycicle != null)
            visual.hourText_Daycicle.text = $"{hour12:00}:{minute:00}";

        if (visual.formatText_Daycicle != null)
            visual.formatText_Daycicle.text = hour < 12 ? "AM" : "PM";
    }

    internal void RefreshDayText(int day)
    {
        LocalizeStringEvent dayText = Main_Referencer.Instance.visual.dayText_Daycicle;

        dayText.StringReference.Arguments = new object[] { day };
        dayText.RefreshString();
    }

    private void Update()
    {
        if (GameplayPause.IsPaused)
            return;

        HourUpdate();
        RefreshClock();
        RefreshClockText();
    }

    private void HourUpdate()
    {
        if (Main_Referencer.Instance.value.curState_GameValues == ValuesReferencer.GameStates.History)
            return;

        float secondsPerHour = Mathf.Max(
            0.01f,
            Main_Referencer.Instance.value.dayInMinutes_HourValues * 60f / 24f);

        curtime += Time.deltaTime;

        if (curtime >= secondsPerHour)
            HourAdd();
    }

    private void HourAdd()
    {
        if (Main_Referencer.Instance.value.currentHour_HourValues >= 23)
        {
            DayAdd();
        }
        else
        {
            Main_Referencer.Instance.value.currentHour_HourValues++;
        }

        curtime = 0;

        ValuesReferencer values = Main_Referencer.Instance.value;

        int morningHour = values.beforeOfficeDayStartHour_TimeCalls;

        if (morningHour < 1 || morningHour > 23)
            morningHour = DefaultMorningHour;

        if (values.currentHour_HourValues == morningHour)
            BeforeOfficeDayStart?.Invoke();

        int billHour = Mathf.Clamp(values.billHour_TimeCalls, morningHour, 23);

        if (values.currentHour_HourValues == billHour)
            BillTime?.Invoke();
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