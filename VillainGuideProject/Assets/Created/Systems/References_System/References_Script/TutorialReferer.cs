using TriInspector;
using UnityEngine;
using UnityEngine.Localization;

[DrawWithTriInspector]
[DeclareFoldoutGroup("Talkers Tutorial", Expanded = true)]
[DeclareFoldoutGroup("Stage Tutorial", Expanded = true)]
[DeclareFoldoutGroup("Stage Events", Expanded = true)]
[DeclareFoldoutGroup("Canvas Tutorial", Expanded = true)]
public class TutorialReferer : MonoBehaviour
{
    internal static bool IsPlaying =>
        Main_Referencer.Instance.value.curState_GameValues == ValuesReferencer.GameStates.Tutorial;

    internal TutorialStage CurrentStage => curStage_StageTutorial > 0 &&
        curStage_StageTutorial <= tutorialStages_StageTutorial.Length
            ? tutorialStages_StageTutorial[curStage_StageTutorial - 1]
            : default;

    internal long CurrentDialogueId => CurrentStage.dialogue?.TableEntryReference.KeyId ?? 0;

    internal bool IsFocusedAction(GameObject action)
    {
        TutorialStage stage = CurrentStage;
        return stage.IsInteractable && stage.FocusObject == action;
    }

    [System.Serializable]
    public struct StageEvent
    {
        public string Id;
        [LabelText("Wait To Instance"), Min(0f), Tooltip("Tempo, em segundos, antes de instanciar a quest no evento waitMail.")]
        public float waitToInstance;
    }

    [System.Serializable]
    public struct TalkerReference
    {
        public string Name;
        public GameObject Person_Scene;
        public GameObject Person_Popup;
        public GameObject Chat_Scene;
        public GameObject Chat_PopUp;
    }

    [System.Serializable]
    public struct TutorialStage
    {
        public string Talker;
        public LocalizedString dialogue;
        public bool IsPopUp;
        public GameObject FocusObject;
        public string Event;
        [LabelText("Is Interactable"), Tooltip("Permite avançar este stage ao clicar no Focus Object e controla o estado visual do contorno.")]
        public bool IsInteractable;
        [LabelText("Not Skip"), Tooltip("Bloqueia o avanço pela barra de espaço enquanto este stage estiver ativo.")]
        public bool NotSkip;
        [Tooltip("Oculta o botão de pular o tutorial durante esta etapa.")]
        public bool HideSkipTutorialButton;
        [LabelText("Chat Layer"), Tooltip("Sorting Order do Canvas deste chat, quando houver um Canvas no objeto de chat.")]
        public int ChatLayer;
        [LabelText("Chat Y Position"), Tooltip("Deslocamento vertical em relação à posição original do chat.")]
        public float chatYPosition;
        [LabelText("Chat X Position"), Tooltip("Deslocamento horizontal em relação à posição original do chat.")]
        public float chatXPosition;
    }

    [Group("Talkers Tutorial"), ListDrawerSettings(ShowElementLabels = true)]
    public TalkerReference[] Talkers = System.Array.Empty<TalkerReference>();

    [Group("Talkers Tutorial")]
    public Color inactiveCharacterColor_StageTutorial = new(0.45f, 0.25f, 0.65f, 1f);

    [Group("Talkers Tutorial")]
    public float colorTransitionDuration_StageTutorial = 0.35f;

    [Group("Talkers Tutorial"), Min(0f)]
    public float characterEntranceDuration_StageTutorial = 0.85f;

    [Group("Talkers Tutorial"), Range(0f, 1f)]
    public float inactiveScale = 0.8f;

    [Group("Stage Tutorial"), ListDrawerSettings(ShowElementLabels = true)]
    public TutorialStage[] tutorialStages_StageTutorial = System.Array.Empty<TutorialStage>();

    [Group("Stage Events"), ListDrawerSettings(ShowElementLabels = true)]
    public StageEvent[] StageEvents = System.Array.Empty<StageEvent>();

    [Group("Stage Tutorial")]
    public int curStage_StageTutorial = 1;

    [Group("Stage Tutorial"), LabelText("Focus Outline Color — Interactable")]
    public Color focusOutlineColor_StageTutorial = new(1f, 0.85f, 0.1f, 1f);

    [Group("Stage Tutorial"), LabelText("Focus Outline Color — Not Interactable"), Tooltip("Cor do contorno dos stages sem interação por clique.")]
    public Color focusOutlineColor_Skippable_StageTutorial = new(0.15f, 0.45f, 1f, 1f);

    [Group("Stage Tutorial"), Min(0.01f), Tooltip("Ciclos completos de pulsação por segundo.")]
    public float focusPulseSpeed_StageTutorial = 1f;

    [Group("Canvas Tutorial")]
    public GameObject popUp_CanvasTutorial;

    [Group("Canvas Tutorial")]
    public GameObject scene_canvasTutorial;

    [Group("Canvas Tutorial")]
    public GameObject atlas_Scene;

    [Group("Canvas Tutorial"), ListDrawerSettings(ShowElementLabels = true)]
    public GameObject[] spaceTexts_StageTutorial = System.Array.Empty<GameObject>();

}
