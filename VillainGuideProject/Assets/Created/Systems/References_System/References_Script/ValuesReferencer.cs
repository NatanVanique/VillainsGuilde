
using TriInspector;
using UnityEngine;
using UnityEngine.Localization;
using System.Collections.Generic;

[DeclareFoldoutGroup("Hour Values", Expanded = true)]
[DeclareFoldoutGroup("Time Calls", Expanded = true)]
[DeclareFoldoutGroup("Bars", Expanded = true)]
[DeclareFoldoutGroup("Popularity", Expanded = true)]
[DeclareFoldoutGroup("Telephone Values", Expanded = true)]
[DeclareFoldoutGroup("Quest Values", Expanded = true)]
[DeclareFoldoutGroup("Monster Values", Expanded = true)]
[DeclareFoldoutGroup("Journal Values", Expanded = true)]
[DeclareFoldoutGroup("Game Values", Expanded = true)]
[DeclareFoldoutGroup("Inventory Values", Expanded = true)]

public class ValuesReferencer : MonoBehaviour
{
    private readonly HashSet<GameObject> openPopups = new();

    [Group("Hour Values")] public Gradient dayGradient_HourValues;
    [Group("Hour Values")] public int currentHour_HourValues;
    [Group("Hour Values")] public float dayInMinutes_HourValues;
    [Group("Hour Values")] public int currentDay_HourValues = 1;

    [Group("Time Calls")] public int beforeOfficeDayStartHour_TimeCalls = 6;
    [Group("Time Calls")] [Range(0, 23)] public int billHour_TimeCalls = 7;
    [Group("Time Calls")] public int OfficeDayStartHour_TimeCalls = 8;
    [Group("Time Calls")] public int OfficeNightStartHour_TimeCalls = 18;

    [Group("Bars")] public float velocity_Bars;

    [Group("Popularity")] [Range(0f, 100f)] public int popularityXp_Popularity;
    [Group("Popularity")] public int maxPopularityLevel_Popularity = 10;
    [Group("Popularity")] [Slider(1, nameof(maxPopularityLevel_Popularity))] public int popularityLevel_Popularity = 1;

    [Group("Telephone Values")] public bool telephoneRinging;
    [Group("Telephone Values")] public AnimationCurve callChancePerHour_TelephoneValues;
    [Group("Telephone Values")] public int popularitysToNewTry_TelephoneValues;
    [Group("Telephone Values")] public int hoursToTryTick_TelephoneValues;
    [Group("Telephone Values")] public int ringingRepeats_TelephoneValues;

    [Group("Quest Values")]
    public int daysToStartRouteQuest_QuestValues;

    [Group("Monster Values")] [Min(1)] public int vacationDays_MonsterValues = 2;

    public List<List<(CreateQuest_Data data, MonsterReferencer.Monsters monster, bool isWinned, bool attempted)>> realizedDayRegister = new();

    [Group("Journal Values")] public LocalizedString DailyNewsText_JournalValues;
    [Group("Journal Values")] public LocalizedString RewardsText_JournalValues;
    [Group("Journal Values")] public LocalizedString RewardsTabText_JournalValues;
    [Group("Journal Values")] public LocalizedString NewsTabText_JournalValues;
    [Group("Journal Values")] public LocalizedString NoMissionResults_JournalValues;
    [Group("Journal Values")] public LocalizedString MissingWinArticle_JournalValues;
    [Group("Journal Values")] public LocalizedString MissingLossArticle_JournalValues;

    [Group("Game Values")] public GameStates curState_GameValues;
    [Group("Game Values")] public bool hasPopUp_GameValues;
    
    [Group("Inventory Values")] public long balance_InventoryValues;


    public void SetPopupOpen(GameObject popup, bool isOpen)
    {
        if (popup == null)
        {
            return;
        }

        if (isOpen)
        {
            openPopups.Add(popup);
        }
        else
        {
            openPopups.Remove(popup);
        }

        hasPopUp_GameValues = openPopups.Count > 0;
    }

    public enum  GameStates
    {
        History,
        Tutorial,
        Normal,
        Working,
        Tense,
    }
}
