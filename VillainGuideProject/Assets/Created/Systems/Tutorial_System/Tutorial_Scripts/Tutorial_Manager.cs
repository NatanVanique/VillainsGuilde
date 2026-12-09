using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

public sealed class TutorialManager : MonoBehaviour
{
    private const long MissionDetailsTutorialEntryId = 1808344702993L;
    private const long SelectHeroTutorialEntryId = 1808344703000L;
    private const long SendHeroTutorialEntryId = 4693803556865L;
    private const long AcceptMissionTutorialEntryId = 4693803556866L;
    private const long AssistantRewardTutorialEntryId = 947097515745280L;
    private const long AssistantDetailsTutorialEntryId = 947097515745281L;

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

    private readonly struct FocusRectOutline
    {
        public readonly RectTransform source;
        public readonly RectTransform copy;

        public FocusRectOutline(RectTransform source, RectTransform copy)
        {
            this.source = source;
            this.copy = copy;
        }
    }

    private readonly Dictionary<Graphic, Color> originalGraphicColors = new();
    private readonly Dictionary<Graphic, Color> focusTargetOriginalGraphicColors = new();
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
    private readonly List<FocusRectOutline> activeFocusRectOutlines = new();
    private readonly List<Button> activeFocusButtons = new();
    private TutorialReferer tutorial;
    private Sequence introSequence;
    private GameObject currentFocusObject;
    private TutorialFocusHover currentFocusHover;
    private Material focusSilhouetteMaterial;
    private Canvas activeMoneyCanvas;
    private RectTransform activeMoneyShower;
    private Tween moneyShowerTween;
    private Tween waitMailTween;
    private QuestMail_Info tutorialQuestMail;
    private QuestMail_Info tutorialRecruitQuestMail;
    private Button tutorialRecruitAcceptFocusButton;
    private string activeStageEventId;
    private int originalMoneyCanvasSortingOrder;
    private bool originalMoneyCanvasOverrideSorting;
    private Vector3 originalMoneyCanvasScale;
    private Vector2 originalMoneyShowerPosition;
    private Color currentFocusOutlineColor;
    private bool currentFocusInteractable;
    private int currentTalkerIndex = -1;
    private bool currentIsPopUp;
    private VisualReferencer visual;
    private CanvasGroup sceneTutorialCanvasGroup;
    private CanvasGroup skipTutorialButtonCanvasGroup;
    private bool tutorialActive;
    private bool pendingAutomaticStageAdvance;
    private bool tutorialIntroRunning;
    private Canvas phoneCanvas;
    private Canvas sceneDialogueCanvas;
    private int phoneRestingOrder;
    private float timeScaleBeforeTutorial;
    private EventSystem tutorialEventSystem;
    private bool originalSendNavigationEvents;

    private void Start()
    {
        tutorial = Main_Referencer.Instance.tutorial;
        visual = Main_Referencer.Instance.visual;
        Camera tutorialCamera = Camera.main;
        if (tutorialCamera != null)
        {
            SetTutorialCanvasCamera(tutorial.popUp_CanvasTutorial, tutorialCamera);
            SetTutorialCanvasCamera(tutorial.scene_canvasTutorial, tutorialCamera);
        }
        SetFocusObjectForDialogueEntry(SendHeroTutorialEntryId, visual.sendButton_MonsterSelection.gameObject);
        SetFocusObjectForDialogueEntry(JournalManager.OpenTutorialRewardsEntry, visual.tabButton_Journal.gameObject);
        SetFocusObjectForDialogueEntry(JournalManager.CloseTutorialRewardsEntry, visual.tabButton_Journal.gameObject);
        SetFocusObjectForDialogueEntry(ContractManager.TutorialShowStatsEntry, visual.statsButton_ContractTolltip.gameObject);
        SetFocusObjectForDialogueEntry(ContractManager.TutorialHireEntry, visual.hireButton_ContractTooltip.gameObject);
        phoneCanvas = visual.phoneButton.GetComponent<Canvas>();
        if (phoneCanvas != null)
            phoneRestingOrder = phoneCanvas.sortingOrder;
        sceneTutorialCanvasGroup = tutorial.scene_canvasTutorial.GetComponent<CanvasGroup>();
        if (sceneTutorialCanvasGroup == null)
            sceneTutorialCanvasGroup = tutorial.scene_canvasTutorial.AddComponent<CanvasGroup>();
        ResolveSkipTutorialButton();
        if (visual.skipTutorialButton != null)
        {
            skipTutorialButtonCanvasGroup = visual.skipTutorialButton.GetComponent<CanvasGroup>();
            if (skipTutorialButtonCanvasGroup == null)
                skipTutorialButtonCanvasGroup = visual.skipTutorialButton.gameObject.AddComponent<CanvasGroup>();
            visual.skipTutorialButton.onClick.AddListener(SkipTutorial);
            visual.skipTutorialButton.gameObject.SetActive(false);
        }
        if (sceneTutorialCanvasGroup != null)
            sceneTutorialCanvasGroup.blocksRaycasts = true;
        if (skipTutorialButtonCanvasGroup != null)
            skipTutorialButtonCanvasGroup.ignoreParentGroups = false;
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
                if (chat == null)
                    continue;

                if (chat.transform is RectTransform rectTransform)
                    originalChatPositions.TryAdd(rectTransform, rectTransform.anchoredPosition);

                foreach (Graphic graphic in chat.GetComponentsInChildren<Graphic>(true))
                    graphic.raycastTarget = false;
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

    private static void SetTutorialCanvasCamera(GameObject canvasObject, Camera camera)
    {
        if (canvasObject == null)
            return;

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            canvas.worldCamera = camera;
    }

    private void ResolveSkipTutorialButton()
    {
        if (visual.skipTutorialButton != null || tutorial.popUp_CanvasTutorial == null)
            return;

        foreach (Button button in tutorial.popUp_CanvasTutorial.GetComponentsInChildren<Button>(true))
        {
            if (button.gameObject.name == "SkipTutorial_Button")
            {
                visual.skipTutorialButton = button;
                return;
            }
        }
    }

    private void Update()
    {
        if (GameplayPause.IsScenePaused)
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

        JournalManager journalManager = Main_Referencer.Instance.manager.journalManager;
        bool journalOpen = journalManager != null && journalManager.IsOpen;
        BillManager billManager = Main_Referencer.Instance.manager.billManager;
        bool billOpen = billManager != null && billManager.IsOpen;
        TutorialReferer.TutorialStage currentStage =
            tutorial.tutorialStages_StageTutorial[tutorial.curStage_StageTutorial - 1];

        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame &&
            !currentStage.NotSkip)
        {
            if (tutorialIntroRunning)
            {
                introSequence?.Kill();
                introSequence = null;
                foreach (KeyValuePair<RectTransform, Vector2> position in originalPersonPositions)
                    position.Key.anchoredPosition = position.Value;
                tutorialIntroRunning = false;
                pendingAutomaticStageAdvance = false;
            }

            NextStage();
            return;
        }

        if (IsWaitForBillEvent(currentStage.Event))
        {
            if (billOpen)
            {
                AdvanceStage();
                Time.timeScale = 0f;
            }
            else if (!GameplayPause.IsPaused)
                Time.timeScale = timeScaleBeforeTutorial > 0f ? timeScaleBeforeTutorial : 1f;
            return;
        }

        if (IsWaitJournalEvent(currentStage.Event))
        {
            if (journalOpen)
            {
                AdvanceStage();
                Time.timeScale = 0f;
            }
            else if (!GameplayPause.IsPaused)
                Time.timeScale = timeScaleBeforeTutorial > 0f ? timeScaleBeforeTutorial : 1f;
            return;
        }

        if (GameplayPause.IsPaused)
            return;

        Time.timeScale = journalOpen
            ? 0f
            : Main_Referencer.Instance.manager.questManager.HasAcceptedMissionInProgress
                ? (timeScaleBeforeTutorial > 0f ? timeScaleBeforeTutorial : 1f)
                : 0f;

    }

