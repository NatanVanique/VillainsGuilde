using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

public sealed class MonsterManager : MonoBehaviour
{
    [SerializeField] private LocalizeStringEvent costText;
    [SerializeField] private Button dismissButton;

    private readonly List<MonsterReferencer.Monsters> availableMonsters = new();
    private RoomMonsterInteraction[] roomMonsters;
    private MonsterReferencer.Monsters roomProfile;
    private string sendLabel;
    private LocalizeStringEvent sendButtonLocalization;
    private QuestMail_Info selectedQuest;
    private LocalizedString displayedName;
    private LocalizedString displayedHistory;
    private int selectedIndex;
    private HorizontalTabTransition selectionTabs;
    private bool tutorialBackEnabled;

    private void Start()
    {
        VisualReferencer visual = Main_Referencer.Instance.visual;
        selectionTabs = new HorizontalTabTransition(
            visual.statsContent_MonsterSelection, visual.historyContent_MonsterSelection, exitDuration: 0.13f);
        sendLabel = visual.sendButtonText_MonsterSelection.text;
        sendButtonLocalization = visual.sendButtonText_MonsterSelection.GetComponent<LocalizeStringEvent>();
        if (sendButtonLocalization != null)
            sendButtonLocalization.OnUpdateString.AddListener(SetSendLabel);
        visual.previousButton_MonsterSelection.onClick.AddListener(SelectPrevious);
        visual.nextButton_MonsterSelection.onClick.AddListener(SelectNext);
        visual.sendButton_MonsterSelection.onClick.AddListener(SendMonster);
        visual.backButton_MonsterSelection.onClick.AddListener(BackFromSelection);
        visual.infoButton_MonsterSelection.onClick.AddListener(() => SetHistoryVisible(true));
        visual.historyBackButton_MonsterSelection.onClick.AddListener(() => SetHistoryVisible(false));
        visual.vacationButton_MonsterSelection.onClick.AddListener(GiveVacation);
        dismissButton.onClick.AddListener(DismissMonster);
        roomMonsters = visual.roomMonsters.GetComponentsInChildren<RoomMonsterInteraction>(true);
        Main_Referencer.Instance.manager.dayCicleManager.DayChanged += RefreshRoster;
        RefreshRoster();
    }

    private void OnDestroy()
    {
        ClearDisplayedName();
        ClearDisplayedHistory();
        if (sendButtonLocalization != null)
            sendButtonLocalization.OnUpdateString.RemoveListener(SetSendLabel);
        if (Main_Referencer.Instance != null)
            Main_Referencer.Instance.manager.dayCicleManager.DayChanged -= RefreshRoster;
    }

    private void SetSendLabel(string localizedLabel)
    {
        sendLabel = localizedLabel;
        if (selectedQuest != null && availableMonsters.Count > 0 &&
            Main_Referencer.Instance.visual.selectionCanvas_MonsterSelection.activeInHierarchy)
        {
            UpdateSendButton(availableMonsters[selectedIndex]);
        }
    }

    public bool OpenSelection(QuestMail_Info quest, bool deferDisplay = false)
    {
        if (quest.AssignedMonster?.monstersProfile != null &&
            !quest.AssignedMonster.monstersProfile.canBeSentOnMissions)
        {
            quest.AssignMonster(null);
        }

        CollectAvailableMonsters();
        if (availableMonsters.Count == 0)
        {
            return false;
        }

        selectedQuest = quest;
        roomProfile = null;
        selectedIndex = availableMonsters.IndexOf(quest.AssignedMonster);
        if (selectedIndex < 0)
        {
            QuestManager quests = Main_Referencer.Instance.manager.questManager;
            selectedIndex = Mathf.Max(0, availableMonsters.FindIndex(monster => !quests.IsMonsterOnMission(monster)));
        }
        VisualReferencer visual = Main_Referencer.Instance.visual;
        visual.previousButton_MonsterSelection.gameObject.SetActive(true);
        visual.nextButton_MonsterSelection.gameObject.SetActive(true);
        visual.sendButton_MonsterSelection.gameObject.SetActive(true);
        visual.backButton_MonsterSelection.interactable = !TutorialReferer.IsPlaying || tutorialBackEnabled;
        visual.vacationControls_MonsterSelection.SetActive(false);
        visual.voiceMailCanvas_voiceMail.SetActive(false);
        RefreshSelection();
        Main_Referencer.Instance.manager.questManager.SetMonsterSelectionPaused(quest, paused: true);
        if (!deferDisplay)
            ShowSelectionAfterRoomTransition();
        return true;
    }

