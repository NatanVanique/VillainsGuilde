using TriInspector;
using UnityEngine;
using UnityEngine.Localization;

[DrawWithTriInspector]
[DeclareFoldoutGroup("Talkers Tutorial", Expanded = true)]
[DeclareFoldoutGroup("Stage Tutorial", Expanded = true)]
[DeclareFoldoutGroup("Canvas Tutorial", Expanded = true)]
public class TutorialReferer : MonoBehaviour
{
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

    [Group("Stage Tutorial")]
    public int curStage_StageTutorial = 1;

    [Group("Canvas Tutorial")]
    public GameObject popUp_CanvasTutorial;

    [Group("Canvas Tutorial")]
    public GameObject scene_canvasTutorial;

}
