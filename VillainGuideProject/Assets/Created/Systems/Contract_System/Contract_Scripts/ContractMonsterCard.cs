using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Localization;

public sealed class ContractMonsterCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private TMP_Text monsterName;
    [SerializeField] private UnityEngine.UI.Image portrait;
    [SerializeField] private UnityEngine.UI.Image background;
    [SerializeField] private UnityEngine.UI.Button infoButton;

    private LocalizedString localizedName;
    private Vector3 prefabScale;
    private Vector3 normalScale;
    private Tween hoverTween;
    private Action onSelected;
    private bool interactionEnabled = true;

    internal UnityEngine.UI.Button InfoButton => infoButton;
    internal GameObject Background => background != null ? background.gameObject : null;

    private void Awake()
    {
        prefabScale = transform.localScale;
        normalScale = prefabScale;
    }

    internal void SetLayoutScale(float scale)
    {
        hoverTween?.Kill();
        normalScale = prefabScale * scale;
        transform.localScale = normalScale;
    }

    internal void PlayEntry(float delay)
    {
        hoverTween?.Kill();
        transform.localScale = normalScale;
        hoverTween = DoTweenEffects_Commands.DoTweenPop(transform, 0.28f, 1.8f, 0.8f)
            .SetDelay(delay)
            .SetUpdate(true)
            .SetLink(gameObject);
    }

    internal void Bind(CreateMonster_Data profile, Action onSelected)
    {
        portrait.sprite = profile.bigImage;
        portrait.preserveAspect = true;
        monsterName.text = profile.name.EndsWith("Data", StringComparison.Ordinal)
            ? profile.name[..^4] : profile.name;
        localizedName = profile.monsterName;
        if (localizedName != null && !localizedName.IsEmpty)
            localizedName.StringChanged += UpdateName;

        this.onSelected = onSelected;
        infoButton.interactable = interactionEnabled;
        infoButton.onClick.AddListener(SelectCard);
    }

    internal void SetInteractionEnabled(bool enabled)
    {
        interactionEnabled = enabled;
        if (infoButton != null)
            infoButton.interactable = enabled;
    }

    private void SelectCard()
    {
        if (interactionEnabled)
            onSelected?.Invoke();
    }

    private void UpdateName(string value) => monsterName.text = value;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (eventData is ExtendedPointerEventData { device: Mouse })
            AnimateHover(normalScale * 1.04f);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (eventData is ExtendedPointerEventData { device: Mouse })
            AnimateHover(normalScale);
    }

    private void AnimateHover(Vector3 scale)
    {
        hoverTween?.Kill();
        hoverTween = transform.DOScale(scale, 0.16f).SetEase(Ease.OutCubic).SetUpdate(true);
    }

    private void OnDisable()
    {
        hoverTween?.Kill();
        transform.localScale = normalScale;
    }

    private void OnDestroy()
    {
        if (localizedName != null && !localizedName.IsEmpty)
            localizedName.StringChanged -= UpdateName;
    }
}