    internal void ShowSelectionAfterRoomTransition()
    {
        if (selectedQuest != null)
            ShowSelection(Main_Referencer.Instance.visual.selectionCanvas_MonsterSelection);
    }

    private void ShowSelection(GameObject selectionCanvas)
    {
        if (selectionCanvas.activeSelf)
            return;

        SetHistoryVisible(false, animate: false);
        Image background = selectionCanvas.transform.Find("Background_Image")?.GetComponent<Image>();
        selectionCanvas.SetActive(true);
        if (background == null)
            return;

        background.canvasRenderer.SetAlpha(0f);
        background.CrossFadeAlpha(1f, 0.15f, ignoreTimeScale: true);
    }

    private void SetHistoryVisible(bool visible, bool animate = true)
    {
        VisualReferencer visual = Main_Referencer.Instance.visual;
        if (animate)
            selectionTabs.ShowAlternate(visible);
        else
            selectionTabs.Reset();
        visual.infoButton_MonsterSelection.gameObject.SetActive(!visible);
        visual.historyBackButton_MonsterSelection.gameObject.SetActive(visible);
    }

    internal void OpenRoomProfile(CreateMonster_Data profile)
    {
        Main_Referencer references = Main_Referencer.Instance;
        VisualReferencer visual = references.visual;
        if (visual.selectionCanvas_MonsterSelection.activeSelf || profile == null)
            return;

        MonsterReferencer.Monsters monster = FindMonster(profile);
        if (monster == null || !profile.canBeSentOnMissions ||
            !monster.IsAvailable(references.value.currentDay_HourValues) ||
            references.manager.questManager.IsMonsterInProgress(monster))
            return;

        selectedQuest = null;
        roomProfile = monster;
        visual.previousButton_MonsterSelection.gameObject.SetActive(false);
        visual.nextButton_MonsterSelection.gameObject.SetActive(false);
        visual.sendButton_MonsterSelection.gameObject.SetActive(false);
        visual.vacationControls_MonsterSelection.SetActive(true);
        visual.backButton_MonsterSelection.interactable = true;
        RefreshSelection();
        ShowSelection(visual.selectionCanvas_MonsterSelection);
    }

    internal MonsterReferencer.Monsters FindMonster(CreateMonster_Data profile)
    {
        return Array.Find(Main_Referencer.Instance.monster.monsters,
            monster => monster != null && monster.monstersProfile == profile);
    }

    internal void RefreshRoster()
    {
        Main_Referencer references = Main_Referencer.Instance;
        foreach (RoomMonsterInteraction view in roomMonsters)
        {
            MonsterReferencer.Monsters monster = FindMonster(view.Profile);
            if (monster?.monstersProfile == null || !monster.monstersProfile.canBeSentOnMissions)
            {
                view.SetRosterState(available: false, showPreview: false);
                continue;
            }

            bool available = monster.IsAvailable(references.value.currentDay_HourValues) &&
                !references.manager.questManager.IsMonsterInProgress(monster);
            view.SetRosterState(available, showPreview: !monster.contracted);
        }

        if (selectedQuest == null)
            return;

        MonsterReferencer.Monsters previousSelection = selectedIndex >= 0 && selectedIndex < availableMonsters.Count
            ? availableMonsters[selectedIndex]
            : null;
        CollectAvailableMonsters();
        if (availableMonsters.Count == 0)
        {
            CloseSelection();
            return;
        }

        int previousIndex = availableMonsters.IndexOf(previousSelection);
        selectedIndex = previousIndex >= 0 ? previousIndex : 0;
        RefreshSelection();
    }

