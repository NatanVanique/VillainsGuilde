
using System.Collections.Generic;
using TriInspector;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Localization.Components;
using UnityEngine.Localization;
using TMPro;

[DeclareFoldoutGroup("Room", Expanded = true)]
[DeclareFoldoutGroup("Bars", Expanded = true)]
[DeclareFoldoutGroup("Voice Mail", Expanded = true)]
[DeclareFoldoutGroup("Monster Selection", Expanded = true)]
[DeclareFoldoutGroup("Looking For Job", Expanded = true)]
[DeclareFoldoutGroup("Contract Tooltip", Expanded = true)]
[DeclareFoldoutGroup("Bill", Expanded = true)]
[DeclareFoldoutGroup("Telephone", Expanded = true)]
[DeclareFoldoutGroup("Journal", Expanded = true)]
[DeclareFoldoutGroup("Duck", Expanded = true)]
[DeclareFoldoutGroup("Life", Expanded = true)]
[DeclareFoldoutGroup("Fade", Expanded = true)]
[DeclareFoldoutGroup("Day Cycle", Expanded = true)]
[DeclareFoldoutGroup("Money", Expanded = true)]

public class VisualReferencer : MonoBehaviour
{
    [Group("Money")] public TextMeshProUGUI moneyText;
    [Group("Money")] public Canvas moneyCanvas;
    [Group("Money")] public GameObject MoneyShower;

    [Group("Fade")] public Animator fadeAnimator;

    [Group("Day Cycle")] public LocalizeStringEvent dayText_Daycicle;
    [Group("Day Cycle")] public TMP_Text hourText_Daycicle;
    [Group("Day Cycle")] public TMP_Text formatText_Daycicle;
    [Group("Day Cycle")] public Image hourClockBg_Daycicle;
    [Group("Day Cycle")] public RectTransform hourClockPointer_Daycicle;
    [Group("Day Cycle")] public Sprite sunshineSky_Daycicle;
    [Group("Day Cycle")] public Sprite daySky_Daycicle;
    [Group("Day Cycle")] public Sprite sunsetSky_Daycicle;
    [Group("Day Cycle")] public Sprite nightSky_Daycicle;
    

    [Group("Life")] public GameObject healthContainer;
    [Group("Life")] public GameObject failedContainer;
    [Group("Life")] public GameObject defeatContainer;
    [Group("Life")] public Button defeatMenuButton;
    [Group("Life")] public Button defeatNewGameButton;
    [Group("Life")] public Image[] healthImages_Life = new Image[3];
    [Group("Life")] public Image[] failedHealthImages_Life = new Image[3];
    [Group("Life")] public GameObject arrowDefeatScreen;

    [System.Serializable]
    public struct RoomScreenReference
    {
        public int position;
        public RectTransform screen;
    }

    [Group("Duck")] public GameObject duckObject;
    [Group("Duck")] public Button duckButton;

    //[Group("Room")] public Image colorImage_Room;
    [Group("Room")] public Image[] colorImages_Room = new Image[0];
    [Group("Room")] public Button previousScreenButton_Room;
    [Group("Room")] public Button nextScreenButton_Room;
    [Group("Room")] public List<RoomScreenReference> screensRoom = new List<RoomScreenReference>();

    [Group("Bars")] public GameObject barsCanvas_Bars;
    [Group("Bars")] public GameObject top_Bars;
    [Group("Bars")] public GameObject bottom_Bars;
    [Group("Bars")] public Image background_Bars;

    [Group("Voice Mail")] public GameObject voiceMailCanvas_voiceMail;
    [Group("Voice Mail")] public GameObject questMail_VoiceMail;
    [Group("Voice Mail")] public GameObject questMailContainer_VoiceMail;
    [Group("Voice Mail")] public GameObject firstVision;
    [Group("Voice Mail")] public GameObject infoVision;
    [Group("Voice Mail")] public Transform requirementsContent;
    [Group("Voice Mail")] public Transform rewardsIconsContent;
    [Group("Voice Mail")] public Button returnInfoButton;
    [Group("Voice Mail")] public Button closeVoiceMailButton;
    [Group("Voice Mail")] public Image voiceMailBackground;
    [Group("Voice Mail")] public TMP_Text missionTitleText;
    [Group("Voice Mail")] public TMP_Text missionDescriptionText;
    [Group("Voice Mail")] public RectTransform goodDiscoveriesContent;
    [Group("Voice Mail")] public RectTransform badDiscoveriesContent;
    [Group("Voice Mail")] public Color routeQuestMailBackgroundColor = new(0.45f, 0.15f, 0.55f, 1f);
    [Group("Voice Mail")] public Color routeQuestMailTextColor = Color.white;
    [Group("Voice Mail")] public Color questMailAccentSourceColor = new(0.765f, 0.231f, 0.529f, 1f);
    [Group("Voice Mail")] public Color routeQuestMailAccentColor = Color.black;

