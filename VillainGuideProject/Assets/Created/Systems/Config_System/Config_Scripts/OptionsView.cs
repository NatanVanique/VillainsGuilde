using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class OptionsView : MonoBehaviour
{
    private const float FadeDuration = 0.14f;
    private const float SlideDuration = 0.24f;
    private const float SlideDistance = 100f;
    private static readonly Color HoverPink = new Color32(220, 73, 146, 255);
    private static readonly Color LanguageBlue = new(0.2333001f, 0.81886786f, 0.80033726f);

    [SerializeField] private Image Shade;
    [SerializeField] private GameObject Home;
    [SerializeField] private GameObject Audio;
    [SerializeField] private GameObject Languages;
    [SerializeField] private Button englishButton;
    [SerializeField] private Button spanishButton;
    [SerializeField] private Button portugueseButton;
    [SerializeField] private GameObject PausedLabel;
    [SerializeField] private Button ExitButton;
    [SerializeField] private Button MenuButton;
    [SerializeField] private GameObject MenuConfirmation;
    [SerializeField] private Button ConfirmMenu;
    [SerializeField] private Button CancelMenu;
    [SerializeField] private GameObject ExitConfirmation;
    [SerializeField] private Button ConfirmExit;
    [SerializeField] private Button CancelExit;
    [SerializeField] private OptionsAudio audioSettings;

    private readonly Dictionary<Button, Tween> hoverScales = new();
    private readonly Dictionary<Button, Color> languageColors = new();
    private Button selectedLanguage;
    private ConfigManager manager;
    private CanvasGroup overlay;
    private RectTransform pointer;
    private GameObject page;
    private GameObject confirmation;
    private Button confirmationOpener;
    private Button hoveredButton;
    private Color originalHoverColor;
    private Tween hoverTint;
    private Tween fade;
    private Sequence slide;

    internal bool IsInitialized => overlay != null;
    internal bool IsOpen => overlay.gameObject.activeSelf;
    internal bool IsTransitioning => slide.IsActive() || fade.IsActive();

    internal void Initialize(ConfigManager config, Sprite pointerSprite, bool gameplay)
    {
        manager = config;
        CreateOverlay(config.transform, pointerSprite);
        PausedLabel.SetActive(gameplay);
        MenuButton.gameObject.SetActive(gameplay);
        foreach (Button button in new[] { englishButton, spanishButton, portugueseButton })
            languageColors.Add(button, button.targetGraphic.color);

        foreach (Button button in new[] { ConfirmMenu, CancelMenu, ConfirmExit, CancelExit, audioSettings.TestButton })
        {
            Transform target = button.transform;
            hoverScales[button] = target.DOScaleX(target.localScale.x * 1.15f, 0.2f)
                .SetEase(Ease.OutBack).SetUpdate(true).SetAutoKill(false).SetLink(button.gameObject).Pause();
        }
        audioSettings.Initialize(config);
        ResetPage();
    }

    public void ShowAudio() => SlideTo(Audio, Vector2.up);
    public void ShowLanguages() => SlideTo(Languages, Vector2.up);
    public void SelectLanguage(string code) => manager.SetLanguage(code);
    public void AskToReturnToMenu() => OpenConfirmation(MenuButton, MenuConfirmation);
    public void AskToQuit() => OpenConfirmation(ExitButton, ExitConfirmation);
    public void ReturnToMenu() => manager.ReturnToMenu();
    public void Quit() => manager.Quit();

    internal void HighlightLanguage(string code)
    {
        selectedLanguage = code switch
        {
            "en" => englishButton,
            "es" => spanishButton,
            "pt-BR" => portugueseButton,
            _ => null
        };

        foreach (var (button, color) in languageColors)
        {
            if (button != hoveredButton)
                button.targetGraphic.color = LanguageColor(button, color);
        }
    }

    private Color LanguageColor(Button button, Color original) =>
        button == selectedLanguage ? new Color(LanguageBlue.r, LanguageBlue.g, LanguageBlue.b, original.a) : original;

    internal void Show()
    {
        ResetPage();
        EventSystem.current.SetSelectedGameObject(null);
        overlay.alpha = 0f;
        overlay.interactable = true;
        overlay.gameObject.SetActive(true);
        fade = overlay.DOFade(1f, FadeDuration).SetUpdate(true);
    }

    internal void Hide(Action finished)
    {
        ClearHover();
        audioSettings.SaveVolumes();
        overlay.interactable = false;
        fade = overlay.DOFade(0f, FadeDuration).SetUpdate(true).OnComplete(() =>
        {
            overlay.gameObject.SetActive(false);
            finished();
        });
    }

    internal bool GoBack()
    {
        if (confirmation != null)
            CancelConfirmation();
        else if (page != Home)
            SlideTo(Home, Vector2.down);
        else
            return false;

        return true;
    }

    private void ResetPage()
    {
        CancelConfirmation();
        Audio.SetActive(false);
        Languages.SetActive(false);
        Home.SetActive(true);
        page = Home;
    }

    private void SlideTo(GameObject next, Vector2 direction)
    {
        if (slide.IsActive() || page == next)
            return;

        ClearHover();
        EventSystem.current.SetSelectedGameObject(null);
        overlay.interactable = false;

        GameObject previous = page;
        var from = (RectTransform)previous.transform;
        var to = (RectTransform)next.transform;
        Vector2 fromOrigin = from.anchoredPosition;
        Vector2 toOrigin = to.anchoredPosition;
        Vector2 offset = direction * SlideDistance;
        CanvasGroup fromGroup = GetPageGroup(previous);
        CanvasGroup toGroup = GetPageGroup(next);
        fromGroup.blocksRaycasts = false;
        toGroup.blocksRaycasts = false;
        to.anchoredPosition = toOrigin - offset;
        toGroup.alpha = 0f;
        next.SetActive(true);
        if (next == Audio)
            audioSettings.RefreshSliders();
        if (previous == Audio)
            audioSettings.SaveVolumes();

        float halfway = SlideDuration * 0.5f;
        slide = DOTween.Sequence().SetUpdate(true)
            .Append(from.DOAnchorPos(fromOrigin + offset, SlideDuration).SetEase(Ease.InCubic))
            .Join(to.DOAnchorPos(toOrigin, SlideDuration).SetEase(Ease.OutCubic))
            .Insert(0f, fromGroup.DOFade(0f, halfway))
            .Insert(halfway, toGroup.DOFade(1f, halfway))
            .OnComplete(() =>
            {
                previous.SetActive(false);
                from.anchoredPosition = fromOrigin;
                to.anchoredPosition = toOrigin;
                fromGroup.alpha = toGroup.alpha = 1f;
                fromGroup.blocksRaycasts = toGroup.blocksRaycasts = true;
                page = next;
                overlay.interactable = true;
            });
    }

    private static CanvasGroup GetPageGroup(GameObject target) =>
        target.TryGetComponent(out CanvasGroup group) ? group : target.AddComponent<CanvasGroup>();

    private void OpenConfirmation(Button opener, GameObject prompt)
    {
        CancelConfirmation();
        confirmationOpener = opener;
        confirmation = prompt;
        opener.gameObject.SetActive(false);
        prompt.SetActive(true);
    }

    public void CancelConfirmation()
    {
        ClearHover();
        if (confirmation == null)
            return;

        foreach (Tween scale in hoverScales.Values)
            scale.Rewind();
        confirmation.SetActive(false);
        confirmationOpener.gameObject.SetActive(true);
        confirmation = null;
        confirmationOpener = null;
    }

    public void PointerEnter(Button button)
    {
        if (!button.IsInteractable() || hoveredButton == button)
            return;

        ClearHover();
        hoveredButton = button;
        Graphic background = button.targetGraphic;
        originalHoverColor = background.color;
        Color pink = HoverPink;
        pink.a = originalHoverColor.a;
        hoverTint = background.DOColor(pink, 0.1f).SetUpdate(true);
        if (hoverScales.TryGetValue(button, out Tween scale))
            scale.PlayForward();
        pointer.gameObject.SetActive(button != audioSettings.TestButton);
    }

    public void PointerExit(Button button)
    {
        if (hoveredButton == button)
            ClearHover();
    }

    private void ClearHover()
    {
        if (hoveredButton == null)
            return;

        hoverTint.Kill();
        hoveredButton.targetGraphic.color = languageColors.TryGetValue(hoveredButton, out Color languageColor)
            ? LanguageColor(hoveredButton, languageColor)
            : originalHoverColor;
        if (hoverScales.TryGetValue(hoveredButton, out Tween scale))
            scale.PlayBackwards();
        hoveredButton = null;
        pointer.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if (hoveredButton == null)
            return;
        if (!hoveredButton.gameObject.activeInHierarchy || !hoveredButton.IsInteractable())
        {
            ClearHover();
            return;
        }

        if (!pointer.gameObject.activeSelf)
            return;

        var rect = (RectTransform)hoveredButton.transform;
        Vector3 left = rect.TransformPoint(new Vector2(rect.rect.xMin, rect.rect.center.y));
        Vector3 position = transform.InverseTransformPoint(left);
        pointer.localPosition = new Vector3(position.x - 32f, position.y, 0f);
    }

    private void CreateOverlay(Transform parent, Sprite pointerSprite)
    {
        var root = new GameObject("Options_Overlay", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        root.transform.SetParent(parent, false);
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;
        overlay = root.GetComponent<CanvasGroup>();
        root.SetActive(false);

        var panel = (RectTransform)transform;
        panel.SetParent(root.transform, false);
        panel.localScale = Vector3.one;
        panel.anchoredPosition3D = Vector3.zero;
        panel.localRotation = Quaternion.identity;
        gameObject.SetActive(true);

        RectTransform shade = Shade.rectTransform;
        shade.SetParent(root.transform, false);
        shade.SetAsFirstSibling();
        shade.anchorMin = Vector2.zero;
        shade.anchorMax = Vector2.one;
        shade.offsetMin = Vector2.zero;
        shade.offsetMax = Vector2.zero;
        Shade.raycastTarget = true;

        var arrow = new GameObject("Pointer_Object", typeof(RectTransform), typeof(Image));
        pointer = (RectTransform)arrow.transform;
        pointer.SetParent(panel, false);
        pointer.sizeDelta = new Vector2(40.12f, 51.311f);
        pointer.localRotation = Quaternion.Euler(0f, 0f, -90f);
        Image image = arrow.GetComponent<Image>();
        image.sprite = pointerSprite;
        image.raycastTarget = false;
        arrow.SetActive(false);
    }

    private void OnDestroy()
    {
        slide?.Kill();
        fade?.Kill();
        hoverTint?.Kill();
    }
}