    private void CollectAvailableMonsters()
    {
        Main_Referencer references = Main_Referencer.Instance;
        availableMonsters.Clear();
        foreach (MonsterReferencer.Monsters monster in references.monster.monsters)
        {
            if (monster != null && monster.IsAvailable(references.value.currentDay_HourValues) &&
                monster.monstersProfile.canBeSentOnMissions)
                availableMonsters.Add(monster);
        }
    }

    private void BackFromSelection()
    {
        if (!TutorialReferer.IsPlaying || tutorialBackEnabled)
            CloseSelection();
    }

    internal void SetTutorialBackEnabled(bool enabled)
    {
        tutorialBackEnabled = enabled;
        if (Main_Referencer.Instance != null)
            Main_Referencer.Instance.visual.backButton_MonsterSelection.interactable =
                !TutorialReferer.IsPlaying || tutorialBackEnabled;
    }

    public void CloseSelection()
    {
        VisualReferencer visual = Main_Referencer.Instance.visual;
        if (!visual.selectionCanvas_MonsterSelection.activeSelf)
        {
            return;
        }

        QuestMail_Info questSelection = selectedQuest;
        ClearDisplayedName();
        ClearDisplayedHistory();
        visual.selectionCanvas_MonsterSelection.SetActive(false);
        SetHistoryVisible(false, animate: false);
        if (roomProfile != null)
        {
            roomProfile = null;
            return;
        }

        Main_Referencer.Instance.manager.questManager.SetMonsterSelectionPaused(questSelection, paused: false);
        selectedQuest = null;
        visual.voiceMailCanvas_voiceMail.SetActive(true);
        RoomManager roomManager = Main_Referencer.Instance.manager.roomManager;
        roomManager.GoToScreen(0);
        roomManager.ReactivateNavigationButtons();
    }

    private void SelectPrevious()
    {
        selectedIndex = (selectedIndex + availableMonsters.Count - 1) % availableMonsters.Count;
        RefreshSelection();
    }

    private void SelectNext()
    {
        selectedIndex = (selectedIndex + 1) % availableMonsters.Count;
        RefreshSelection();
    }

    private void GiveVacation()
    {
        Main_Referencer references = Main_Referencer.Instance;
        if (!CanManageRoomMonster(references))
            return;

        roomProfile.vacationReturnDay = references.value.currentDay_HourValues +
            Mathf.Max(1, references.value.vacationDays_MonsterValues);
        FinishRoomAction();
    }

    private void DismissMonster()
    {
        Main_Referencer references = Main_Referencer.Instance;
        if (!CanManageRoomMonster(references) || !HasOtherContractedMonster(references))
            return;

        roomProfile.contracted = false;
        roomProfile.contractedDay = 0;
        roomProfile.vacationReturnDay = 0;
        FinishRoomAction();
    }

    private bool CanManageRoomMonster(Main_Referencer references) =>
        roomProfile != null && roomProfile.IsAvailable(references.value.currentDay_HourValues) &&
        !references.manager.questManager.IsMonsterOnMission(roomProfile);

    private bool HasOtherContractedMonster(Main_Referencer references)
    {
        // Recruitment rewards require a monster capable of completing a mission.
        foreach (MonsterReferencer.Monsters monster in references.monster.monsters)
        {
            if (monster != roomProfile && monster?.monstersProfile != null && monster.contracted &&
                monster.monstersProfile.canBeSentOnMissions)
                return true;
        }

        return false;
    }

