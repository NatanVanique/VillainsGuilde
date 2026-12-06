
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

public sealed class DaycicleManager : MonoBehaviour
{
    private const int DefaultMorningHour = 6;

    [Header("Sky Cycle")]
    [SerializeField, Range(0, 20)] private int sunshineHour = 5;
    [SerializeField, Range(1, 21)] private int dayHour = 8;
    [SerializeField, Range(2, 22)] private int sunsetHour = 17;
    [SerializeField, Range(3, 23)] private int nightHour = 20;
    [SerializeField, Min(0.01f)] private float skyTransitionHours = 1f;

    [Header("System Variables")]
    private float curtime;
    private Image[] skyBaseImages;
    private Image[] skyTransitionImages;
    private Sprite[] skySprites;
    private int[] skyHours;
    private bool skyReferencesWarningShown;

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
        InitializeSky();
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

        if (visual.colorImage_Room == null)
        {
            GameObject skyImage = GameObject.Find("DayColor_Image");
            if (skyImage != null)
                visual.colorImage_Room = skyImage.GetComponent<Image>();
        }

        CacheSkyImages(visual);
    }

    private static void CacheSkyImages(VisualReferencer visual)
    {
        List<Image> images = new();
        if (visual.colorImages_Room != null)
        {
            foreach (Image image in visual.colorImages_Room)
                AddSkyImage(images, image);
        }

        AddSkyImage(images, visual.colorImage_Room);

        foreach (Image image in FindObjectsOfType<Image>(true))
        {
            string imageName = image.gameObject.name;
            if (imageName == "DayColor_Image" || imageName.StartsWith("DayColor_Image", StringComparison.Ordinal))
                AddSkyImage(images, image);
        }

        visual.colorImages_Room = images.ToArray();
    }

    private static void AddSkyImage(List<Image> images, Image image)
    {
        if (image != null && !images.Contains(image))
            images.Add(image);
    }

    private void InitializeSky()
    {
        VisualReferencer visual = Main_Referencer.Instance.visual;
        skySprites = new[]
        {
            visual.sunshineSky_Daycicle,
            visual.daySky_Daycicle,
            visual.sunsetSky_Daycicle,
            visual.nightSky_Daycicle
        };
        skyHours = new[] { sunshineHour, dayHour, sunsetHour, nightHour };

        skyBaseImages = visual.colorImages_Room;
        if (skyBaseImages == null || skyBaseImages.Length == 0)
            return;

        skyTransitionImages = new Image[skyBaseImages.Length];
        for (int i = 0; i < skyBaseImages.Length; i++)
        {
            Image baseImage = skyBaseImages[i];
            if (baseImage == null)
                continue;

            baseImage.color = Color.white;
            baseImage.raycastTarget = false;
            baseImage.preserveAspect = true;

            GameObject overlayObject = new GameObject(
                "Sky Transition Overlay",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            RectTransform overlayRect = overlayObject.GetComponent<RectTransform>();
            overlayRect.SetParent(baseImage.rectTransform, false);
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;
            overlayRect.localRotation = Quaternion.identity;
            overlayRect.localScale = Vector3.one;

            Image overlayImage = overlayObject.GetComponent<Image>();
            overlayImage.raycastTarget = false;
            overlayImage.preserveAspect = true;
            overlayImage.color = new Color(1f, 1f, 1f, 0f);
            skyTransitionImages[i] = overlayImage;
        }

        RefreshSky();
    }

    private void RefreshSky()
    {
        if (skyBaseImages == null || skyTransitionImages == null || skySprites == null || skyHours == null)
            return;

        for (int i = 0; i < skySprites.Length; i++)
        {
            if (skySprites[i] != null)
                continue;

            if (!skyReferencesWarningShown)
            {
                Debug.LogWarning("Assign all four sky sprites in the Visual Referencer.", this);
                skyReferencesWarningShown = true;
            }
            return;
        }

        float currentTime = NormalizedDayProgress * 24f;
        int phaseIndex = -1;
        for (int i = 0; i < skyHours.Length; i++)
        {
            if (currentTime >= skyHours[i])
                phaseIndex = i;
        }

        bool beforeSunshine = phaseIndex < 0;
        if (beforeSunshine)
            phaseIndex = skyHours.Length - 1;

        int nextPhaseIndex = (phaseIndex + 1) % skyHours.Length;
        float timelineTime = beforeSunshine ? currentTime + 24f : currentTime;
        float nextPhaseHour = skyHours[nextPhaseIndex];
        if (nextPhaseIndex <= phaseIndex)
            nextPhaseHour += 24f;

        float phaseLength = nextPhaseHour - skyHours[phaseIndex];

        float transitionDuration = Mathf.Clamp(skyTransitionHours, 0.01f, phaseLength);
        float transitionStart = nextPhaseHour - transitionDuration;
        float blend = Mathf.SmoothStep(
            0f,
            1f,
            Mathf.InverseLerp(transitionStart, nextPhaseHour, timelineTime));

        for (int i = 0; i < skyBaseImages.Length; i++)
        {
            Image baseImage = skyBaseImages[i];
            Image transitionImage = skyTransitionImages[i];
            if (baseImage == null || transitionImage == null)
                continue;

            if (baseImage.sprite != skySprites[phaseIndex])
                baseImage.sprite = skySprites[phaseIndex];

            if (transitionImage.sprite != skySprites[nextPhaseIndex])
                transitionImage.sprite = skySprites[nextPhaseIndex];

            Color overlayColor = transitionImage.color;
            overlayColor.a = blend;
            transitionImage.color = overlayColor;
        }
    }

    private void OnValidate()
    {
        sunshineHour = Mathf.Clamp(sunshineHour, 0, 20);
        dayHour = Mathf.Clamp(dayHour, sunshineHour + 1, 21);
        sunsetHour = Mathf.Clamp(sunsetHour, dayHour + 1, 22);
        nightHour = Mathf.Clamp(nightHour, sunsetHour + 1, 23);
        skyTransitionHours = Mathf.Max(0.01f, skyTransitionHours);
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
        RefreshSky();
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