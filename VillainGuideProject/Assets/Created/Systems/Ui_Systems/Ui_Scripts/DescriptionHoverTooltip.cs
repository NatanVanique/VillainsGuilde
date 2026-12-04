using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;

[RequireComponent(typeof(RectTransform))]
public sealed class DescriptionHoverTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler
{
    [SerializeField] private CanvasGroup panelPrefab;
    [SerializeField] private LocalizedString text;
    [SerializeField, Min(0)] private float gap = 24f;

    private Coroutine showRoutine;
    private CanvasGroup panel;
    private Bounds panelBounds;
    private Vector2 pointerPosition;
    private Camera pointerCamera;

    public void SetText(LocalizedString value)
    {
        Hide();
        text = value;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        Hide();
        pointerPosition = eventData.position;
        pointerCamera = eventData.enterEventCamera;
        if (panelPrefab && text != null && !text.IsEmpty)
            showRoutine = StartCoroutine(Show());
    }

    public void OnPointerExit(PointerEventData eventData) => Hide();

    public void OnPointerMove(PointerEventData eventData)
    {
        pointerPosition = eventData.position;
        if (panel)
            PositionPanel();
    }

    private IEnumerator Show()
    {
        var lookup = LocalizationSettings.StringDatabase.GetTableEntryAsync(
            text.TableReference, text.TableEntryReference, fallbackBehavior: text.FallbackState);
        yield return lookup;

        if (lookup.Status != AsyncOperationStatus.Succeeded || lookup.Result.Entry == null)
            yield break;

        string caption = lookup.Result.Entry.GetLocalizedString();
        Canvas canvas = GetComponentInParent<Canvas>();
        if (string.IsNullOrWhiteSpace(caption) || !canvas)
            yield break;

        Canvas rootCanvas = canvas.rootCanvas;
        pointerCamera = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : rootCanvas.worldCamera ? rootCanvas.worldCamera : pointerCamera;
        panel = Instantiate(panelPrefab, rootCanvas.transform);
        panel.blocksRaycasts = false;
        panel.interactable = false;
        var label = panel.GetComponentInChildren<TMP_Text>(true);
        label.text = caption;
        panel.gameObject.SetActive(true);

        var rect = (RectTransform)panel.transform;
        var container = (RectTransform)rect.parent;
        rect.anchorMin = rect.anchorMax = container.pivot;
        rect.pivot = new Vector2(0.5f, 0.5f);
        panelBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(rect);
        PositionPanel();
    }

    private void PositionPanel()
    {
        var rect = (RectTransform)panel.transform;
        var container = (RectTransform)rect.parent;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(container, pointerPosition, pointerCamera, out Vector2 point))
            return;

        Rect bounds = container.rect;
        float halfWidth = panelBounds.extents.x;
        float halfHeight = panelBounds.extents.y;
        float y = point.y - gap - halfHeight;
        if (y - halfHeight < bounds.yMin && point.y < bounds.center.y)
            y = point.y + gap + halfHeight;

        rect.anchoredPosition = new Vector2(
            ClampCenter(point.x, bounds.xMin, bounds.xMax, halfWidth),
            ClampCenter(y, bounds.yMin, bounds.yMax, halfHeight)) - (Vector2)panelBounds.center;
    }

    private static float ClampCenter(float value, float min, float max, float halfSize) =>
        max - min > 2f * halfSize ? Mathf.Clamp(value, min + halfSize, max - halfSize) : (min + max) * 0.5f;

    private void OnDisable() => Hide();

    private void Hide()
    {
        if (showRoutine != null)
        {
            StopCoroutine(showRoutine);
            showRoutine = null;
        }

        if (panel)
        {
            panel.gameObject.SetActive(false);
            Destroy(panel.gameObject);
            panel = null;
        }
    }
}
