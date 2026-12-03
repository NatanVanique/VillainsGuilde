using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

public sealed class TutorialManager : MonoBehaviour
{
    private readonly Dictionary<Graphic, Color> originalGraphicColors = new();
    private readonly Dictionary<SpriteRenderer, Color> originalSpriteColors = new();
    private readonly Dictionary<Transform, Vector3> originalPersonScales = new();
    private readonly Dictionary<RectTransform, Vector2> originalPersonPositions = new();
    private TutorialReferer tutorial;
    private Sequence introSequence;
    private int currentTalkerIndex = -1;
    private bool currentIsPopUp;
    private bool tutorialActive;
    private bool tutorialIntroRunning;
    private float timeScaleBeforeTutorial;

    private void Start()
    {
        tutorial = Main_Referencer.Instance.tutorial;

        foreach (TutorialReferer.TalkerReference talker in tutorial.Talkers)
        {
            foreach (GameObject person in new[] { talker.Person_Scene, talker.Person_Popup })
            {
                if (person == null)
                    continue;

                originalPersonScales.TryAdd(person.transform, person.transform.localScale);
                if (person.transform is RectTransform rectTransform)
                    originalPersonPositions.TryAdd(rectTransform, rectTransform.anchoredPosition);

                foreach (Graphic graphic in person.GetComponentsInChildren<Graphic>(true))
                    originalGraphicColors.TryAdd(graphic, graphic.color);

                foreach (SpriteRenderer spriteRenderer in person.GetComponentsInChildren<SpriteRenderer>(true))
                    originalSpriteColors.TryAdd(spriteRenderer, spriteRenderer.color);
            }
        }

        if (Main_Referencer.Instance.value.curState_GameValues == ValuesReferencer.GameStates.Tutorial)
            StartTutorial();
        else
        {
            tutorial.popUp_CanvasTutorial.SetActive(false);
            tutorial.scene_canvasTutorial.SetActive(false);
        }
    }

    private void Update()
    {
        if (Main_Referencer.Instance.value.curState_GameValues != ValuesReferencer.GameStates.Tutorial)
        {
            if (tutorialActive)
                FinishTutorial();

            return;
        }

        if (!tutorialActive)
        {
            StartTutorial();
            return;
        }

        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            NextStage();
    }

    private void StartTutorial()
    {
        if (tutorial.tutorialStages_StageTutorial.Length == 0 || tutorial.Talkers.Length == 0)
            return;

        timeScaleBeforeTutorial = Time.timeScale;
        Time.timeScale = 0f;
        tutorialActive = true;
        tutorialIntroRunning = true;
        tutorial.curStage_StageTutorial = 1;
        UpdateStage();
        PlayTutorialIntro(tutorial.tutorialStages_StageTutorial[0]);
    }

    private void PlayTutorialIntro(TutorialReferer.TutorialStage stage)
    {
        GameObject activeCanvasObject = stage.IsPopUp ? tutorial.popUp_CanvasTutorial : tutorial.scene_canvasTutorial;
        Canvas canvas = activeCanvasObject.GetComponent<Canvas>();
        float canvasScale = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
        float entranceOffset = Screen.height / canvasScale;
        Sequence characterEntrance = DOTween.Sequence();
        bool hasCharacterEntrance = false;

        foreach (TutorialReferer.TalkerReference talker in tutorial.Talkers)
        {
            GameObject person = stage.IsPopUp ? talker.Person_Popup : talker.Person_Scene;
            if (person == null || person.transform is not RectTransform rectTransform ||
                !originalPersonPositions.TryGetValue(rectTransform, out Vector2 targetPosition))
                continue;

            rectTransform.anchoredPosition = targetPosition + Vector2.down * (entranceOffset + rectTransform.rect.height);
            Tween movement = rectTransform.DOAnchorPos(targetPosition, tutorial.characterEntranceDuration_StageTutorial)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true);

            if (hasCharacterEntrance)
                characterEntrance.Join(movement);
            else
            {
                characterEntrance.Append(movement);
                hasCharacterEntrance = true;
            }
        }