    private void FinishRoomAction()
    {
        CloseSelection();
        RefreshRoster();
        GameSaveSystem.RequestAutosave();
    }

    private void SendMonster()
    {
        if (selectedQuest == null)
        {
            return;
        }

        MonsterReferencer.Monsters monster = availableMonsters[selectedIndex];
        if (UpdateSendButton(monster))
        {
            return;
        }

        if (selectedQuest.AssignedMonster == monster)
        {
            selectedQuest.AssignMonster(null);
            UpdateSendButton(monster);
            GameSaveSystem.RequestAutosave();
            return;
        }

        selectedQuest.AssignMonster(monster);
        CloseSelection();
        GameSaveSystem.RequestAutosave();
    }

    internal string GetSelectedMonsterId(QuestMail_Info mail)
    {
        return selectedQuest == mail && availableMonsters.Count > 0
            ? availableMonsters[selectedIndex].monstersProfile.SaveId : null;
    }

    internal void RestoreSelection(QuestMail_Info mail, MonsterReferencer.Monsters selected)
    {
        if (!OpenSelection(mail))
        {
            Main_Referencer references = Main_Referencer.Instance;
            references.visual.voiceMailCanvas_voiceMail.SetActive(true);
            references.manager.telephoneManager.SetPhoneState(isOpen: true);
            return;
        }
        int index = availableMonsters.IndexOf(selected);
        if (index >= 0 && index != selectedIndex)
        {
            selectedIndex = index;
            RefreshSelection();
        }
    }

    private bool UpdateSendButton(MonsterReferencer.Monsters monster)
    {
        Main_Referencer references = Main_Referencer.Instance;
        QuestManager quests = references.manager.questManager;
        bool isInProgress = quests.IsMonsterInProgress(monster);
        bool assignedHere = selectedQuest != null && selectedQuest.AssignedMonster == monster;
        bool reservedElsewhere = !isInProgress && !assignedHere && quests.IsMonsterOnMission(monster);
        bool waitingForTutorial = TutorialReferer.IsPlaying &&
            selectedQuest?.QuestData == references.quest.tutorialQuest &&
            !references.tutorial.IsFocusedAction(references.visual.sendButton_MonsterSelection.gameObject);
        bool blocked = !monster.monstersProfile.canBeSentOnMissions || isInProgress || reservedElsewhere ||
            !monster.IsAvailable(references.value.currentDay_HourValues) || waitingForTutorial;

        references.visual.sendButton_MonsterSelection.interactable = !blocked;
        bool alreadyOnMission = isInProgress || reservedElsewhere;
        bool useLocalizedLabel = !alreadyOnMission && !assignedHere;
        if (sendButtonLocalization != null)
            sendButtonLocalization.enabled = useLocalizedLabel;
        references.visual.sendButtonText_MonsterSelection.text = alreadyOnMission ? "Já está em missão"
            : assignedHere ? "Remove"
            : sendLabel;
        return blocked;
    }

    public void RefreshMissionAvailability()
    {
        if ((selectedQuest != null || roomProfile != null) &&
            Main_Referencer.Instance.visual.selectionCanvas_MonsterSelection.activeSelf)
        {
            RefreshAction();
        }
    }

    public void OnQuestMailResolved(QuestMail_Info quest)
    {
        if (selectedQuest == quest)
        {
            CloseSelection();
        }
        else
        {
            RefreshMissionAvailability();
        }
    }

