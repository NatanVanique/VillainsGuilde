using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;

[DefaultExecutionOrder(-100)]
public sealed class ConfigManager : MonoBehaviour
{
    private const string LocaleKey = "Options.Locale";

    [SerializeField] private OptionsView optionsView;
    [SerializeField] private Sprite pointerSprite;

    private readonly InputAction backAction = new("Options Back", InputActionType.Button, "<Keyboard>/escape");
    private bool gameplay;

    private IEnumerator Start()
    {
        gameplay = gameObject.scene.name == "02_GameScene";
        optionsView.Initialize(this, pointerSprite, gameplay);
        backAction.performed += OnBack;
        backAction.Enable();

        yield return LocalizationSettings.InitializationOperation;
        ApplyLocale(PlayerPrefs.GetString(LocaleKey));
        optionsView.HighlightLanguage(LocalizationSettings.SelectedLocale.Identifier.Code);
    }

    private void OnEnable()
    {
        if (optionsView.IsInitialized)
            backAction.Enable();
    }

    private void OnDisable() => backAction.Disable();

    private void OnBack(InputAction.CallbackContext context)
    {
        if (TransitionManager.Instance.IsTransitioning || optionsView.IsTransitioning)
            return;

        if (!optionsView.IsOpen)
        {
            if (gameplay)
                Open();
            return;
        }

        if (!optionsView.GoBack())
            optionsView.Hide(ResumeGameplay);
    }

    public void Open()
    {
        if (optionsView.IsOpen)
            return;

        if (gameplay)
            GameplayPause.Pause(gameObject.scene);
        optionsView.Show();
    }

    internal void Quit()
    {
        if (!gameplay || GameSaveSystem.SaveBeforeLeaving())
            MenuManager.QuitApplication();
    }

    internal void ReturnToMenu() => GameSaveSystem.SaveAndReturnToMenu();

    internal void SetLanguage(string code)
    {
        if (!ApplyLocale(code))
            return;

        optionsView.HighlightLanguage(code);
        PlayerPrefs.SetString(LocaleKey, code);
        PlayerPrefs.Save();
    }

    private static bool ApplyLocale(string code)
    {
        if (string.IsNullOrEmpty(code))
            return false;

        var locale = LocalizationSettings.AvailableLocales.GetLocale(code);
        if (locale == null)
            return false;

        LocalizationSettings.SelectedLocale = locale;
        return true;
    }

    private void ResumeGameplay()
    {
        if (gameplay)
            GameplayPause.Resume();
    }

    private void OnDestroy()
    {
        backAction.Dispose();
        ResumeGameplay();
    }
}
