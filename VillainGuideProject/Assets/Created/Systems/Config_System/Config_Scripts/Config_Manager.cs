using System;
using System.Collections;
using DG.Tweening;
using FMODUnity;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

[DefaultExecutionOrder(-100)]
public sealed class ConfigManager : MonoBehaviour
{
    private const float FadeDuration = 0.14f;
    private const float ConfirmationHoverScale = 1.15f;
    private const float ConfirmationHoverDuration = 0.2f;
    private const string LocaleKey = "Options.Locale";
    private static readonly Color PinkHover = new Color32(220, 73, 146, 255);
    private static readonly string[] BusPaths = { "bus:/Master", "bus:/Master/Music", "bus:/Master/SFX" };
    private static readonly string[] VolumeKeys = { "Options.Master", "Options.Music", "Options.Sfx" };

    [SerializeField] private OptionsView optionsView;
    [SerializeField] private Button menuOptionsButton;
    [SerializeField] private Sprite pointerSprite;

    [Header("Localized Labels")]
    [SerializeField] private LocalizedString mainTitle;
    [SerializeField] private LocalizedString languagesTitle;
    [SerializeField] private LocalizedString audioTitle;
    [SerializeField] private LocalizedString exitLabel;
    [SerializeField] private LocalizedString menuLabel;
    [SerializeField] private LocalizedString cancelLabel;

    private readonly FMOD.Studio.Bus[] buses = new FMOD.Studio.Bus[3];
    private readonly float[] volumes = new float[3];
    private readonly InputAction backAction = new("Options Back", InputActionType.Button, "<Keyboard>/escape");
    private CanvasGroup overlay;
    private RectTransform panel;
    private RectTransform pointer;
    private Button hoveredButton;
    private Color originalHoverColor;
    private Tween hoverTint;
    private Tween[] confirmationHovers;
    private GameObject activeConfirmation;
    private Button confirmationOpener;
    private bool gameplay;
    private bool closing;
    private bool dirtyPreferences;
    private bool audioReady;