    private void LateUpdate()
    {
        if (tutorialActive && phoneCanvas != null && sceneDialogueCanvas != null)
        {
            int order = phoneRestingOrder;
            if (sceneDialogueCanvas.isActiveAndEnabled &&
                !visual.voiceMailCanvas_voiceMail.activeInHierarchy &&
                !Main_Referencer.Instance.manager.questManager.IsVoiceMailCoveredByPopup())
                order = Mathf.Max(order, sceneDialogueCanvas.sortingOrder + 1);

            if (phoneCanvas.sortingOrder != order)
                phoneCanvas.sortingOrder = order;
        }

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

        foreach (FocusRectOutline outlineRect in activeFocusRectOutlines)
        {
            if (outlineRect.source == null || outlineRect.copy == null)
                continue;

            outlineRect.copy.anchorMin = outlineRect.source.anchorMin;
            outlineRect.copy.anchorMax = outlineRect.source.anchorMax;
            outlineRect.copy.pivot = outlineRect.source.pivot;
            outlineRect.copy.sizeDelta = outlineRect.source.sizeDelta;
            outlineRect.copy.anchoredPosition = outlineRect.source.anchoredPosition;
            outlineRect.copy.localRotation = outlineRect.source.localRotation;
            outlineRect.copy.localScale = Vector3.one;
        }

    }

    private void StartTutorial()
    {
        if (tutorial.tutorialStages_StageTutorial.Length == 0 || tutorial.Talkers.Length == 0)
            return;

        timeScaleBeforeTutorial = Time.timeScale;
        tutorialEventSystem = EventSystem.current;
        if (tutorialEventSystem != null)
        {
            originalSendNavigationEvents = tutorialEventSystem.sendNavigationEvents;
            tutorialEventSystem.sendNavigationEvents = false;
        }
        Time.timeScale = 0f;
        tutorialActive = true;
        ManagerReferencer managers = Main_Referencer.Instance.manager;
        managers.roomManager.SetTutorialNavigationLocked(true);
        managers.monsterManager.SetTutorialBackEnabled(false);
        managers.questManager.TutorialPhoneLocked = true;

        tutorialIntroRunning = true;
        tutorialQuestMail = null;
        tutorialRecruitQuestMail = null;
        foreach (QuestMail_Info mail in visual.questMailContainer_VoiceMail.GetComponentsInChildren<QuestMail_Info>(true))
        {
            if (mail.QuestData == Main_Referencer.Instance.quest.tutorialQuest)
                tutorialQuestMail = mail;

            if (mail.QuestData == Main_Referencer.Instance.quest.tutorialRecruitQuest)
                tutorialRecruitQuestMail = mail;
        }
        if (tutorialQuestMail != null)
            BindTutorialMissionFocus();
        if (tutorialRecruitQuestMail != null)
            tutorialRecruitQuestMail.DeclineButton.gameObject.SetActive(false);

        UpdateStage();
        PlayTutorialIntro(tutorial.tutorialStages_StageTutorial[tutorial.curStage_StageTutorial - 1]);
    }

    private void SkipTutorial()
    {
        if (!tutorialActive || visual.skipTutorialButton == null ||
            !visual.skipTutorialButton.gameObject.activeInHierarchy || GameplayPause.IsScenePaused)
            return;

        CompleteTutorial();
    }

