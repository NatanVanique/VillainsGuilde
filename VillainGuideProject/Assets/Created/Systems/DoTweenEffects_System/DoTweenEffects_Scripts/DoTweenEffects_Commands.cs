using System;
using UnityEngine;
using DG.Tweening;
using UnityEngine.UI;

public static class DoTweenEffects_Commands
{

    public static Sequence DoTweenLoseHealth(Image image, Sprite lostSprite, Vector3 originalScale,
        float duration, float intensity, Action onSpriteChanged)
    {
        Sequence sequence = DOTween.Sequence();
        sequence.Append(image.transform.DOScale(originalScale * 0.6f, duration * 0.5f).SetEase(Ease.InBack));
        sequence.AppendCallback(() =>
        {
            image.sprite = lostSprite;
            onSpriteChanged();
        });
        sequence.Append(image.transform.DOScale(originalScale, duration * 0.5f).SetEase(Ease.OutBack, intensity));
        return sequence;
    }

    public static void DoTweenHover(Transform target, float intensity, float duration)
    {
        target.DOKill();

        Vector3 originalScale = target.localScale;

        DoTweenScale(target, originalScale * (1f + intensity), duration, Ease.OutBack);
    }

    public static void DoTweenHoverExit(Transform target, float duration)
    {
        target.DOKill();

        DoTweenScale(target, Vector3.one, duration, Ease.OutQuad);
    }

    public static Tween DoTweenScale(Transform target, Vector3 scale, float duration, Ease ease)
    {
        return target.DOScale(scale, duration).SetEase(ease);
    }

    public static void DoTweenShowPanel(GameObject panel, float duration, float intensity)
    {
        panel.transform.DOComplete();
        panel.transform.DOKill();
        panel.SetActive(true);
        DoTweenPop(panel.transform, duration, intensity);
    }

    public static void DoTweenHidePanel(GameObject panel)
    {
        panel.transform.DOComplete();
        panel.transform.DOKill();
        panel.SetActive(false);
    }

    public static Tween DoTweenAnchorPosX(RectTransform target, float positionX, float duration, Ease ease)
    {
        target.DOKill();
        return target.DOAnchorPosX(positionX, duration).SetEase(ease);
    }

    public static Tween DoTweenAnchorPosY(RectTransform target, float positionY, float duration, Ease ease)
    {
        return target.DOAnchorPosY(positionY, duration).SetEase(ease);
    }

    public static void DoTweenAnchorPosYAndHeight(RectTransform target, float positionY, float height, float duration, Ease ease)
    {
        target.DOKill();
        target.DOAnchorPosY(positionY, duration).SetEase(ease).SetUpdate(true);
        target.DOSizeDelta(new Vector2(target.sizeDelta.x, height), duration).SetEase(ease).SetUpdate(true);
    }

    public static Tween DoTweenPop(Transform target, float duration, float intensity, float startScale = 0f)
    {
        Vector3 originalScale = target.localScale;
        target.localScale = originalScale * startScale;

        return target.DOScale(originalScale, duration).SetEase(Ease.OutBack, intensity);
    }
    
    public static void DoTweenSpin(Transform target, float duration, float angle)
    {
        target.DOLocalRotate(new Vector3(0, 0, angle), duration).SetEase(Ease.InOutSine).SetUpdate(true);
    }
    
    public static Tween DoTweenSquash(Transform target, float duration, float intensity)
    {
        target.DOComplete();
        target.DOKill();
        Vector3 squashObjOriginalScale = target.localScale;

        Vector3 squashScale = new Vector3(squashObjOriginalScale.x * (1f + intensity), 
            squashObjOriginalScale.y * (1f - intensity * 0.6f), squashObjOriginalScale.z);

        Vector3 stretchScale = new Vector3(squashObjOriginalScale.x * 0.9f, 
            squashObjOriginalScale.y * 1.12f, squashObjOriginalScale.z);

        Sequence sequence = DOTween.Sequence().SetTarget(target);
        
        sequence.Append(target.DOScale(squashScale, duration * 0.25f).SetEase(Ease.OutQuad));
        sequence.Append(target.DOScale(stretchScale, duration * 0.3f).SetEase(Ease.OutBack));
        sequence.Append(target.DOScale(squashObjOriginalScale, duration * 0.45f).SetEase(Ease.OutElastic, 0.5f, 0.5f));
        sequence.OnComplete(() => target.localScale = squashObjOriginalScale);
        
        return sequence;
    }
}