    private void RefreshSelection()
    {
        MonsterReferencer.Monsters monster = roomProfile ?? availableMonsters[selectedIndex];
        CreateMonster_Data profile = monster.monstersProfile;
        RefreshAction();
        VisualReferencer visual = Main_Referencer.Instance.visual;
        bool canNavigate = roomProfile == null && availableMonsters.Count > 1;
        visual.previousButton_MonsterSelection.interactable = canNavigate;
        visual.nextButton_MonsterSelection.interactable = canNavigate;
        visual.monsterImage_MonsterSelection.sprite = profile.bigImage;
        UpdateDisplayedHistory(profile.monsterDescription);
        visual.specialAbilityText_MonsterSelection.StringReference =
            new LocalizedString("Stats", $"{profile.mainPower}_Stats");
        visual.specialAbilityText_MonsterSelection.RefreshString();
        RefreshLevelDisplay(monster, visual);
        if (costText != null)
        {
            costText.StringReference.Arguments = new object[] { monster.GetBillCost() };
            costText.RefreshString();
        }
        visual.levelSlider_MonsterSelection.SetValueWithoutNotify((float)monster.monsterLevel / MonsterReferencer.MaxMonsterLevel);
        visual.happinessSlider_MonsterSelection.SetValueWithoutNotify(monster.happiness);

        foreach (VisualReferencer.StatSlider stat in visual.statSliders_MonsterSelection)
        {
            stat.slider.SetValueWithoutNotify(monster.GetStatValue(stat.statType));
        }

        ClearDisplayedName();
        string profileName = profile.name;
        visual.monsterNameText_MonsterSelection.text =
            profileName.EndsWith("Data", StringComparison.Ordinal) ? profileName[..^4] : profileName;
        if (profile.monsterName != null && !profile.monsterName.IsEmpty)
        {
            displayedName = profile.monsterName;
            displayedName.StringChanged += SetMonsterName;
        }
    }

    private static void RefreshLevelDisplay(MonsterReferencer.Monsters monster, VisualReferencer visual)
    {
        if (visual.levelText_MonsterSelection != null)
        {
            visual.levelText_MonsterSelection.enabled = true;
            visual.levelText_MonsterSelection.StringReference.Arguments =
                new object[] { monster.monsterLevel };
            visual.levelText_MonsterSelection.RefreshString();
        }

        if (visual.selectionCanvas_MonsterSelection == null)
            return;

        foreach (LocalizeStringEvent localizedText in
                 visual.selectionCanvas_MonsterSelection.GetComponentsInChildren<LocalizeStringEvent>(true))
        {
            if (localizedText.StringReference.TableEntryReference.KeyId != 26358681611L)
                continue;

            localizedText.enabled = true;
            localizedText.StringReference.Arguments = new object[] { monster.monsterLevel };
            localizedText.RefreshString();
        }
    }

    private void RefreshAction()
    {
        if (roomProfile == null)
        {
            UpdateSendButton(availableMonsters[selectedIndex]);
            return;
        }

        Main_Referencer references = Main_Referencer.Instance;
        bool canManage = CanManageRoomMonster(references);
        references.visual.vacationButton_MonsterSelection.interactable = canManage;
        dismissButton.interactable = canManage && HasOtherContractedMonster(references);
    }

    private void UpdateDisplayedHistory(LocalizedString history)
    {
        if (history == displayedHistory && displayedHistory != null)
            return;

        ClearDisplayedHistory();
        SetMonsterHistory(string.Empty);
        if (history != null && !history.IsEmpty)
        {
            displayedHistory = history;
            displayedHistory.StringChanged += SetMonsterHistory;
        }
    }

    private void SetMonsterHistory(string localizedHistory)
    {
        Main_Referencer.Instance.visual.historyText_MonsterSelection.text = localizedHistory;
    }

    private void ClearDisplayedHistory()
    {
        if (displayedHistory == null)
            return;

        displayedHistory.StringChanged -= SetMonsterHistory;
        displayedHistory = null;
    }

    private void SetMonsterName(string localizedName)
    {
        Main_Referencer.Instance.visual.monsterNameText_MonsterSelection.text = localizedName;
    }

    private void ClearDisplayedName()
    {
        if (displayedName != null)
        {
            displayedName.StringChanged -= SetMonsterName;
            displayedName = null;
        }
    }
}
