using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

public sealed class TutorialManager : MonoBehaviour
{
    private readonly struct FocusOutlineRect
    {
        public readonly RectTransform source;
        public readonly RectTransform copy;
        public readonly Vector2 direction;

        public FocusOutlineRect(RectTransform source, RectTransform copy, Vector2 direction)
        {
            this.source = source;
            this.copy = copy;
            this.direction = direction;
        }
    }

    private readonly Dictionary<Graphic, Color> originalGraphicColors = new();
    private readonly Dictionary<SpriteRenderer, Color> originalSpriteColors = new();
    private readonly Dictionary<Transform, Vector3> originalPersonScales = new();
    private readonly Dictionary<RectTransform, Vector2> originalPersonPositions = new();
    private readonly Dictionary<RectTransform, Vector2> originalChatPositions = new();
    private readonly Dictionary<RectTransform, Vector2> currentChatTargets = new();
    private readonly List<Tween> focusPulseTweens = new();
    private readonly List<GameObject> activeFocusOutlineObjects = new();
    private readonly List<Graphic> activeFocusOutlineGraphics = new();
    private readonly List<SpriteRenderer> activeFocusOutlineSprites = new();
    private readonly List<FocusOutlineRect> activeFocusOutlineRects = new();
    private readonly List<Button> activeFocusButtons = new();
    private TutorialReferer tutorial;
    private Sequence introSequence;
    private GameObject currentFocusObject;
    private TutorialFocusHover currentFocusHover;
    private Material focusSilhouetteMaterial;
    private Color currentFocusOutlineColor;
    private bool currentFocusInteractable;
    private int currentTalkerIndex = -1;
    private bool currentIsPopUp;
    private bool tutorialActive;
    private bool tutorialIntroRunning;
    private float timeScaleBeforeTutorial;

    private void Start()
    {
        tutorial = Main_Referencer.Instance.tutorial;
        Shader focusSilhouetteShader = Resources.Load<Shader>("TutorialFocusSilhouette");
        if (focusSilhouetteShader != null)
            focusSilhouetteMaterial = new Material(focusSilhouetteShader);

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

            foreach (GameObject chat in new[] { talker.Chat_Scene, talker.Chat_PopUp })
            {
                if (chat != null && chat.transform is RectTransform rectTransform)
                    originalChatPositions.TryAdd(rectTransform, rectTransform.anchoredPosition);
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
        if (GameplayPause.IsPaused)
            return;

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

        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame &&
            !tutorial.tutorialStages_StageTutorial[tutorial.curStage_StageTutorial - 1].NotSkip)
            NextStage();
    }

    private void LateUpdate()
    {
        foreach (FocusOutlineRect outlineRect in activeFocusOutlineRects)
        {
            if (outlineRect.source == null || outlineRect.copy == null)
                continue;

            outlineRect.copy.anchorMin = outlineRect.source.anchorMin;
            outlineRect.copy.anchorMax = outlineRect.source.anchorMax;
            outlineRect.copy.pivot = outlineRect.source.pivot;
            outlineRect.copy.sizeDelta = outlineRect.source.sizeDelta;
            outlineRect.copy.anchoredPosition = outlineRect.source.anchoredPosition + outlineRect.direction * 8f;
            outlineRect.copy.localRotation = outlineRect.source.localRotation;
            outlineRect.copy.localScale = outlineRect.source.localScale;
        }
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
        ClearFocusObject();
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
        UpdateFocusObject(tutorial.tutorialStages_StageTutorial[tutorial.curStage_StageTutorial - 1].FocusObject);
        UpdateCharacters();
        UpdateDialogue();
    }

