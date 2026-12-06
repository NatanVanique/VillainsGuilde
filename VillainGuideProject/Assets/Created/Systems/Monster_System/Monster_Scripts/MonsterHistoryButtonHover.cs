using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

public sealed class MonsterHistoryButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private GameObject outline;

    private Vector3 originalScale;
    private Tween scaleTween;

    private void Awake()
    {
        originalScale = transform.localScale;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        SetHovered(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        SetHovered(false);
    }

    private void SetHovered(bool hovered)
    {
        outline.SetActive(hovered);
        scaleTween?.Kill();
        scaleTween = transform.DOScale(originalScale * (hovered ? 1.05f : 1f), 0.22f)
            .SetEase(hovered ? Ease.OutBack : Ease.OutCubic)
            .SetUpdate(true);
    }

    private void OnDisable()
    {
        scaleTween?.Kill();
        transform.localScale = originalScale;
        outline.SetActive(false);
    }
}