        float barsDuration = 1f / Mathf.Max(0.01f, Main_Referencer.Instance.value.velocity_Bars);
        introSequence = DOTween.Sequence()
            .SetUpdate(true)
            .AppendInterval(barsDuration)
            .Append(characterEntrance);
        introSequence.OnComplete(() =>
        {
            tutorialIntroRunning = false;
            UpdateCharacters();
            UpdateDialogue();
            introSequence = null;
        });
    }

    private void FinishTutorial()
    {
        introSequence?.Kill();
        introSequence = null;
        tutorialIntroRunning = false;
        tutorialActive = false;
        tutorial.popUp_CanvasTutorial.SetActive(false);
        tutorial.scene_canvasTutorial.SetActive(true);
        tutorial.scene_canvasTutorial.transform.DOKill();
        tutorial.scene_canvasTutorial.transform.DOScale(Vector3.one, tutorial.colorTransitionDuration_StageTutorial).SetUpdate(true);
        Main_Referencer.Instance.value.SetPopupOpen(gameObject, false);
        Time.timeScale = timeScaleBeforeTutorial;
    }

    public void UpdateStage()
    {
        if (tutorial.tutorialStages_StageTutorial.Length == 0 || tutorial.Talkers.Length == 0)
            return;

        tutorial.curStage_StageTutorial = Mathf.Clamp(tutorial.curStage_StageTutorial, 1, tutorial.tutorialStages_StageTutorial.Length);
        UpdateCharacters();
        UpdateDialogue();
    }

    public void NextStage()
    {
        if (tutorialIntroRunning)
            return;

        if (tutorial.tutorialStages_StageTutorial.Length == 0)
            return;

        if (tutorial.curStage_StageTutorial >= tutorial.tutorialStages_StageTutorial.Length)
        {
            Main_Referencer.Instance.value.curState_GameValues = ValuesReferencer.GameStates.Normal;
            FinishTutorial();
            return;
        }

        tutorial.curStage_StageTutorial = Mathf.Min(tutorial.curStage_StageTutorial + 1, tutorial.tutorialStages_StageTutorial.Length);
        UpdateStage();
    }

    public void PreviousStage()
    {
        if (tutorialIntroRunning)
            return;

        if (tutorial.tutorialStages_StageTutorial.Length == 0)
            return;

        tutorial.curStage_StageTutorial = Mathf.Max(tutorial.curStage_StageTutorial - 1, 1);
        UpdateStage();
    }

    public void UpdateCharacters()
    {
        TutorialReferer.TutorialStage stage = tutorial.tutorialStages_StageTutorial[tutorial.curStage_StageTutorial - 1];
        GameObject activeCanvas = stage.IsPopUp ? tutorial.popUp_CanvasTutorial : tutorial.scene_canvasTutorial;
        GameObject inactiveCanvas = stage.IsPopUp ? tutorial.scene_canvasTutorial : tutorial.popUp_CanvasTutorial;
        inactiveCanvas.SetActive(false);
        if (!activeCanvas.activeSelf)
        {
            activeCanvas.SetActive(true);
            activeCanvas.transform.DOKill();
            activeCanvas.transform.DOScale(Vector3.one, tutorial.colorTransitionDuration_StageTutorial).SetUpdate(true);
        }
        Main_Referencer.Instance.value.SetPopupOpen(gameObject, tutorialIntroRunning || stage.IsPopUp);
        int talkerIndex = System.Array.FindIndex(tutorial.Talkers, talker => talker.Name == stage.Talker);

        if (talkerIndex < 0)
            return;

        for (int i = 0; i < tutorial.Talkers.Length; i++)
        {
            TutorialReferer.TalkerReference talker = tutorial.Talkers[i];
            bool isSpeaking = i == talkerIndex;
            if (talker.Chat_Scene != null)
                talker.Chat_Scene.SetActive(isSpeaking && !stage.IsPopUp && !tutorialIntroRunning);
            if (talker.Chat_PopUp != null)
                talker.Chat_PopUp.SetActive(isSpeaking && stage.IsPopUp && !tutorialIntroRunning);

            if (talkerIndex == currentTalkerIndex && stage.IsPopUp == currentIsPopUp)
                continue;

            GameObject person = stage.IsPopUp ? talker.Person_Popup : talker.Person_Scene;
            GameObject otherPerson = stage.IsPopUp ? talker.Person_Scene : talker.Person_Popup;

            if (isSpeaking)
            {
                if (otherPerson != null)
                    otherPerson.transform.SetAsFirstSibling();
                if (person != null)
                    person.transform.SetAsLastSibling();
            }
            else
            {
                if (person != null)
                    person.transform.SetAsFirstSibling();
                if (otherPerson != null)
                    otherPerson.transform.SetAsFirstSibling();
            }

            foreach (GameObject personVersion in new[] { person, otherPerson })
            {
                if (personVersion == null)
                    continue;

                Transform personTransform = personVersion.transform;
                personTransform.DOKill();
                personTransform.DOScale(originalPersonScales[personTransform] * (isSpeaking ? 1f : tutorial.inactiveScale),
                    tutorial.colorTransitionDuration_StageTutorial).SetUpdate(true);

                foreach (Graphic graphic in personVersion.GetComponentsInChildren<Graphic>(true))
                {
                    graphic.DOKill();
                    graphic.DOColor(isSpeaking ? originalGraphicColors[graphic] : tutorial.inactiveCharacterColor_StageTutorial,
                        tutorial.colorTransitionDuration_StageTutorial).SetUpdate(true);
                }

                foreach (SpriteRenderer spriteRenderer in personVersion.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    spriteRenderer.DOKill();
                    spriteRenderer.DOColor(isSpeaking ? originalSpriteColors[spriteRenderer] : tutorial.inactiveCharacterColor_StageTutorial,
                        tutorial.colorTransitionDuration_StageTutorial).SetUpdate(true);
                }
            }
        }

        currentTalkerIndex = talkerIndex;
        currentIsPopUp = stage.IsPopUp;
    }

    public void UpdateDialogue()
    {
        TutorialReferer.TutorialStage stage = tutorial.tutorialStages_StageTutorial[tutorial.curStage_StageTutorial - 1];
        int talkerIndex = System.Array.FindIndex(tutorial.Talkers, talker => talker.Name == stage.Talker);

        if (talkerIndex < 0)
            return;

        TutorialReferer.TalkerReference talker = tutorial.Talkers[talkerIndex];
        GameObject chat = stage.IsPopUp ? talker.Chat_PopUp : talker.Chat_Scene;
        if (chat == null)
            return;

        LocalizeStringEvent localizedDialogue = chat.GetComponentInChildren<LocalizeStringEvent>(true);
        localizedDialogue.StringReference = stage.dialogue;
        localizedDialogue.RefreshString();
    }
}
