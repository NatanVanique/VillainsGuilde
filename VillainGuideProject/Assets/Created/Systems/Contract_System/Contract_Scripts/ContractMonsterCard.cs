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
    [SerializeField] private UnityEngine.UI.Button infoButton;

    private LocalizedString localizedName;
    private Vector3 normalScale;
    private Tween hoverTween;

    internal UnityEngine.UI.Button InfoButton => infoButton;

    private void Awake() => normalScale = transform.localScale;

    internal void Bind(CreateMonster_Data profile, Action onSelected)
    {
        portrait.sprite = profile.icon != null ? profile.icon : profile.bigImage;
        monsterName.text = profile.name.EndsWith("Data", StringComparison.Ordinal)
            ? profile.name[..^4] : profile.name;
        localizedName = profile.monsterName;
        if (localizedName != null && !localizedName.IsEmpty)
            localizedName.StringChanged += UpdateName;

        infoButton.onClick.AddListener(() => onSelected());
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
