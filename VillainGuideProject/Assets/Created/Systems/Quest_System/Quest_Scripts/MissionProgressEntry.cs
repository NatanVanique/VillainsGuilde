using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;

public sealed class MissionProgressEntry : MonoBehaviour
{
    private const float CompletedDisplaySeconds = 1.25f;
    private const float FadeSeconds = 0.45f;

    [SerializeField] private TMP_Text missionTitle;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private RectTransform timeFill;
    [SerializeField] private CanvasGroup canvasGroup;

    private readonly LocalizedString completedLabel = new("Ui", "MissionCompleted_Ui");
    private LocalizedString questName;
    private float deadline;
    private float duration;
    private int displayedSeconds = -1;
    private bool completed;
    private Sequence completionSequence;

    internal void Initialize(CreateQuest_Data quest, float missionDeadline)
    {
        deadline = missionDeadline;
        duration = quest.timeToDoneSeconds;
        missionTitle.text = quest.name;
        questName = quest.questName;
        if (questName != null && !questName.IsEmpty)
            questName.StringChanged += SetMissionTitle;

        UpdateCountdown();
    }

    private void Update()
    {
        if (!completed)
            UpdateCountdown();
    }

    private void UpdateCountdown()
    {
        float remaining = Mathf.Max(0f, deadline - GameplayPause.TimeSeconds);
        SetFill(duration > 0f ? Mathf.Clamp01(remaining / duration) : 0f);

        int seconds = Mathf.CeilToInt(remaining);
        if (seconds == displayedSeconds)
            return;

        displayedSeconds = seconds;
        timerText.text = $"{seconds / 60:00}:{seconds % 60:00}";
    }

    internal void Complete()
    {
        completed = true;
        SetFill(0f);
        timerText.text = string.Empty;
        completedLabel.StringChanged += SetTimerText;

        completionSequence = DOTween.Sequence()
            .AppendInterval(CompletedDisplaySeconds)
            .Append(canvasGroup.DOFade(0f, FadeSeconds))
            .OnComplete(() => Destroy(gameObject));
    }

    private void SetFill(float remainingFraction)
    {
        timeFill.anchorMax = new Vector2(remainingFraction, 1f);
    }

    private void SetMissionTitle(string title)
    {
        missionTitle.text = title;
    }

    private void SetTimerText(string label)
    {
        timerText.text = label;
    }

    private void OnDestroy()
    {
        completionSequence?.Kill();
        if (questName != null)
            questName.StringChanged -= SetMissionTitle;

        if (completed)
            completedLabel.StringChanged -= SetTimerText;
    }
}
