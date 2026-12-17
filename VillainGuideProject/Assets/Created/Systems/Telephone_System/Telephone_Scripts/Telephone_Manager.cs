using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using Random = UnityEngine.Random;

public sealed class TelephoneManager : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private int lastRouteQuestDay = -1;
    private bool isMouseOver;
    private Coroutine ringRoutine;
    private double ringEndsAt;
    private bool dailyRingPending;
    private AnimatorUpdateMode tutorialRingPreviousUpdateMode;
    private bool hasTutorialAnimatorUpdateMode;

    private void Start()
    {
        Main_Referencer.Instance.visual.telephoneAnimator_Telephone.SetBool("Ringing", false);
        SetPhoneState(isOpen: false);
    }

    internal void CaptureState(GameplaySaveData data)
    {
        data.lastRouteQuestDay = lastRouteQuestDay;
        data.dailyRingPending = dailyRingPending;
        data.phoneOpen = Main_Referencer.Instance.visual.openPhone.activeSelf;
        data.phoneRinging = Main_Referencer.Instance.value.telephoneRinging;
        data.ringSecondsRemaining = ringEndsAt < 0 ? -1f : SecondsRemaining(ringEndsAt);
    }

    internal void RestoreState(GameplaySaveData data)
    {
        StopRinging();

        lastRouteQuestDay = data.lastRouteQuestDay;
        dailyRingPending = data.dailyRingPending;
        SetPhoneState(data.phoneOpen);
        if (data.phoneRinging)
            StartRinging(data.ringSecondsRemaining);
    }

    private static float SecondsRemaining(double deadline)
    {
        return Mathf.Max(0f, (float)(deadline - GameplayPause.TimeAsDouble));
    }
    public void OnPointerEnter(PointerEventData eventData)
    {
        isMouseOver = true;
        UpdatePhoneOutline();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isMouseOver = false;
        UpdatePhoneOutline();
    }

    internal void OfferDailyMissions()
    {
        Main_Referencer references = Main_Referencer.Instance;
        ValuesReferencer values = references.value;
        QuestManager quests = references.manager.questManager;
        int popularity = Mathf.Max(1, values.popularityLevel_Popularity);
        float popularityMultiplier = 0.75f + (popularity - 1) * 0.14f;
        int maximumCalls = 2 + (popularity - 1) / 2;
        int guaranteedCalls = 1 + (popularity - 1) / 3;
        int interval = Mathf.Clamp(values.hoursToTryTick_TelephoneValues, 1, 24);
        int calls = 0;
        bool offerRoute = RouteDayVerify();

        // Evaluate the existing call slots together to build the day's voicemail.
        for (int hour = interval; hour < 24 && calls < maximumCalls; hour += interval)
        {
            float chance = Mathf.Clamp01(
                values.callChancePerHour_TelephoneValues.Evaluate(hour / 24f) * popularityMultiplier);
            if (chance <= 0f)
                continue;

            if (quests.TryAddRecruitmentQuest())
            {
                calls++;
                continue;
            }

            if (offerRoute)
            {
                offerRoute = false;
                if (quests.AddQuest(CreateQuest_Data.QuestType.Route))
                {
                    lastRouteQuestDay = values.currentDay_HourValues;
                    calls++;
                    continue;
                }
            }

            bool needsGuaranteedCall = hour >= 14 && calls < guaranteedCalls;
            if ((needsGuaranteedCall || Random.value < chance) &&
                quests.AddQuest(CreateQuest_Data.QuestType.Single))
                calls++;
        }

        dailyRingPending = calls > 0;
    }

    private void Update()
    {
        Main_Referencer references = Main_Referencer.Instance;
        if (!dailyRingPending || GameplayPause.IsPaused || Time.timeScale <= 0f ||
            references.manager.questManager.IsVoiceMailCoveredByPopup())
            return;

        dailyRingPending = false;
        if (!references.visual.openPhone.activeSelf)
        {
            StopRinging();
            StartRinging(-1f);
        }

        GameSaveSystem.RequestAutosave();
    }

    private void StartRinging(float delay)
    {
        Main_Referencer.Instance.visual.telephoneAnimator_Telephone.SetBool("Ringing", true);
        Main_Referencer.Instance.value.telephoneRinging = true;
        FmodB8.Play("Phone_Ring");
        ringRoutine = StartCoroutine(StopRingingAfter(delay));
    }

    internal void StartTutorialRinging()
    {
        if (ringRoutine == null)
            StartRinging(-1f);

        Animator phoneAnimator = Main_Referencer.Instance.visual.telephoneAnimator_Telephone;
        if (!hasTutorialAnimatorUpdateMode)
        {
            tutorialRingPreviousUpdateMode = phoneAnimator.updateMode;
            hasTutorialAnimatorUpdateMode = true;
        }
        phoneAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
        // GameplayPause freezes Animator.speed. Let this existing ringing clip
        // play while the rest of the game stays paused.
        phoneAnimator.speed = 1f;
        phoneAnimator.SetBool("Ringing", true);
    }

    internal void StopRinging()
    {
        if (ringRoutine != null)
        {
            StopCoroutine(ringRoutine);
            ringRoutine = null;
        }

        Animator phoneAnimator = Main_Referencer.Instance.visual.telephoneAnimator_Telephone;
        phoneAnimator.SetBool("Ringing", false);
        if (hasTutorialAnimatorUpdateMode)
        {
            phoneAnimator.updateMode = tutorialRingPreviousUpdateMode;
            phoneAnimator.speed = GameplayPause.IsPaused ? 0f : 1f;
            hasTutorialAnimatorUpdateMode = false;
        }
        Main_Referencer.Instance.value.telephoneRinging = false;
        FmodB8.Stop("Phone_Ring");
    }

    private bool RouteDayVerify()
    {
        int currentDay = Main_Referencer.Instance.value.currentDay_HourValues;
        int startDay = Main_Referencer.Instance.value.daysToStartRouteQuest_QuestValues;

        int routeCount = Main_Referencer.Instance.quest.routeQuests?.Length ?? 0;
        if (routeCount == 0)
            return false;

        int levelPerQuest = Mathf.Max(1, Mathf.CeilToInt(
            (float)Main_Referencer.Instance.value.maxPopularityLevel_Popularity /
            routeCount
        ));

        return currentDay > startDay &&
               (currentDay - startDay) % levelPerQuest == 0 &&
               lastRouteQuestDay != currentDay;
    }   
    
    private IEnumerator StopRingingAfter(float delay)
    {
        var animator = Main_Referencer.Instance.visual.telephoneAnimator_Telephone;

        if (delay < 0f)
        {
            // The Animator enters the ringing state on its next update.
            ringEndsAt = -1;
            yield return null;
            float duration = animator.GetCurrentAnimatorStateInfo(0).length;
            int repeats = Mathf.Max(1, Main_Referencer.Instance.value.ringingRepeats_TelephoneValues);
            delay = duration * repeats;
        }

        ringEndsAt = GameplayPause.TimeAsDouble + delay;
        yield return new WaitUntil(() => !GameplayPause.IsPaused &&
            GameplayPause.TimeAsDouble >= ringEndsAt);

        ringRoutine = null;
        StopRinging();
    }
    
    private void UpdatePhoneOutline()
    {
        var visual = Main_Referencer.Instance.visual;
        visual.openPhoneOutline.SetActive(isMouseOver && visual.openPhone.activeSelf);

        foreach (var outline in visual.closedPhoneOutlines)
        {
            outline.SetActive(isMouseOver);
        }
    }
    
    public void SetPhoneState(bool isOpen, bool playSound = false)
    {
        var visual = Main_Referencer.Instance.visual;
        var buttonTelephone = visual.phoneButton;
        var questManager = Main_Referencer.Instance.manager.questManager;
        bool stateChanged = visual.openPhone.activeSelf != isOpen;

        buttonTelephone.onClick.RemoveListener(questManager.OpenVoiceMail);
        buttonTelephone.onClick.RemoveListener(questManager.CloseVoiceMail);

        if (isOpen)
            dailyRingPending = false;

        if (!isOpen)
            buttonTelephone.onClick.AddListener(questManager.OpenVoiceMail);
        else
            buttonTelephone.onClick.AddListener(questManager.CloseVoiceMail);

        visual.openPhone.SetActive(isOpen);
        visual.closedPhone.SetActive(!isOpen);

        UpdatePhoneOutline();

        if (playSound && stateChanged)
            FmodB8.Play(isOpen ? "Open_Phone" : "Close_Phone");
    }
}