    private void UpdateFocusObject(GameObject focusObject)
    {
        TutorialReferer.TutorialStage stage = tutorial.tutorialStages_StageTutorial[tutorial.curStage_StageTutorial - 1];
        if (currentFocusObject == focusObject && currentFocusInteractable == stage.IsInteractable)
            return;

        ClearFocusObject();
        currentFocusObject = focusObject;
        currentFocusInteractable = stage.IsInteractable;
        if (focusObject == null)
            return;

        Color pulseColor = stage.IsInteractable ? tutorial.focusOutlineColor_StageTutorial : tutorial.focusOutlineColor_Skippable_StageTutorial;
        pulseColor.a = 1f;
        currentFocusOutlineColor = pulseColor;
        Color startColor = pulseColor * 0.25f;
        startColor.a = 1f;
        float halfCycleDuration = 0.5f / Mathf.Max(0.01f, tutorial.focusPulseSpeed_StageTutorial);

        foreach (Image image in focusObject.GetComponentsInChildren<Image>(true))
        {
            if (image.sprite == null || focusSilhouetteMaterial == null)
                continue;

            RectTransform sourceRect = image.rectTransform;
            Vector2[] directions =
            {
                Vector2.up,
                Vector2.down,
                Vector2.left,
                Vector2.right,
                new Vector2(1f, 1f).normalized,
                new Vector2(-1f, 1f).normalized,
                new Vector2(1f, -1f).normalized,
                new Vector2(-1f, -1f).normalized
            };

            foreach (Vector2 direction in directions)
            {
                GameObject outlineObject = new("Focus Outline", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup), typeof(LayoutElement));
                RectTransform outlineRect = outlineObject.GetComponent<RectTransform>();
                outlineRect.SetParent(sourceRect.parent, false);
                outlineRect.anchorMin = sourceRect.anchorMin;
                outlineRect.anchorMax = sourceRect.anchorMax;
                outlineRect.pivot = sourceRect.pivot;
                outlineRect.sizeDelta = sourceRect.sizeDelta;
                outlineRect.anchoredPosition = sourceRect.anchoredPosition + direction * 8f;
                outlineRect.localRotation = sourceRect.localRotation;
                outlineRect.localScale = sourceRect.localScale;
                outlineRect.SetSiblingIndex(sourceRect.GetSiblingIndex());
                activeFocusOutlineRects.Add(new FocusOutlineRect(sourceRect, outlineRect, direction));

                Image outline = outlineObject.GetComponent<Image>();
                outline.sprite = image.sprite;
                outline.type = image.type;
                outline.preserveAspect = image.preserveAspect;
                outline.useSpriteMesh = image.useSpriteMesh;
                outline.fillMethod = image.fillMethod;
                outline.fillAmount = image.fillAmount;
                outline.fillClockwise = image.fillClockwise;
                outline.fillOrigin = image.fillOrigin;
                outline.material = focusSilhouetteMaterial;
                outline.raycastTarget = false;
                CanvasGroup canvasGroup = outlineObject.GetComponent<CanvasGroup>();
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
                outlineObject.GetComponent<LayoutElement>().ignoreLayout = true;
                outline.color = startColor;
                activeFocusOutlineObjects.Add(outlineObject);
                activeFocusOutlineGraphics.Add(outline);
                focusPulseTweens.Add(DOTween.To(() => outline.color, color => outline.color = color,
                        pulseColor, halfCycleDuration)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetEase(Ease.InOutSine)
                    .SetUpdate(true)
                    .SetTarget(outline));
            }
        }

