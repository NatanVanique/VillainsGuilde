using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using Random = UnityEngine.Random;

public sealed class TelephoneManager : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private int lastRouteQuestDay = -1;
    private bool isMouseOver;
    private Coroutine tickRoutine;
    private Coroutine ringRoutine;
    private double nextTickAt;
    private double ringEndsAt;
    private int callCountDay = -1;
    private int callsToday;
    private AnimatorUpdateMode tutorialRingPreviousUpdateMode;
    private bool hasTutorialAnimatorUpdateMode;

    private float TickInterval => Mathf.Max(0f,
        Main_Referencer.Instance.value.dayInMinutes_HourValues * 60f / 24f *
        Main_Referencer.Instance.value.hoursToTryTick_TelephoneValues);
    
    private void Start()
    {
        Main_Referencer.Instance.visual.telephoneAnimator_Telephone.SetBool("Ringing", false);
        SetPhoneState(isOpen: false);
        tickRoutine = StartCoroutine(TickTelephone(TickInterval));
    }

    internal void CaptureState(GameplaySaveData data)
    {
        data.lastRouteQuestDay = lastRouteQuestDay;
        data.secondsToPhoneTick = SecondsRemaining(nextTickAt);
        data.phoneOpen = Main_Referencer.Instance.visual.openPhone.activeSelf;
        data.phoneRinging = Main_Referencer.Instance.value.telephoneRinging;
        data.ringSecondsRemaining = ringEndsAt < 0 ? -1f : SecondsRemaining(ringEndsAt);
        data.callCountDay = callCountDay;
        data.callsToday = callsToday;
    }

    internal void RestoreState(GameplaySaveData data)
    {
        if (tickRoutine != null) StopCoroutine(tickRoutine);
        StopRinging();

        lastRouteQuestDay = data.lastRouteQuestDay;
        tickRoutine = StartCoroutine(TickTelephone(data.secondsToPhoneTick));
        SetPhoneState(data.phoneOpen);
        callCountDay = data.callCountDay;
        callsToday = data.callsToday;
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

    private IEnumerator TickTelephone(float delay)
    {
        while (true)
        {
            nextTickAt = GameplayPause.TimeAsDouble + delay;
            yield return new WaitUntil(() => !GameplayPause.IsPaused &&
                GameplayPause.TimeAsDouble >= nextTickAt);
            TryRinging();
            delay = TickInterval;
        }
    }

    private void TryRinging()
    {
        ValuesReferencer values = Main_Referencer.Instance.value;
        if (values.curState_GameValues == ValuesReferencer.GameStates.Tutorial)
            return;

        if (values.telephoneRinging)
            return;

        int currentDay = values.currentDay_HourValues;
        if (callCountDay != currentDay)
        {
            callCountDay = currentDay;
            callsToday = 0;
        }

        int currentHour = values.currentHour_HourValues;

        float hourlyChance = values.callChancePerHour_TelephoneValues.Evaluate(currentHour / 24f);
        int popularity = Mathf.Max(1, values.popularityLevel_Popularity);
        float popularityMultiplier = 0.75f + (popularity - 1) * 0.14f;
        float chance = Mathf.Clamp01(hourlyChance * popularityMultiplier);

        if (chance <= 0f)
        {
            return;
        }

        if (RouteDayVerify())
        {
            RingingTelephone();
            return;
        }

        int maximumCalls = 2 + (popularity - 1) / 2;
        if (callsToday >= maximumCalls)
            return;

        int guaranteedCalls = 1 + (popularity - 1) / 3;
        bool needsGuaranteedCall = currentHour >= 14 && callsToday < guaranteedCalls;
        if (needsGuaranteedCall || Random.value < chance)
        {
            RingingTelephone();
        }
    }

    private void RingingTelephone()
    {
        Main_Referencer references = Main_Referencer.Instance;
        CreateQuest_Data.QuestType type = RouteDayVerify()
            ? CreateQuest_Data.QuestType.Route
            : CreateQuest_Data.QuestType.Single;
        if (!references.manager.questManager.AddQuest(type))
            return;

        callsToday++;

        if (type == CreateQuest_Data.QuestType.Route)
            lastRouteQuestDay = references.value.currentDay_HourValues;

        StartRinging(-1f);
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

        int levelPerQuest = Mathf.Max(1, Mathf.CeilToInt(
            (float)Main_Referencer.Instance.value.maxPopularityLevel_Popularity /
            Main_Referencer.Instance.quest.routeQuests.Length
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
