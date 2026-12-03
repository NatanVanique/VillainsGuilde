using UnityEngine;
using TMPro;
using TriInspector;

[DrawWithTriInspector]
[DeclareFoldoutGroup("Stage Tutorial", Expanded = true)]
public class TutorialReferer : MonoBehaviour
{
    [System.Serializable]
    public struct TutorialStage
    {
        public TextMeshProUGUI talk_Text;
        public RectTransform screen;
    }

    [Group("Stage Tutorial")] public TutorialStage[] tutorialStages_StageTutorial;
    [Group("Stage Tutorial")] public int curStage_StageTutorial = 1;
}