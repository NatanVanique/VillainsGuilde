using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;

public sealed class BillView : MonoBehaviour
{
    [SerializeField] private CanvasGroup paper;
    [SerializeField] private UnityEngine.UI.ScrollRect charges;
    [SerializeField] private TMP_Text classLabel;
    [SerializeField] private TMP_Text employeesLabel;
    [SerializeField] private TMP_Text damagesLabel;
    [SerializeField] private RectTransform totalDivider;
    [SerializeField] private TMP_Text totalLabel;
    [SerializeField] private GameObject paymentOptions;
    [SerializeField] private UnityEngine.UI.Button payButton;
    [SerializeField] private UnityEngine.UI.Button declineButton;
    [SerializeField] private UnityEngine.UI.Button consequencesButton;

    private readonly List<GameObject> detailRows = new();
    private TMP_Text classAmount;
    private TMP_Text employeesAmount;
    private TMP_Text damagesAmount;
    private TMP_Text totalAmount;
    private CanvasGroup titles;
    private RectTransform titleThe;
    private RectTransform titleBill;
    private Vector2 theRest;
    private Vector2 billRest;
    private RectTransform room;
    private Vector2 roomRest;
    private Sequence entrance;

    internal UnityEngine.UI.Button PayButton => payButton;
    internal UnityEngine.UI.Button NotPayButton => declineButton;

    internal bool IsReady => paper.interactable;

    internal void Initialize(RectTransform the, RectTransform bill, Action pay, Action decline)
    {
        titleThe = the;
        titleBill = bill;
        theRest = the.anchoredPosition;
        billRest = bill.anchoredPosition;
        var titleLayer = new GameObject("Bill Titles", typeof(RectTransform), typeof(CanvasGroup));
        var titleRect = (RectTransform)titleLayer.transform;
        titleRect.SetParent(transform, false);
        titleRect.anchorMin = Vector2.zero;
        titleRect.anchorMax = Vector2.one;
        titleRect.pivot = ((RectTransform)transform).pivot;
        titleRect.offsetMin = Vector2.zero;
        titleRect.offsetMax = Vector2.zero;
        the.SetParent(titleRect, false);
        bill.SetParent(titleRect, false);
        titles = titleLayer.GetComponent<CanvasGroup>();
        titles.blocksRaycasts = false;

        classAmount = ConfigureRow(classLabel, 30f, 0f);
        employeesAmount = ConfigureRow(employeesLabel, 30f, 0f);
        damagesAmount = ConfigureRow(damagesLabel, 30f, 0f);
        totalAmount = ConfigureRow(totalLabel, 34f, 0f);

        payButton.onClick.AddListener(() => pay());
        declineButton.onClick.AddListener(() => decline());
        consequencesButton.onClick.AddListener(() => decline());
        Hide();
    }

    internal void Show(bool animate, RectTransform roomContent)
    {
        gameObject.SetActive(true);
        UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
        paper.gameObject.SetActive(!animate);
        paper.alpha = animate ? 0f : 1f;
        paper.interactable = !animate;
        titles.gameObject.SetActive(animate);
        ResetScroll();
        if (!animate)
            return;

        room = roomContent;
        if (room != null)
            roomRest = room.anchoredPosition;

        var titleRect = (RectTransform)titles.transform;
        titles.alpha = 1f;
        Canvas.ForceUpdateCanvases();
        titleThe.anchoredPosition = AboveScreen(titleThe, theRest);
        titleBill.anchoredPosition = AboveScreen(titleBill, billRest);

        entrance = DOTween.Sequence().SetUpdate(true);
        entrance.AppendCallback(() => FmodB8.Play("Letters_Fall"));
        entrance.Append(titleThe.DOAnchorPos(theRest, 0.36f).SetEase(Ease.InQuad));
        entrance.AppendCallback(() => titleThe.anchoredPosition = theRest);
        entrance.Append(Impact(titleRect, 22f, 0.21f));
        entrance.Append(titleBill.DOAnchorPos(billRest, 0.30f).SetEase(Ease.InQuad));
        entrance.AppendCallback(() => titleBill.anchoredPosition = billRest);
        entrance.Append(Impact(titleRect, 35f, 0.30f));
        entrance.AppendInterval(0.40f);
        entrance.Append(titles.DOFade(0f, 0.28f));
        entrance.AppendCallback(() =>
        {
            titles.gameObject.SetActive(false);
            paper.gameObject.SetActive(true);
            ResetScroll();
        });
        entrance.Append(paper.DOFade(1f, 0.25f));
        entrance.OnComplete(() =>
        {
            entrance = null;
            room = null;
            paper.interactable = true;
        });
    }