        foreach (RawImage rawImage in focusObject.GetComponentsInChildren<RawImage>(true))
        {
            if (rawImage.texture == null || focusSilhouetteMaterial == null)
                continue;

            RectTransform sourceRect = rawImage.rectTransform;
            Vector2[] directions =
            {
                Vector2.up,
                Vector2.down,
                Vector2.left,
                Vector2.right,
                new Vector2(1f, 1f).normalized,
                new Vector2(-1f, 1f).normalized,
                new Vector2(1f, -1f).normalized,
                new Vector2(-1f, -1f).normalized
            };

            foreach (Vector2 direction in directions)
            {
                GameObject outlineObject = new("Focus Outline", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage), typeof(CanvasGroup), typeof(LayoutElement));
                RectTransform outlineRect = outlineObject.GetComponent<RectTransform>();
                outlineRect.SetParent(sourceRect.parent, false);
                outlineRect.anchorMin = sourceRect.anchorMin;
                outlineRect.anchorMax = sourceRect.anchorMax;
                outlineRect.pivot = sourceRect.pivot;
                outlineRect.sizeDelta = sourceRect.sizeDelta;
                outlineRect.anchoredPosition = sourceRect.anchoredPosition + direction * 8f;
                outlineRect.localRotation = sourceRect.localRotation;
                outlineRect.localScale = sourceRect.localScale;
                outlineRect.SetSiblingIndex(sourceRect.GetSiblingIndex());
                activeFocusOutlineRects.Add(new FocusOutlineRect(sourceRect, outlineRect, direction));

                RawImage outline = outlineObject.GetComponent<RawImage>();
                outline.texture = rawImage.texture;
                outline.uvRect = rawImage.uvRect;
                outline.material = focusSilhouetteMaterial;
                outline.raycastTarget = false;
                CanvasGroup canvasGroup = outlineObject.GetComponent<CanvasGroup>();
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
                outlineObject.GetComponent<LayoutElement>().ignoreLayout = true;
                outline.color = startColor;
                activeFocusOutlineObjects.Add(outlineObject);
                activeFocusOutlineGraphics.Add(outline);
                focusPulseTweens.Add(DOTween.To(() => outline.color, color => outline.color = color,
                        pulseColor, halfCycleDuration)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetEase(Ease.InOutSine)
                    .SetUpdate(true)
                    .SetTarget(outline));
            }
        }

        foreach (SpriteRenderer spriteRenderer in focusObject.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (spriteRenderer.sprite == null || focusSilhouetteMaterial == null)
                continue;

            float radius = Mathf.Max(spriteRenderer.sprite.bounds.extents.magnitude * 0.025f, 0.005f);
            Vector2[] directions =
            {
                Vector2.up,
                Vector2.down,
                Vector2.left,
                Vector2.right,
                new Vector2(1f, 1f).normalized,
                new Vector2(-1f, 1f).normalized,
                new Vector2(1f, -1f).normalized,
                new Vector2(-1f, -1f).normalized
            };

            foreach (Vector2 direction in directions)
            {
                GameObject outlineObject = new("Focus Outline");
                outlineObject.transform.SetParent(spriteRenderer.transform, false);
                outlineObject.transform.localPosition = direction * radius;
                SpriteRenderer outline = outlineObject.AddComponent<SpriteRenderer>();
                outline.sprite = spriteRenderer.sprite;
                outline.drawMode = spriteRenderer.drawMode;
                outline.size = spriteRenderer.size;
                outline.flipX = spriteRenderer.flipX;
                outline.flipY = spriteRenderer.flipY;
                outline.maskInteraction = spriteRenderer.maskInteraction;
                outline.sharedMaterial = focusSilhouetteMaterial;
                outline.sortingLayerID = spriteRenderer.sortingLayerID;
                outline.sortingOrder = spriteRenderer.sortingOrder - 1;
                outline.spriteSortPoint = spriteRenderer.spriteSortPoint;
                outline.color = startColor;
                outline.enabled = spriteRenderer.enabled;
                activeFocusOutlineObjects.Add(outlineObject);
                activeFocusOutlineSprites.Add(outline);
                focusPulseTweens.Add(DOTween.To(() => outline.color, color => outline.color = color,
                        pulseColor, halfCycleDuration)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetUpdate(true)
                    .SetTarget(outline));
            }
        }

        if (stage.IsInteractable)
        {
            currentFocusHover = focusObject.GetComponent<TutorialFocusHover>();
            if (currentFocusHover == null)
                currentFocusHover = focusObject.AddComponent<TutorialFocusHover>();
            currentFocusHover.HoverChanged = SetFocusHovered;

            Button[] focusButtons = focusObject.GetComponentsInChildren<Button>(true);
            if (focusButtons.Length == 0)
                currentFocusHover.FocusClicked = AdvanceFromFocusObject;

            foreach (Button button in focusButtons)
            {
                button.onClick.AddListener(AdvanceFromFocusObject);
                activeFocusButtons.Add(button);
            }
        }
    }

    private void SetFocusHovered(bool isHovered)
    {
        if (!currentFocusInteractable)
            return;

        foreach (Tween tween in focusPulseTweens)
            tween.Kill();
        focusPulseTweens.Clear();

        if (isHovered)
        {
            foreach (Graphic graphic in activeFocusOutlineGraphics)
                graphic.color = Color.white;
            foreach (SpriteRenderer sprite in activeFocusOutlineSprites)
                sprite.color = Color.white;
            return;
        }

        Color pulseColor = currentFocusOutlineColor;
        Color startColor = pulseColor * 0.25f;
        startColor.a = 1f;
        float halfCycleDuration = 0.5f / Mathf.Max(0.01f, tutorial.focusPulseSpeed_StageTutorial);

        foreach (Graphic graphic in activeFocusOutlineGraphics)
        {
            graphic.color = startColor;
            focusPulseTweens.Add(DOTween.To(() => graphic.color, color => graphic.color = color, pulseColor, halfCycleDuration)
                .SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine)
                .SetUpdate(true)
                .SetTarget(graphic));
        }

        foreach (SpriteRenderer sprite in activeFocusOutlineSprites)
        {
            sprite.color = startColor;
            focusPulseTweens.Add(DOTween.To(() => sprite.color, color => sprite.color = color, pulseColor, halfCycleDuration)
                .SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine)
                .SetUpdate(true)
                .SetTarget(sprite));
        }
    }

    private void ClearFocusObject()
    {
        foreach (Tween tween in focusPulseTweens)
            tween.Kill();
        focusPulseTweens.Clear();

        if (currentFocusHover != null)
        {
            currentFocusHover.HoverChanged = null;
            currentFocusHover.FocusClicked = null;
        }
        currentFocusHover = null;

        foreach (Button button in activeFocusButtons)
        {
            if (button != null)
                button.onClick.RemoveListener(AdvanceFromFocusObject);
        }
        activeFocusButtons.Clear();

        foreach (GameObject outlineObject in activeFocusOutlineObjects)
        {
            if (outlineObject != null)
            {
                outlineObject.SetActive(false);
                Destroy(outlineObject);
            }
        }
        activeFocusOutlineObjects.Clear();
        activeFocusOutlineGraphics.Clear();
        activeFocusOutlineSprites.Clear();
        activeFocusOutlineRects.Clear();
        currentFocusObject = null;
        currentFocusInteractable = false;
    }

    private void OnDestroy()
    {
        ClearFocusObject();
        if (focusSilhouetteMaterial != null)
            Destroy(focusSilhouetteMaterial);
    }

    public void NextStage()
    {
        AdvanceStage();
    }

    private void AdvanceFromFocusObject()
    {
        if (!tutorial.tutorialStages_StageTutorial[tutorial.curStage_StageTutorial - 1].IsInteractable)
            return;

        AdvanceStage();
    }

    private void AdvanceStage()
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

        GameObject activeChat = stage.IsPopUp ? tutorial.Talkers[talkerIndex].Chat_PopUp : tutorial.Talkers[talkerIndex].Chat_Scene;
        if (activeChat != null)
            activeChat.transform.SetAsLastSibling();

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

        if (chat.transform is RectTransform chatRect && originalChatPositions.TryGetValue(chatRect, out Vector2 originalChatPosition))
        {
            Vector2 chatTarget = originalChatPosition + Vector2.up * stage.chatYPosition;
            if (!currentChatTargets.TryGetValue(chatRect, out Vector2 currentChatTarget) || currentChatTarget != chatTarget)
            {
                chatRect.DOKill();
                currentChatTargets[chatRect] = chatTarget;
                chatRect.DOAnchorPos(chatTarget, tutorial.colorTransitionDuration_StageTutorial)
                    .SetEase(Ease.OutCubic)
                    .SetUpdate(true);
            }
        }

        LocalizeStringEvent localizedDialogue = chat.GetComponentInChildren<LocalizeStringEvent>(true);
        localizedDialogue.StringReference = stage.dialogue;
        localizedDialogue.RefreshString();

        Canvas chatCanvas = chat.GetComponentInChildren<Canvas>(true);
        if (chatCanvas != null)
        {
            chatCanvas.overrideSorting = true;
            chatCanvas.sortingOrder = stage.ChatLayer;
        }
    }
}
