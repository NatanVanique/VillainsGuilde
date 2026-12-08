using UnityEngine;
using UnityEngine.EventSystems;
using DG.Tweening;
using UnityEngine.UI;

public sealed class ButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private float normalScale = 0.8f;
    [SerializeField] private float hoverScale = 1f;
    [SerializeField] private float pressedScale = 1.2f;
    [SerializeField] private float duration = 0.22f;
    [SerializeField] private float pressDuration = 0.08f;

    private Vector3 originalScale;
    private Tween scaleTween;
    private Button button;
    private bool hovered;
    private bool pressed;

    private void Awake()
    {
        button = GetComponent<Button>();
        originalScale = transform.localScale;
        transform.localScale = originalScale * normalScale;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovered = true;
        if (!pressed && CanInteract())
            AnimateScale(hoverScale, duration, Ease.OutCubic);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
        if (!pressed)
            AnimateScale(normalScale, duration, Ease.OutCubic);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || !CanInteract())
            return;

        pressed = true;
        AnimateScale(pressedScale, pressDuration, Ease.OutCubic);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || !pressed)
            return;

        pressed = false;
        float restingScale = hovered && CanInteract() ? hoverScale : normalScale;
        if (scaleTween.IsActive())
            scaleTween.OnComplete(() => AnimateScale(restingScale, duration, Ease.OutCubic));
        else
            AnimateScale(restingScale, duration, Ease.OutCubic);
    }

    private bool CanInteract()
    {
        return button == null || (button.isActiveAndEnabled && button.IsInteractable());
    }

    private void AnimateScale(float scale, float animationDuration, Ease ease)
    {
        scaleTween?.Kill();

        scaleTween = DoTweenEffects_Commands.DoTweenScale(
            transform, originalScale * scale, animationDuration, ease).SetUpdate(true);
    }

    private void OnDisable()
    {
        hovered = false;
        pressed = false;
        scaleTween?.Kill();
        scaleTween = null;
        transform.localScale = originalScale * normalScale;
    }
}
