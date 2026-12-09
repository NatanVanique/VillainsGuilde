using DG.Tweening;
using UnityEngine;

internal sealed class HorizontalTabTransition
{
    private const float Duration = 0.28f;
    private const Ease SlideEase = Ease.InOutCubic;

    private readonly RectTransform initial;
    private readonly RectTransform alternate;
    private readonly CanvasGroup initialGroup;
    private readonly CanvasGroup alternateGroup;
    private readonly float initialX;
    private readonly float alternateX;
    private readonly float exitDuration;
    private Sequence transition;

    internal HorizontalTabTransition(GameObject initial, GameObject alternate, float exitDuration = Duration)
    {
        this.initial = (RectTransform)initial.transform;
        this.alternate = (RectTransform)alternate.transform;
        initialGroup = initial.AddComponent<CanvasGroup>();
        alternateGroup = alternate.AddComponent<CanvasGroup>();
        initialX = this.initial.anchoredPosition.x;
        alternateX = this.alternate.anchoredPosition.x;
        this.exitDuration = exitDuration;
    }

    internal void Reset()
    {
        transition?.Kill();
        transition = null;
        SetPanel(alternate, alternateGroup, alternateX, false);
        SetPanel(initial, initialGroup, initialX, true);
    }

    internal void Complete() => transition?.Complete(withCallbacks: true);

    internal void ShowAlternate(bool showAlternate)
    {
        RectTransform incoming = showAlternate ? alternate : initial;
        RectTransform outgoing = showAlternate ? initial : alternate;
        CanvasGroup incomingGroup = showAlternate ? alternateGroup : initialGroup;
        CanvasGroup outgoingGroup = showAlternate ? initialGroup : alternateGroup;
        float incomingX = showAlternate ? alternateX : initialX;
        float outgoingX = showAlternate ? initialX : alternateX;

        if (!outgoing.gameObject.activeSelf)
            return;

        transition?.Kill();
        float offset = Mathf.Max(initial.rect.width, alternate.rect.width) * 0.2f;
        float direction = showAlternate ? 1f : -1f;

        if (!incoming.gameObject.activeSelf)
        {
            SetX(incoming, incomingX - direction * offset);
            incomingGroup.alpha = 0f;
            incoming.gameObject.SetActive(true);
        }

        outgoingGroup.blocksRaycasts = outgoingGroup.interactable = false;
        incomingGroup.blocksRaycasts = incomingGroup.interactable = true;
        transition = DOTween.Sequence()
            .SetUpdate(true)
            .SetLink(initial.parent.gameObject)
            .Join(DoTweenEffects_Commands.DoTweenAnchorPosX(incoming, incomingX, Duration, SlideEase))
            .Join(DoTweenEffects_Commands.DoTweenAnchorPosX(outgoing, outgoingX + direction * offset, exitDuration, SlideEase))
            .Join(incomingGroup.DOFade(1f, Duration).SetEase(SlideEase))
            .Join(outgoingGroup.DOFade(0f, exitDuration).SetEase(SlideEase))
            .InsertCallback(exitDuration, () => SetPanel(outgoing, outgoingGroup, outgoingX, false))
            .OnComplete(() => transition = null);
    }

    private static void SetPanel(RectTransform panel, CanvasGroup group, float x, bool visible)
    {
        SetX(panel, x);
        group.alpha = visible ? 1f : 0f;
        group.blocksRaycasts = group.interactable = visible;
        panel.gameObject.SetActive(visible);
    }

    private static void SetX(RectTransform panel, float x)
    {
        Vector2 position = panel.anchoredPosition;
        position.x = x;
        panel.anchoredPosition = position;
    }
}