    private void Awake()
    {
        gameplay = gameObject.scene.name == "02_GameScene";
        for (int i = 0; i < volumes.Length; i++)
            volumes[i] = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKeys[i], 1f));
    }

    private IEnumerator Start()
    {
        CreateOverlay();
        BindOptions();
        backAction.performed += OnBack;
        backAction.Enable();
        StartCoroutine(BindAudio());

        yield return LocalizationSettings.InitializationOperation;
        string savedLocale = PlayerPrefs.GetString(LocaleKey);
        if (!string.IsNullOrEmpty(savedLocale))
        {
            var locale = LocalizationSettings.AvailableLocales.GetLocale(savedLocale);
            if (locale != null)
                LocalizationSettings.SelectedLocale = locale;
        }
    }

    private void OnEnable()
    {
        if (overlay != null)
            backAction.Enable();
    }

    private void OnDisable() => backAction.Disable();

    private void OnBack(InputAction.CallbackContext context)
    {
        if (closing)
            return;

        if (overlay.gameObject.activeSelf)
        {
            if (activeConfirmation != null)
                CloseConfirmation();
            else if (!optionsView.Home.activeSelf)
                ShowHome();
            else
                Close();
        }
        else if (gameplay)
        {
            Open();
        }
    }

    private void LateUpdate()
    {
        bool visible = hoveredButton != null && hoveredButton.gameObject.activeInHierarchy;
        pointer.gameObject.SetActive(visible);
        if (visible)
        {
            var rect = (RectTransform)hoveredButton.transform;
            Vector3 left = rect.TransformPoint(new Vector2(rect.rect.xMin, rect.rect.center.y));
            Vector3 position = panel.InverseTransformPoint(left);
            position.x -= 32f;
            position.z = 0f;
            pointer.localPosition = position;
        }
        else
        {
            ClearHover();
        }
    }

    private void CreateOverlay()
    {
        var root = new GameObject("Options_Overlay", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        root.transform.SetParent(transform, false);
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 1f;
        overlay = root.GetComponent<CanvasGroup>();

        root.SetActive(false);
        panel = (RectTransform)optionsView.transform;
        panel.SetParent(root.transform, false);
        optionsView.gameObject.SetActive(true);
        panel.localScale = Vector3.one;
        panel.anchoredPosition3D = Vector3.zero;
        panel.localRotation = Quaternion.identity;

        RectTransform shade = optionsView.Shade.rectTransform;
        shade.SetParent(root.transform, false);
        shade.SetAsFirstSibling();
        shade.anchorMin = Vector2.zero;
        shade.anchorMax = Vector2.one;
        shade.offsetMin = Vector2.zero;
        shade.offsetMax = Vector2.zero;
        optionsView.Shade.raycastTarget = true;

        var arrow = new GameObject("Pointer_Object", typeof(RectTransform), typeof(Image));
        pointer = (RectTransform)arrow.transform;
        pointer.SetParent(panel, false);
        pointer.sizeDelta = new Vector2(40.12f, 51.311f);
        pointer.localRotation = Quaternion.Euler(0f, 0f, -90f);
        Image image = arrow.GetComponent<Image>();
        image.sprite = pointerSprite;
        image.raycastTarget = false;
        arrow.SetActive(false);

        if (menuOptionsButton != null)
            BindButton(menuOptionsButton, Open);
    }

    private void BindOptions()
    {
        optionsView.PausedLabel.SetActive(gameplay);
        optionsView.MenuButton.gameObject.SetActive(gameplay);

        BindButton(optionsView.AudioButton, () => ShowTab(optionsView.Audio, audioTitle));
        BindButton(optionsView.LanguagesButton, () => ShowTab(optionsView.Languages, languagesTitle));
        BindButton(optionsView.MenuButton, () => OpenConfirmation(optionsView.MenuButton, optionsView.MenuConfirmation));
        BindButton(optionsView.ExitButton, () => OpenConfirmation(optionsView.ExitButton, optionsView.ExitConfirmation));
        BindButton(optionsView.ConfirmMenu, GameSaveSystem.SaveAndReturnToMenu);
        BindButton(optionsView.CancelMenu, CloseConfirmation);
        BindButton(optionsView.ConfirmExit, Quit);
        BindButton(optionsView.CancelExit, CloseConfirmation);
        confirmationHovers = new[]
        {
            BindConfirmationScale(optionsView.ConfirmMenu),
            BindConfirmationScale(optionsView.CancelMenu),
            BindConfirmationScale(optionsView.ConfirmExit),
            BindConfirmationScale(optionsView.CancelExit)
        };
        BindLabel(optionsView.MenuConfirmLabel, menuLabel);
        BindLabel(optionsView.MenuCancelLabel, cancelLabel);
        BindLabel(optionsView.ConfirmLabel, exitLabel);
        BindLabel(optionsView.CancelLabel, cancelLabel);

        BindButton(optionsView.EnglishButton, () => SetLanguage("en"));
        BindButton(optionsView.PortugueseButton, () => SetLanguage("pt-BR"));
        BindButton(optionsView.SpanishButton, () => SetLanguage("es"));
        BindButton(optionsView.TestButton, TestSound);
        optionsView.TestButton.interactable = false;
        BindVolume(optionsView.MasterVolume, 0);
        BindVolume(optionsView.MusicVolume, 1);
        BindVolume(optionsView.SfxVolume, 2);
        ShowHome();
    }

    private static void BindLabel(TMP_Text label, LocalizedString text)
    {
        var localizer = label.gameObject.AddComponent<LocalizeStringEvent>();
        localizer.OnUpdateString.AddListener(value => label.text = value);
        localizer.StringReference = text;
    }

    private void BindButton(Button button, Action action)
    {
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(() => action());
        if (!button.transform.IsChildOf(panel))
            return;

        EventTrigger trigger = button.GetComponent<EventTrigger>();
        if (trigger == null)
            trigger = button.gameObject.AddComponent<EventTrigger>();
        trigger.triggers.Clear();
        AddPointerEvent(trigger, EventTriggerType.PointerEnter, () =>
        {
            if (!button.IsInteractable() || hoveredButton == button)
                return;

            ClearHover();
            hoveredButton = button;
            Graphic background = button.targetGraphic;
            originalHoverColor = background.color;
            Color pink = PinkHover;
            pink.a = originalHoverColor.a;
            hoverTint = background.DOColor(pink, 0.1f).SetUpdate(true);
        });
        AddPointerEvent(trigger, EventTriggerType.PointerExit, () =>
        {
            if (hoveredButton == button)
                ClearHover();
        });
    }

    private void ClearHover()
    {
        hoverTint?.Kill();
        hoverTint = null;
        if (hoveredButton != null)
            hoveredButton.targetGraphic.color = originalHoverColor;
        hoveredButton = null;
    }

    private static Tween BindConfirmationScale(Button button)
    {
        Transform target = button.transform;
        Tween scale = target.DOScaleX(target.localScale.x * ConfirmationHoverScale, ConfirmationHoverDuration)
            .SetEase(Ease.OutBack)
            .SetUpdate(true)
            .SetAutoKill(false)
            .SetLink(button.gameObject)
            .Pause();

        EventTrigger trigger = button.GetComponent<EventTrigger>();
        AddPointerEvent(trigger, EventTriggerType.PointerEnter, () =>
        {
            if (button.IsInteractable())
                scale.PlayForward();
        });
        AddPointerEvent(trigger, EventTriggerType.PointerExit, () => scale.PlayBackwards());
        return scale;
    }

    private static void AddPointerEvent(EventTrigger trigger, EventTriggerType type, Action action)
    {
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(_ => action());
        trigger.triggers.Add(entry);
    }

    private void Open()
    {
        if (overlay.gameObject.activeSelf)
            return;

        if (gameplay)
            GameplayPause.Pause(gameObject.scene);
        EventSystem.current.SetSelectedGameObject(null);
        ShowHome();
        overlay.alpha = 0f;
        overlay.interactable = true;
        overlay.gameObject.SetActive(true);
        overlay.DOFade(1f, FadeDuration).SetUpdate(true);
    }

    private void Close()
    {
        closing = true;
        ClearHover();
        overlay.interactable = false;
        overlay.DOKill();
        overlay.DOFade(0f, FadeDuration).SetUpdate(true).OnComplete(() =>
        {
            overlay.gameObject.SetActive(false);
            closing = false;
            if (gameplay)
                GameplayPause.Resume();
            SaveOptions();
        });
    }

    private void ShowHome()
    {
        CloseConfirmation();
        optionsView.Audio.SetActive(false);
        optionsView.Languages.SetActive(false);
        optionsView.Title.StringReference = mainTitle;
        optionsView.Home.SetActive(true);
    }

    private void ShowTab(GameObject page, LocalizedString title)
    {
        ClearHover();
        optionsView.Home.SetActive(false);
        optionsView.Title.StringReference = title;
        page.SetActive(true);
    }

    private void OpenConfirmation(Button opener, GameObject confirmation)
    {
        CloseConfirmation();
        confirmationOpener = opener;
        activeConfirmation = confirmation;
        opener.gameObject.SetActive(false);
        confirmation.SetActive(true);
    }

    private void CloseConfirmation()
    {
        ClearHover();
        if (activeConfirmation == null)
            return;

        foreach (Tween hover in confirmationHovers)
            hover.Rewind();
        activeConfirmation.SetActive(false);
        confirmationOpener.gameObject.SetActive(true);
        activeConfirmation = null;
        confirmationOpener = null;
    }

    private void Quit()
    {
        if (!gameplay || GameSaveSystem.SaveBeforeLeaving())
            MenuManager.QuitApplication();
    }

    private void SetLanguage(string code)
    {
        var locale = LocalizationSettings.AvailableLocales.GetLocale(code);
        if (locale == null)
            return;

        LocalizationSettings.SelectedLocale = locale;
        PlayerPrefs.SetString(LocaleKey, code);
        dirtyPreferences = true;
    }

    private void BindVolume(Slider slider, int channel)
    {
        slider.SetValueWithoutNotify(volumes[channel]);
        slider.onValueChanged.AddListener(value =>
        {
            volumes[channel] = value;
            if (buses[channel].isValid())
                buses[channel].setVolume(value);
            PlayerPrefs.SetFloat(VolumeKeys[channel], value);
            dirtyPreferences = true;
        });
    }

    private IEnumerator BindAudio()
    {
        yield return null;
        var retry = new WaitForSecondsRealtime(0.25f);
        while (!audioReady)
        {
            audioReady = RuntimeManager.IsInitialized;
            if (audioReady)
            {
                for (int i = 0; i < buses.Length; i++)
                {
                    if (RuntimeManager.StudioSystem.getBus(BusPaths[i], out buses[i]) != FMOD.RESULT.OK)
                        audioReady = false;
                    else
                        buses[i].setVolume(volumes[i]);
                }
            }

            if (!audioReady)
                yield return retry;
        }

        optionsView.TestButton.interactable = true;
    }

    private void TestSound()
    {
        if (audioReady)
            RuntimeManager.PlayOneShot("event:/SFX/Duck_Sound");
    }

    private void OnApplicationQuit() => SaveOptions();

    private void OnDestroy()
    {
        ClearHover();
        backAction.Dispose();
        if (overlay != null)
            overlay.DOKill();
        if (gameplay)
            GameplayPause.Resume();
        SaveOptions();
    }

    private void SaveOptions()
    {
        if (!dirtyPreferences)
            return;

        PlayerPrefs.Save();
        dirtyPreferences = false;
    }
}
