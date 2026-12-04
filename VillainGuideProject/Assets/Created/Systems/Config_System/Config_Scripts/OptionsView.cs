using TMPro;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

public sealed class OptionsView : MonoBehaviour
{
    [SerializeField] internal Image Shade;
    [SerializeField] internal GameObject Home;
    [SerializeField] internal GameObject Audio;
    [SerializeField] internal GameObject Languages;
    [SerializeField] internal LocalizeStringEvent Title;
    [SerializeField] internal GameObject PausedLabel;
    [SerializeField] internal Button AudioButton;
    [SerializeField] internal Button LanguagesButton;
    [SerializeField] internal Button EnglishButton;
    [SerializeField] internal Button PortugueseButton;
    [SerializeField] internal Button SpanishButton;
    [SerializeField] internal Button TestButton;
    [SerializeField] internal Button ExitButton;
    [SerializeField] internal Button MenuButton;
    [SerializeField] internal GameObject MenuConfirmation;
    [SerializeField] internal Button ConfirmMenu;
    [SerializeField] internal Button CancelMenu;
    [SerializeField] internal TMP_Text MenuConfirmLabel;
    [SerializeField] internal TMP_Text MenuCancelLabel;
    [SerializeField] internal GameObject ExitConfirmation;
    [SerializeField] internal Button ConfirmExit;
    [SerializeField] internal Button CancelExit;
    [SerializeField] internal TMP_Text ConfirmLabel;
    [SerializeField] internal TMP_Text CancelLabel;
    [SerializeField] internal Slider MasterVolume;
    [SerializeField] internal Slider MusicVolume;
    [SerializeField] internal Slider SfxVolume;
}