    private static Vector2 AboveScreen(RectTransform word, Vector2 restingPosition)
    {
        var parent = (RectTransform)word.parent;
        float lowerEdge = parent.InverseTransformPoint(word.TransformPoint(word.rect.min)).y;
        return restingPosition + Vector2.up * (parent.rect.yMax - lowerEdge + 48f);
    }

    private Tween Impact(RectTransform titleRect, float strength, float duration)
    {
        return DOVirtual.Float(0f, 1f, duration, progress =>
        {
            float falloff = (1f - progress) * (1f - progress);
            Vector2 offset = new Vector2(
                Mathf.Sin(progress * Mathf.PI * 9f) * 0.35f,
                -Mathf.Cos(progress * Mathf.PI * 8f)) * (strength * falloff);
            titleRect.anchoredPosition = offset;
            if (room != null)
                room.anchoredPosition = roomRest + offset;
        }).SetEase(Ease.Linear);
    }

    internal void Hide()
    {
        entrance?.Kill();
        entrance = null;
        if (room != null)
            room.anchoredPosition = roomRest;
        room = null;
        ((RectTransform)titles.transform).anchoredPosition = Vector2.zero;
        titleThe.anchoredPosition = theRest;
        titleBill.anchoredPosition = billRest;
        paper.interactable = false;
        gameObject.SetActive(false);
    }

    internal void ClearDetails()
    {
        foreach (var row in detailRows)
        {
            row.SetActive(false);
            Destroy(row);
        }
        detailRows.Clear();
    }

    internal void SetCanPay(bool canPay)
    {
        paymentOptions.SetActive(canPay);
        consequencesButton.gameObject.SetActive(!canPay);
    }

    internal void SetAmounts(long classCost, long employees, long damages, long total)
    {
        classAmount.text = classCost.ToString("N0");
        employeesAmount.text = employees.ToString("N0");
        damagesAmount.text = damages.ToString("N0");
        totalAmount.text = total.ToString("N0");
    }

    internal void AddEmployee(string name, LocalizedString localizedName, int cost)
    {
        AddDetail(name, localizedName, cost, damagesLabel.transform.GetSiblingIndex());
    }

    internal void AddDamage(string name, LocalizedString localizedName, int cost)
    {
        AddDetail(name, localizedName, cost, totalDivider.GetSiblingIndex());
    }

    private void AddDetail(string name, LocalizedString localizedName, int cost, int index)
    {
        TMP_Text label = CreateText(name, charges.content, employeesLabel);
        label.transform.SetSiblingIndex(index);
        label.fontStyle = FontStyles.Normal;
        label.text = name;
        ConfigureRow(label, 24f, 22f).text = cost.ToString("N0");
        detailRows.Add(label.gameObject);

        if (localizedName != null && !localizedName.IsEmpty)
            localizedName.GetLocalizedStringAsync().Completed += operation =>
            {
                if (label != null && !string.IsNullOrWhiteSpace(operation.Result))
                    label.text = operation.Result;
            };
    }

    private static TMP_Text ConfigureRow(TMP_Text label, float size, float indent)
    {
        label.enableAutoSizing = true;
        label.fontSizeMin = size * 0.7f;
        label.fontSizeMax = size;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Truncate;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;
        label.richText = false;
        label.margin = new Vector4(indent, 0f, 145f, 0f);
        label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size + 6f);

        TMP_Text amount = CreateText("Amount", label.transform, label);
        amount.alignment = TextAlignmentOptions.MidlineRight;
        amount.enableAutoSizing = true;
        amount.fontSizeMin = 12f;
        amount.fontSizeMax = size;
        amount.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform rect = amount.rectTransform;
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(-140f, 0f);
        rect.offsetMax = Vector2.zero;
        return amount;
    }

    private static TMP_Text CreateText(string name, Transform parent, TMP_Text style)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        var text = obj.GetComponent<TextMeshProUGUI>();
        text.font = style.font;
        text.fontSharedMaterial = style.fontSharedMaterial;
        text.color = style.color;
        text.fontStyle = style.fontStyle;
        text.raycastTarget = false;
        return text;
    }

    private void ResetScroll()
    {
        UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(charges.content);
        charges.StopMovement();
        charges.verticalNormalizedPosition = 1f;
    }
}