    private void CompleteTutorial()
    {
        Main_Referencer.Instance.value.curState_GameValues = ValuesReferencer.GameStates.Normal;
        FinishTutorial();
        GameSaveSystem.RequestAutosave();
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
            if (pendingAutomaticStageAdvance)
            {
                pendingAutomaticStageAdvance = false;
                NextStage();
            }
        });
    }

    private void FinishTutorial()
    {
        Main_Referencer.Instance.value.curState_GameValues = ValuesReferencer.GameStates.Normal;
        EndStageEvent();
        ClearFocusObject();
        introSequence?.Kill();
        introSequence = null;
        if (tutorialIntroRunning)
        {
            foreach (KeyValuePair<RectTransform, Vector2> position in originalPersonPositions)
                position.Key.anchoredPosition = position.Value;
        }
        tutorialIntroRunning = false;
        tutorialActive = false;
        RestorePhoneSorting();
        if (visual.skipTutorialButton != null)
            visual.skipTutorialButton.gameObject.SetActive(false);
        if (sceneTutorialCanvasGroup != null)
            sceneTutorialCanvasGroup.blocksRaycasts = true;
        if (skipTutorialButtonCanvasGroup != null)
            skipTutorialButtonCanvasGroup.ignoreParentGroups = false;

        foreach (TutorialReferer.TalkerReference talker in tutorial.Talkers)
        {
            if (talker.Chat_Scene != null)
                talker.Chat_Scene.SetActive(false);
            if (talker.Chat_PopUp != null)
                talker.Chat_PopUp.SetActive(false);
        }

        Main_Referencer references = Main_Referencer.Instance;
        references.visual.closeVoiceMailButton.gameObject.SetActive(true);
        references.visual.returnInfoButton.gameObject.SetActive(true);
        if (tutorialQuestMail != null && !tutorialQuestMail.IsResolved)
            tutorialQuestMail.SetMissionComponentsActive(true);
        if (tutorialRecruitQuestMail != null && !tutorialRecruitQuestMail.IsResolved)
        {
            tutorialRecruitQuestMail.DeclineButton.gameObject.SetActive(true);
            tutorialRecruitQuestMail.MonstersButton.interactable = true;
        }
        references.manager.questManager.CloseTutorialVoiceMail();
        references.manager.journalManager.RefreshTutorialTab();
        references.manager.contractManager.RefreshTutorialTooltipControls();
        references.manager.roomManager.SetTutorialNavigationLocked(false);
        UpdateSpaceTexts(false);
        tutorial.popUp_CanvasTutorial.transform.DOKill();
        tutorial.scene_canvasTutorial.transform.DOKill();
        tutorial.popUp_CanvasTutorial.SetActive(false);
        tutorial.scene_canvasTutorial.SetActive(false);
        Main_Referencer.Instance.value.SetPopupOpen(gameObject, false);
        Time.timeScale = timeScaleBeforeTutorial > 0f ? timeScaleBeforeTutorial : 1f;
        if (tutorialEventSystem != null)
            tutorialEventSystem.sendNavigationEvents = originalSendNavigationEvents;
        tutorialEventSystem = null;
    }

    public void UpdateStage()
    {
        if (tutorial.tutorialStages_StageTutorial.Length == 0 || tutorial.Talkers.Length == 0)
            return;

        tutorial.curStage_StageTutorial = Mathf.Clamp(tutorial.curStage_StageTutorial, 1, tutorial.tutorialStages_StageTutorial.Length);
        TutorialReferer.TutorialStage stage = tutorial.tutorialStages_StageTutorial[tutorial.curStage_StageTutorial - 1];
        if (IsWaitDoneEvent(stage.Event) && tutorialRecruitQuestMail != null)
        {
            stage.FocusObject = tutorialRecruitQuestMail.FocusBackground;
            stage.IsInteractable = true;
            stage.NotSkip = true;
            if (stage.FocusObject == null)
                stage.IsInteractable = false;
            tutorial.tutorialStages_StageTutorial[tutorial.curStage_StageTutorial - 1] = stage;
        }
        else if (IsWaitJournalEvent(stage.Event))
        {
            stage.FocusObject = null;
            stage.IsInteractable = false;
            stage.NotSkip = true;
            tutorial.tutorialStages_StageTutorial[tutorial.curStage_StageTutorial - 1] = stage;
        }
        else if (IsWaitForBillEvent(stage.Event))
        {
            stage.FocusObject = null;
            stage.IsInteractable = false;
            stage.NotSkip = true;
            tutorial.tutorialStages_StageTutorial[tutorial.curStage_StageTutorial - 1] = stage;
        }
        else if (stage.dialogue != null &&
                 stage.dialogue.TableEntryReference.KeyId == AssistantRewardTutorialEntryId)
        {
            stage.FocusObject = Main_Referencer.Instance.manager.contractManager.TutorialRewardCardBackground;
            tutorial.tutorialStages_StageTutorial[tutorial.curStage_StageTutorial - 1] = stage;
        }
        else if (stage.dialogue != null &&
                 stage.dialogue.TableEntryReference.KeyId == AssistantDetailsTutorialEntryId)
        {
            Button rewardInfoButton = Main_Referencer.Instance.manager.contractManager.TutorialRewardInfoButton;
            stage.FocusObject = rewardInfoButton != null ? rewardInfoButton.gameObject : null;
            tutorial.tutorialStages_StageTutorial[tutorial.curStage_StageTutorial - 1] = stage;
        }

        EndStageEvent();
        ExecuteStageEvent(stage.Event);
        Main_Referencer.Instance.manager.journalManager.RefreshTutorialTab();
        Main_Referencer.Instance.manager.contractManager.RefreshTutorialTooltipControls();
        Main_Referencer.Instance.manager.monsterManager.RefreshMissionAvailability();
        if (visual.skipTutorialButton != null)
            visual.skipTutorialButton.gameObject.SetActive(!stage.HideSkipTutorialButton);
        UpdateSpaceTexts(!stage.NotSkip);
        UpdateFocusObject(stage.FocusObject);
        UpdateCharacters();
        UpdateDialogue();
        if (IsReturnHeroEvent(stage.Event))
            ReturnTutorialHeroInScene();
        GameSaveSystem.RequestAutosave();
    }

    private void UpdateSpaceTexts(bool visible)
    {
        foreach (GameObject spaceText in tutorial.spaceTexts_StageTutorial)
        {
            if (spaceText != null)
                spaceText.SetActive(visible);
        }
    }

    private void ExecuteStageEvent(string eventId)
    {
        if (string.IsNullOrEmpty(eventId))
            return;

        if (IsWaitDoneEvent(eventId) || IsWaitJournalEvent(eventId) || IsWaitForBillEvent(eventId))
        {
            activeStageEventId = eventId;
            return;
        }

        if (IsReturnHeroEvent(eventId))
        {
            activeStageEventId = eventId;
            return;
        }

        int eventIndex = System.Array.FindIndex(tutorial.StageEvents, stageEvent => stageEvent.Id == eventId);
        if (eventIndex < 0)
            return;

        TutorialReferer.StageEvent stageEvent = tutorial.StageEvents[eventIndex];
        activeStageEventId = eventId;
        switch (eventId)
        {
            case "showMoney":
                ExecuteShowMoneyEvent();
                break;
            case "waitMail":
                ExecuteWaitMailEvent(stageEvent.waitToInstance);
                break;
            case "InstanceRecruit":
                ExecuteInstanceRecruitEvent();
                break;
            case "disableMissionComponents":
                tutorialQuestMail?.SetMissionComponentsActive(false);
                break;
            case "enableMissionComponents":
                tutorialQuestMail.SetMissionComponentsActive(true);
                Main_Referencer.Instance.visual.closeVoiceMailButton.gameObject.SetActive(true);
                break;
            case "removeBackIndo":
                Main_Referencer.Instance.visual.returnInfoButton.gameObject.SetActive(false);
                break;
            case "addBackInfo":
                Main_Referencer.Instance.visual.returnInfoButton.gameObject.SetActive(true);
                break;
            case "addMonsterSelect":
                tutorialQuestMail.MonstersButton.gameObject.SetActive(true);
                break;
            case "addAcceptButton":
                tutorialQuestMail.AcceptButton.gameObject.SetActive(true);
                break;
            case "removeContractButton":
            case "RemoveContractButton":
                Main_Referencer.Instance.visual.hireButton_ContractTooltip.gameObject.SetActive(false);
                break;
            case "addContractButton":
            case "AddContractButton":
                Main_Referencer.Instance.visual.hireButton_ContractTooltip.gameObject.SetActive(true);
                break;
            case "RemoveInteractionContract":
            case "removeInteractionContract":
                Main_Referencer.Instance.manager.contractManager.removeInteractionContract();
                break;
            case "AddInteractionContract":
            case "addinteractincontract":
                Main_Referencer.Instance.manager.contractManager.addinteractincontract();
                break;
            case "RemovePayOptions":
                Main_Referencer.Instance.visual.payButton_Bill.gameObject.SetActive(false);
                Main_Referencer.Instance.visual.notPayButton_Bill.gameObject.SetActive(false);
                break;
            case "AddPayOption":
                Main_Referencer.Instance.visual.payButton_Bill.gameObject.SetActive(true);
                break;
            case "AddNotPayOption":
                Main_Referencer.Instance.visual.notPayButton_Bill.gameObject.SetActive(true);
                break;
            case "CloseMail":
                Main_Referencer.Instance.manager.questManager.CloseTutorialVoiceMail();
                break;
        }
    }

    private void ExecuteInstanceRecruitEvent()
    {
        Main_Referencer references = Main_Referencer.Instance;
        references.manager.monsterManager.SetTutorialBackEnabled(true);
        CreateQuest_Data recruitQuest = references.quest.tutorialRecruitQuest;

        if (recruitQuest == null)
        {
            Debug.LogError("Tutorial Recruit Quest is not assigned in QuestReferencer.");
        }
        else
        {
            QuestMail_Info recruitMail = null;
            foreach (QuestMail_Info mail in references.visual.questMailContainer_VoiceMail.GetComponentsInChildren<QuestMail_Info>(true))
            {
                if (mail.QuestData != recruitQuest)
                    continue;

                recruitMail = mail;
                break;
            }

            if (recruitMail == null)
            {
                GameObject questMail = Instantiate(
                    references.visual.questMail_VoiceMail,
                    references.visual.questMailContainer_VoiceMail.transform
                );
                recruitMail = questMail.GetComponent<QuestMail_Info>();
                recruitMail.setInfo(recruitQuest);
            }

            if (recruitMail.DeclineButton != null)
                recruitMail.DeclineButton.gameObject.SetActive(false);
            tutorialRecruitQuestMail = recruitMail;
        }

        references.manager.telephoneManager.StartTutorialRinging();
    }

    private static bool IsWaitDoneEvent(string eventId) =>
        string.Equals(eventId, "WaitDone", System.StringComparison.OrdinalIgnoreCase) ||
        string.Equals(eventId, "WaitToDone", System.StringComparison.OrdinalIgnoreCase);

    private static bool IsWaitJournalEvent(string eventId) =>
        string.Equals(eventId, "WaitJournal", System.StringComparison.OrdinalIgnoreCase);

    internal static bool IsWaitForBillEvent(string eventId) =>
        string.Equals(eventId, "waitForBill", System.StringComparison.OrdinalIgnoreCase);

    private static bool IsReturnHeroEvent(string eventId) =>
        string.Equals(eventId?.Replace(" ", string.Empty), "returnhero", System.StringComparison.OrdinalIgnoreCase);

    private void ReturnTutorialHeroInScene()
    {
        TutorialReferer.TutorialStage stage = tutorial.tutorialStages_StageTutorial[tutorial.curStage_StageTutorial - 1];
        if (stage.IsPopUp)
            return;

        int speakingTalkerIndex = System.Array.FindIndex(
            tutorial.Talkers,
            talker => talker.Name == stage.Talker
        );
        if (speakingTalkerIndex >= 0 && tutorial.Talkers[speakingTalkerIndex].Person_Scene != null)
            tutorial.Talkers[speakingTalkerIndex].Person_Scene.SetActive(true);
    }

    private void EndStageEvent()
    {
        switch (activeStageEventId)
        {
            case "showMoney":
                EndShowMoneyEvent();
                break;
            case "waitMail":
                EndWaitMailEvent();
                break;
            case "disableMissionComponents":
                if (tutorialQuestMail != null)
                    tutorialQuestMail.InfoButton.gameObject.SetActive(true);
                break;
        }

        activeStageEventId = null;
    }

    private void ExecuteShowMoneyEvent()
    {
        VisualReferencer visual = Main_Referencer.Instance.visual;
        visual.moneyCanvas ??= visual.moneyText.canvas;
        visual.MoneyShower ??= visual.moneyText.transform.parent.gameObject;
        activeMoneyCanvas = visual.moneyCanvas;
        activeMoneyShower = visual.MoneyShower.GetComponent<RectTransform>();
        originalMoneyCanvasSortingOrder = activeMoneyCanvas.sortingOrder;
        originalMoneyCanvasOverrideSorting = activeMoneyCanvas.overrideSorting;
        originalMoneyCanvasScale = activeMoneyCanvas.transform.localScale;
        originalMoneyShowerPosition = activeMoneyShower.anchoredPosition;

        activeMoneyCanvas.overrideSorting = true;
        activeMoneyCanvas.sortingOrder = 15;
        activeMoneyCanvas.transform.localScale = Vector3.one;
        activeMoneyShower.DOKill();
        Vector2 offscreenPosition = originalMoneyShowerPosition;
        offscreenPosition.y = activeMoneyCanvas.GetComponent<RectTransform>().rect.height + activeMoneyShower.rect.height;
        activeMoneyShower.anchoredPosition = offscreenPosition;
        moneyShowerTween = activeMoneyShower.DOAnchorPos(originalMoneyShowerPosition, tutorial.colorTransitionDuration_StageTutorial)
            .SetEase(Ease.OutCubic)
            .SetUpdate(true);
    }

    private void EndShowMoneyEvent()
    {
        moneyShowerTween?.Kill();
        moneyShowerTween = null;
        if (activeMoneyShower != null)
        {
            activeMoneyShower.DOKill();
            activeMoneyShower.anchoredPosition = originalMoneyShowerPosition;
        }

        if (activeMoneyCanvas != null)
        {
            activeMoneyCanvas.sortingOrder = originalMoneyCanvasSortingOrder;
            activeMoneyCanvas.overrideSorting = originalMoneyCanvasOverrideSorting;
            activeMoneyCanvas.transform.localScale = originalMoneyCanvasScale;
        }

        activeMoneyShower = null;
        activeMoneyCanvas = null;
    }

    private void ExecuteWaitMailEvent(float waitToInstance)
    {
        VisualReferencer visual = Main_Referencer.Instance.visual;
        visual.closeVoiceMailButton.gameObject.SetActive(false);
        waitMailTween = DOVirtual.DelayedCall(waitToInstance, () =>
        {
            GameObject questMail = Instantiate(
                visual.questMail_VoiceMail,
                visual.questMailContainer_VoiceMail.transform
            );
            tutorialQuestMail = questMail.GetComponent<QuestMail_Info>();
            tutorialQuestMail.setInfo(Main_Referencer.Instance.quest.tutorialQuest);
            BindTutorialMissionFocus();
            waitMailTween = null;
            if (activeStageEventId != "waitMail")
                return;

            if (tutorialIntroRunning)
                pendingAutomaticStageAdvance = true;
            else
                NextStage();
        }).SetUpdate(true);
    }

    private void BindTutorialMissionFocus()
    {
        SetFocusObjectForDialogueEntry(MissionDetailsTutorialEntryId, tutorialQuestMail.InfoButton.gameObject);
        SetFocusObjectForDialogueEntry(SelectHeroTutorialEntryId, tutorialQuestMail.MonstersButton.gameObject);
        SetFocusObjectForDialogueEntry(AcceptMissionTutorialEntryId, tutorialQuestMail.AcceptButton.gameObject);
    }

    private void SetFocusObjectForDialogueEntry(long entryId, GameObject focusObject)
    {
        for (int i = 0; i < tutorial.tutorialStages_StageTutorial.Length; i++)
        {
            TutorialReferer.TutorialStage stage = tutorial.tutorialStages_StageTutorial[i];
            if (stage.dialogue?.TableEntryReference.KeyId != entryId)
                continue;

            stage.FocusObject = focusObject;
            tutorial.tutorialStages_StageTutorial[i] = stage;
            return;
        }
    }

    private void EndWaitMailEvent()
    {
        waitMailTween?.Kill();
        waitMailTween = null;
    }

    private void UpdateFocusObject(GameObject focusObject)
    {
        TutorialReferer.TutorialStage stage = tutorial.tutorialStages_StageTutorial[tutorial.curStage_StageTutorial - 1];
        if (object.ReferenceEquals(currentFocusObject, focusObject) && currentFocusObject != null &&
            currentFocusInteractable == stage.IsInteractable)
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

        bool isRecruitMissionWaitStage = IsWaitDoneEvent(stage.Event) &&
                                         tutorialRecruitQuestMail != null &&
                                         focusObject == tutorialRecruitQuestMail.FocusBackground;
        bool isAssistantRewardCardBackground = stage.dialogue != null &&
            stage.dialogue.TableEntryReference.KeyId == AssistantRewardTutorialEntryId;
        Graphic targetGraphic = focusObject.GetComponent<Graphic>();
        bool rectangularFocus = isAssistantRewardCardBackground ||
                                focusObject.name == "Outline_Image" ||
                                targetGraphic is Image targetImage && targetImage.sprite == null;
        if (rectangularFocus)
            CreateFocusRectOutline(focusObject.transform as RectTransform, startColor, pulseColor, halfCycleDuration,
                hideTargetGraphic: !isRecruitMissionWaitStage && !isAssistantRewardCardBackground);
        else
        {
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
                AddGraphicColorPulse(outline, startColor, pulseColor, halfCycleDuration);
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
                AddGraphicColorPulse(outline, startColor, pulseColor, halfCycleDuration);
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
                AddSpriteColorPulse(outline, startColor, pulseColor, halfCycleDuration);
            }
        }

        }

        if (stage.IsInteractable)
        {
            currentFocusHover = focusObject.GetComponent<TutorialFocusHover>();
            if (currentFocusHover == null)
                currentFocusHover = focusObject.AddComponent<TutorialFocusHover>();
            currentFocusHover.HoverChanged = SetFocusHovered;

            Button[] focusButtons = focusObject.GetComponentsInChildren<Button>(true);
            if (isRecruitMissionWaitStage)
            {
                tutorialRecruitAcceptFocusButton = tutorialRecruitQuestMail.AcceptButton;
                if (tutorialRecruitAcceptFocusButton != null)
                    tutorialRecruitAcceptFocusButton.onClick.AddListener(AdvanceAfterRecruitMissionAccepted);
            }
            else if (focusButtons.Length == 0)
                currentFocusHover.FocusClicked = AdvanceFromFocusObject;
            else
            {
                foreach (Button button in focusButtons)
                {
                    button.onClick.AddListener(AdvanceFromFocusObject);
                    activeFocusButtons.Add(button);
                }
            }
        }
    }

    private void CreateFocusRectOutline(
        RectTransform target,
        Color startColor,
        Color pulseColor,
        float halfCycleDuration,
        bool hideTargetGraphic = true)
    {
        Graphic targetGraphic = target.GetComponent<Graphic>();
        if (hideTargetGraphic && targetGraphic != null)
        {
            focusTargetOriginalGraphicColors.TryAdd(targetGraphic, targetGraphic.color);
            Color targetColor = targetGraphic.color;
            targetColor.a = 0f;
            targetGraphic.color = targetColor;
        }

        Vector2[] anchorMins = { new(0f, 1f), new(0f, 0f), new(0f, 0f), new(1f, 0f) };
        Vector2[] anchorMaxs = { new(1f, 1f), new(1f, 0f), new(0f, 1f), new(1f, 1f) };
        Vector2[] pivots = { new(0.5f, 1f), new(0.5f, 0f), new(0f, 0.5f), new(1f, 0.5f) };
        Vector2[] sizes = { new(0f, 6f), new(0f, 6f), new(6f, 0f), new(6f, 0f) };
        GameObject borderRootObject = new("Focus Outline", typeof(RectTransform), typeof(LayoutElement));
        RectTransform borderRoot = borderRootObject.GetComponent<RectTransform>();
        borderRoot.SetParent(target.parent, false);
        borderRoot.anchorMin = target.anchorMin;
        borderRoot.anchorMax = target.anchorMax;
        borderRoot.pivot = target.pivot;
        borderRoot.sizeDelta = target.sizeDelta;
        borderRoot.anchoredPosition = target.anchoredPosition;
        borderRoot.localRotation = target.localRotation;
        borderRoot.localScale = Vector3.one;
        borderRoot.SetAsLastSibling();
        borderRootObject.GetComponent<LayoutElement>().ignoreLayout = true;
        activeFocusOutlineObjects.Add(borderRootObject);
        activeFocusRectOutlines.Add(new FocusRectOutline(target, borderRoot));

        for (int i = 0; i < anchorMins.Length; i++)
        {
            GameObject edgeObject = new("Focus Outline Edge", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            RectTransform edgeRect = edgeObject.GetComponent<RectTransform>();
            edgeRect.SetParent(borderRoot, false);
            edgeRect.anchorMin = anchorMins[i];
            edgeRect.anchorMax = anchorMaxs[i];
            edgeRect.pivot = pivots[i];
            edgeRect.sizeDelta = sizes[i];
            edgeRect.anchoredPosition = Vector2.zero;

            RawImage edge = edgeObject.GetComponent<RawImage>();
            edge.texture = Texture2D.whiteTexture;
            edge.raycastTarget = false;
            edge.color = startColor;
            activeFocusOutlineObjects.Add(edgeObject);
            activeFocusOutlineGraphics.Add(edge);
            AddGraphicColorPulse(edge, startColor, pulseColor, halfCycleDuration);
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
                if (graphic != null)
                    graphic.color = Color.white;
            foreach (SpriteRenderer sprite in activeFocusOutlineSprites)
                if (sprite != null)
                    sprite.color = Color.white;
            return;
        }

        Color pulseColor = currentFocusOutlineColor;
        Color startColor = pulseColor * 0.25f;
        startColor.a = 1f;
        float halfCycleDuration = 0.5f / Mathf.Max(0.01f, tutorial.focusPulseSpeed_StageTutorial);

        foreach (Graphic graphic in activeFocusOutlineGraphics)
        {
            if (graphic == null)
                continue;

            graphic.color = startColor;
            AddGraphicColorPulse(graphic, startColor, pulseColor, halfCycleDuration);
        }

        foreach (SpriteRenderer sprite in activeFocusOutlineSprites)
        {
            if (sprite == null)
                continue;

            sprite.color = startColor;
            AddSpriteColorPulse(sprite, startColor, pulseColor, halfCycleDuration);
        }
    }

    private void AddGraphicColorPulse(Graphic graphic, Color startColor, Color endColor, float duration)
    {
        Color tweenColor = startColor;
        Tween colorTween = null;
        colorTween = DOTween.To(() => tweenColor, color =>
            {
                tweenColor = color;
                if (graphic == null)
                {
                    colorTween?.Kill();
                    return;
                }

                graphic.color = color;
            }, endColor, duration)
            .SetLoops(-1, LoopType.Yoyo)
            .SetEase(Ease.InOutSine)
            .SetUpdate(true)
            .SetTarget(graphic)
            .SetLink(graphic.gameObject, LinkBehaviour.KillOnDestroy);
        focusPulseTweens.Add(colorTween);
    }

    private void AddSpriteColorPulse(SpriteRenderer sprite, Color startColor, Color endColor, float duration)
    {
        Color tweenColor = startColor;
        Tween colorTween = null;
        colorTween = DOTween.To(() => tweenColor, color =>
            {
                tweenColor = color;
                if (sprite == null)
                {
                    colorTween?.Kill();
                    return;
                }

                sprite.color = color;
            }, endColor, duration)
            .SetLoops(-1, LoopType.Yoyo)
            .SetUpdate(true)
            .SetTarget(sprite)
            .SetLink(sprite.gameObject, LinkBehaviour.KillOnDestroy);
        focusPulseTweens.Add(colorTween);
    }

    private void ClearFocusObject()
    {
        foreach (Tween tween in focusPulseTweens)
            tween.Kill();
        focusPulseTweens.Clear();

        foreach (KeyValuePair<Graphic, Color> targetColor in focusTargetOriginalGraphicColors)
        {
            if (targetColor.Key != null)
                targetColor.Key.color = targetColor.Value;
        }
        focusTargetOriginalGraphicColors.Clear();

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
        if (tutorialRecruitAcceptFocusButton != null)
            tutorialRecruitAcceptFocusButton.onClick.RemoveListener(AdvanceAfterRecruitMissionAccepted);
        tutorialRecruitAcceptFocusButton = null;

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
        activeFocusRectOutlines.Clear();
        currentFocusObject = null;
        currentFocusInteractable = false;
    }

    private void OnDestroy()
    {
        RestorePhoneSorting();
        EndWaitMailEvent();
        introSequence?.Kill();
        if (visual != null && visual.skipTutorialButton != null)
            visual.skipTutorialButton.onClick.RemoveListener(SkipTutorial);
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

    private void AdvanceAfterRecruitMissionAccepted()
    {
        CreateQuest_Data recruitQuest = Main_Referencer.Instance.quest.tutorialRecruitQuest;
        if (!Main_Referencer.Instance.manager.questManager.IsAcceptedMissionInProgress(recruitQuest))
            return;

        Time.timeScale = timeScaleBeforeTutorial > 0f ? timeScaleBeforeTutorial : 1f;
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
            CompleteTutorial();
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
        if (stage.IsPopUp)
        {
            GameObject sceneCanvas = tutorial.scene_canvasTutorial;
            if (sceneCanvas.activeSelf)
            {
                sceneCanvas.transform.DOKill();
                sceneCanvas.transform.localScale = Vector3.one;
            }
            sceneCanvas.SetActive(false);
            if (sceneTutorialCanvasGroup != null)
                sceneTutorialCanvasGroup.blocksRaycasts = false;
            if (skipTutorialButtonCanvasGroup != null)
                skipTutorialButtonCanvasGroup.ignoreParentGroups = true;
        }
        else
        {
            if (sceneTutorialCanvasGroup != null)
                sceneTutorialCanvasGroup.blocksRaycasts = true;
            if (skipTutorialButtonCanvasGroup != null)
                skipTutorialButtonCanvasGroup.ignoreParentGroups = false;
            tutorial.popUp_CanvasTutorial.SetActive(false);
        }
        if (!activeCanvas.activeSelf)
        {
            activeCanvas.SetActive(true);
            activeCanvas.transform.DOKill();
            activeCanvas.transform.DOScale(Vector3.one, tutorial.colorTransitionDuration_StageTutorial).SetUpdate(true);
        }
        Main_Referencer.Instance.value.SetPopupOpen(gameObject, tutorialIntroRunning || stage.IsPopUp);
        if (IsWaitJournalEvent(stage.Event))
        {
            foreach (TutorialReferer.TalkerReference talkerWithoutJournal in tutorial.Talkers)
            {
                if (talkerWithoutJournal.Person_Scene != null)
                    talkerWithoutJournal.Person_Scene.SetActive(false);
                if (talkerWithoutJournal.Person_Popup != null)
                    talkerWithoutJournal.Person_Popup.SetActive(false);
                if (talkerWithoutJournal.Chat_Scene != null)
                    talkerWithoutJournal.Chat_Scene.SetActive(false);
                if (talkerWithoutJournal.Chat_PopUp != null)
                    talkerWithoutJournal.Chat_PopUp.SetActive(false);
            }
            return;
        }

        int talkerIndex = System.Array.FindIndex(tutorial.Talkers, talker => talker.Name == stage.Talker);

        if (talkerIndex < 0)
            return;

        bool characterStateChanged = talkerIndex != currentTalkerIndex || stage.IsPopUp != currentIsPopUp;
        for (int i = 0; i < tutorial.Talkers.Length; i++)
        {
            TutorialReferer.TalkerReference talker = tutorial.Talkers[i];
            bool isSpeaking = i == talkerIndex;
            if (talker.Person_Scene != null)
                talker.Person_Scene.SetActive(!stage.IsPopUp);
            if (talker.Person_Popup != null)
            {
                talker.Person_Popup.SetActive(stage.IsPopUp);
                if (stage.IsPopUp)
                {
                    Canvas popupCanvas = tutorial.popUp_CanvasTutorial.GetComponent<Canvas>();
                    int characterOrder = (popupCanvas != null ? popupCanvas.sortingOrder : stage.ChatLayer) +
                        (isSpeaking ? 2 : 1);
                    UnityEngine.Rendering.SortingGroup sortingGroup =
                        talker.Person_Popup.GetComponent<UnityEngine.Rendering.SortingGroup>();
                    if (sortingGroup != null)
                        sortingGroup.sortingOrder = characterOrder;
                }
            }
            if (talker.Chat_Scene != null)
                talker.Chat_Scene.SetActive(isSpeaking && !stage.IsPopUp && !tutorialIntroRunning);
            if (talker.Chat_PopUp != null)
                talker.Chat_PopUp.SetActive(isSpeaking && stage.IsPopUp && !tutorialIntroRunning);

            if (!characterStateChanged)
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
                    tutorial.colorTransitionDuration_StageTutorial)
                    .SetUpdate(true)
                    .SetLink(personVersion, LinkBehaviour.KillOnDestroy);
                TweenGraphicColors(personVersion, isSpeaking);
                TweenSpriteColors(personVersion, isSpeaking);
            }
        }

        GameObject activeChat = stage.IsPopUp ? tutorial.Talkers[talkerIndex].Chat_PopUp : tutorial.Talkers[talkerIndex].Chat_Scene;
        if (activeChat != null)
            activeChat.transform.SetAsLastSibling();

        currentTalkerIndex = talkerIndex;
        currentIsPopUp = stage.IsPopUp;
    }

    private void TweenGraphicColors(GameObject person, bool isSpeaking)
    {
        Graphic[] graphics = person.GetComponentsInChildren<Graphic>(true);
        if (graphics.Length == 0)
            return;

        Color[] startColors = new Color[graphics.Length];
        Color[] endColors = new Color[graphics.Length];
        for (int i = 0; i < graphics.Length; i++)
        {
            Graphic graphic = graphics[i];
            startColors[i] = graphic != null ? graphic.color : Color.white;
            endColors[i] = graphic != null && isSpeaking && originalGraphicColors.TryGetValue(graphic, out Color original)
                ? original
                : isSpeaking ? startColors[i] : tutorial.inactiveCharacterColor_StageTutorial;
        }

        float progress = 0f;
        DOTween.To(() => progress, value =>
            {
                progress = value;
                for (int i = 0; i < graphics.Length; i++)
                    if (graphics[i] != null)
                        graphics[i].color = Color.Lerp(startColors[i], endColors[i], value);
            }, 1f, tutorial.colorTransitionDuration_StageTutorial)
            .SetUpdate(true)
            .SetTarget(person.transform)
            .SetLink(person, LinkBehaviour.KillOnDestroy);
    }

    private void TweenSpriteColors(GameObject person, bool isSpeaking)
    {
        SpriteRenderer[] sprites = person.GetComponentsInChildren<SpriteRenderer>(true);
        if (sprites.Length == 0)
            return;

        Color[] startColors = new Color[sprites.Length];
        Color[] endColors = new Color[sprites.Length];
        for (int i = 0; i < sprites.Length; i++)
        {
            SpriteRenderer sprite = sprites[i];
            startColors[i] = sprite != null ? sprite.color : Color.white;
            endColors[i] = sprite != null && isSpeaking && originalSpriteColors.TryGetValue(sprite, out Color original)
                ? original
                : isSpeaking ? startColors[i] : tutorial.inactiveCharacterColor_StageTutorial;
        }

        float progress = 0f;
        DOTween.To(() => progress, value =>
            {
                progress = value;
                for (int i = 0; i < sprites.Length; i++)
                    if (sprites[i] != null)
                        sprites[i].color = Color.Lerp(startColors[i], endColors[i], value);
            }, 1f, tutorial.colorTransitionDuration_StageTutorial)
            .SetUpdate(true)
            .SetTarget(person.transform)
            .SetLink(person, LinkBehaviour.KillOnDestroy);
    }

    public void UpdateDialogue()
    {
        RestorePhoneSorting();
        TutorialReferer.TutorialStage stage = tutorial.tutorialStages_StageTutorial[tutorial.curStage_StageTutorial - 1];
        if (stage.dialogue == null || stage.dialogue.IsEmpty)
        {
            foreach (TutorialReferer.TalkerReference talkerWithoutDialogue in tutorial.Talkers)
            {
                if (talkerWithoutDialogue.Chat_Scene != null)
                    talkerWithoutDialogue.Chat_Scene.SetActive(false);
                if (talkerWithoutDialogue.Chat_PopUp != null)
                    talkerWithoutDialogue.Chat_PopUp.SetActive(false);
            }
            return;
        }

        int talkerIndex = System.Array.FindIndex(tutorial.Talkers, talker => talker.Name == stage.Talker);

        if (talkerIndex < 0)
            return;

        TutorialReferer.TalkerReference talker = tutorial.Talkers[talkerIndex];
        GameObject chat = stage.IsPopUp ? talker.Chat_PopUp : talker.Chat_Scene;
        if (chat == null)
            return;

        if (chat.transform is RectTransform chatRect && originalChatPositions.TryGetValue(chatRect, out Vector2 originalChatPosition))
        {
            Vector2 chatTarget = originalChatPosition + Vector2.up * stage.chatYPosition + Vector2.right * stage.chatXPosition;
            if (!currentChatTargets.TryGetValue(chatRect, out Vector2 currentChatTarget) || currentChatTarget != chatTarget)
            {
                chatRect.DOKill();
                currentChatTargets[chatRect] = chatTarget;
                chatRect.DOAnchorPos(chatTarget, tutorial.colorTransitionDuration_StageTutorial)
                    .SetEase(Ease.OutCubic)
                    .SetUpdate(true);
            }
        }

        Transform dialogueText = chat.transform.Find("Talk_Text");
        if (dialogueText != null && dialogueText.TryGetComponent(out LocalizeStringEvent localizedDialogue))
        {
            localizedDialogue.StringReference = stage.dialogue;
            localizedDialogue.RefreshString();
        }

        Canvas chatCanvas = chat.GetComponent<Canvas>();
        if (chatCanvas == null)
            chatCanvas = chat.AddComponent<Canvas>();

        if (chatCanvas != null)
        {
            GameObject activeTutorialCanvas = stage.IsPopUp
                ? tutorial.popUp_CanvasTutorial
                : tutorial.scene_canvasTutorial;
            Canvas parentCanvas = activeTutorialCanvas != null
                ? activeTutorialCanvas.GetComponent<Canvas>()
                : null;
            if (parentCanvas != null)
            {
                chatCanvas.renderMode = parentCanvas.renderMode;
                chatCanvas.worldCamera = parentCanvas.worldCamera;
            }
            chatCanvas.overrideSorting = true;
            if (chatCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                chatCanvas.worldCamera = chatCanvas.worldCamera != null ? chatCanvas.worldCamera : Camera.main;
            chatCanvas.sortingOrder = stage.ChatLayer;
            if (stage.IsPopUp)
            {
                Canvas popupCanvas = tutorial.popUp_CanvasTutorial.GetComponent<Canvas>();
                if (popupCanvas != null)
                    chatCanvas.sortingOrder = Mathf.Max(stage.ChatLayer, popupCanvas.sortingOrder + 4);
            }
            else
            {
                Canvas voicemailCanvas = visual.voiceMailCanvas_voiceMail.GetComponent<Canvas>();
                if (voicemailCanvas != null)
                    chatCanvas.sortingOrder = Mathf.Max(stage.ChatLayer, voicemailCanvas.sortingOrder + 1);
                sceneDialogueCanvas = chatCanvas;
            }
        }
    }

    private void RestorePhoneSorting()
    {
        sceneDialogueCanvas = null;
        if (phoneCanvas != null)
            phoneCanvas.sortingOrder = phoneRestingOrder;
    }
}