    [Group("Monster Selection")] public GameObject selectionCanvas_MonsterSelection;
    [Group("Monster Selection")] public GameObject roomMonsters;
    [Group("Monster Selection")] public GameObject vacationControls_MonsterSelection;
    [Group("Monster Selection")] public Button vacationButton_MonsterSelection;
    [Group("Monster Selection")] public Image monsterImage_MonsterSelection;
    [Group("Monster Selection")] public TMP_Text monsterNameText_MonsterSelection;
    [Group("Monster Selection")] public LocalizeStringEvent specialAbilityText_MonsterSelection;
    [Group("Monster Selection")] public LocalizeStringEvent levelText_MonsterSelection;
    [Group("Monster Selection")] public Slider levelSlider_MonsterSelection;
    [Group("Monster Selection")] public Slider happinessSlider_MonsterSelection;
    [Group("Monster Selection")] public StatSlider[] statSliders_MonsterSelection;
    [Group("Monster Selection")] public Button previousButton_MonsterSelection;
    [Group("Monster Selection")] public Button nextButton_MonsterSelection;
    [Group("Monster Selection")] public Button sendButton_MonsterSelection;
    [Group("Monster Selection")] public TMP_Text sendButtonText_MonsterSelection;
    [Group("Monster Selection")] public Button backButton_MonsterSelection;
    [Group("Monster Selection")] public Button infoButton_MonsterSelection;
    [Group("Monster Selection")] public Button historyBackButton_MonsterSelection;
    [Group("Monster Selection")] public GameObject statsContent_MonsterSelection;
    [Group("Monster Selection")] public GameObject historyContent_MonsterSelection;
    [Group("Monster Selection")] public TMP_Text historyText_MonsterSelection;

    [Group("Looking For Job")] public Canvas lookingForJobCanvas_LookingForJob;
    [Group("Looking For Job")] public GameObject contractCard_LookingForJob;
    [Group("Looking For Job")] public GameObject contractCardContainer_LookingForJob;

    [Group("Contract Tooltip")] public Canvas contractTooltipCanvas_ContractTolltip;
    [Group("Contract Tooltip")] public Button infoButton_ContractTolltip;
    [Group("Contract Tooltip")] public Button statsButton_ContractTolltip;
    [Group("Contract Tooltip")] public Button hireButton_ContractTooltip;
    [Group("Contract Tooltip")] public Button returnButton_ContractTooltip;
    [Group("Contract Tooltip")] public GameObject infoWindow_ContractTooltip;
    [Group("Contract Tooltip")] public GameObject statsWindow_ContractTooltip;
    [Group("Contract Tooltip")] public StatSlider[] statsSlider_ContractTolltip;
    [Group("Contract Tooltip")] public Image bigImage_ContractTolltip;
    [Group("Contract Tooltip")] public Image iconImage__ContractTolltip;
    [Group("Contract Tooltip")] public LocalizeStringEvent nameText_ContractTolltip;
    [Group("Contract Tooltip")] public LocalizeStringEvent descriptionText_ContractTolltip;

    [Group("Bill")] public Button payButton_Bill;
    [Group("Bill")] public Button notPayButton_Bill;

    [Group("Telephone")] public Animator telephoneAnimator_Telephone;
    [Group("Telephone")] public GameObject closedPhone;
    [Group("Telephone")] public GameObject openPhone;
    [Group("Telephone")] public GameObject[] closedPhoneOutlines;
    [Group("Telephone")] public GameObject openPhoneOutline;

    [Group("Tutorial")] public Button skipTutorialButton;

    [Group("Telephone")] public Button phoneButton;

    [Group("Journal")] public GameObject journalCanvas_Journal;
    [Group("Journal")] public LocalizeStringEvent dayLabel_Journal;
    [Group("Journal")] public GameObject smallNewsDivider_Journal;
    [Group("Journal")] public UnityEngine.UI.ScrollRect scrollRect_Journal;
    [Group("Journal")] public GameObject singleNewContainer_Journal;
    [Group("Journal")] public GameObject[] singleNews_Journal;
    [Group("Journal")] public GameObject routeNewContainer_Journal;
    [Group("Journal")] public GameObject routeNew_Journal;
    [Group("Journal")] public LocalizeStringEvent titleText_Journal;
    [Group("Journal")] public Button tabButton_Journal;
    [Group("Journal")] public LocalizeStringEvent tabText_Journal;
    [Group("Journal")] public GameObject rewardsNew_Journal;
    [Group("Journal")] public GameObject characterXpElement_Journal;

    internal void RegisterBillOptionButtons(Button payButton, Button notPayButton)
    {
        payButton_Bill = payButton;
        notPayButton_Bill = notPayButton;
    }

    [Group("Journal")]
    [ListDrawerSettings(ShowElementLabels = true)]
    public RewardComponenet[] rewardsNewComponents_Journal;

    [System.Serializable]
    [DeclareFoldoutGroup("References", Expanded = true)]
    public class RewardComponenet
    {
        public string displayName;

        public Slider progressSlider;

        public TextMeshProUGUI numbersValueText;

        public TextMeshProUGUI LevelValueText;

        public GameObject levelUpObject;
    }

    [System.Serializable]
    [DeclareBoxGroup("References", Title = "Referências")]
    public class StatSlider
    {
        [Group("References")]
        public CreateMonster_Data.StatsTypes statType;

        [Group("References")]
        public Slider slider;
    }
}
