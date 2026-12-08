using System;
using UnityEngine;

public sealed class BillManager : MonoBehaviour
{
    [Header("Charges in coins")]
    [SerializeField, Min(1)] private int classBillingIntervalDays = 7;
    [SerializeField, Min(0)] private int classCost = 15;

    [Header("Presentation")]
    [SerializeField] private BillView view;
    [SerializeField] private RectTransform titleThe;
    [SerializeField] private RectTransform titleBill;

    private Main_Referencer references;
    private ManagerReferencer Managers => references.manager;
    private int scheduledDay;
    private int openDay;
    private long total;
    private bool penaltyPending;
    private float previousTimeScale = 1f;

    internal bool IsOpen => openDay > 0;

    private void Start()
    {
        references = Main_Referencer.Instance;
        if (references == null || view == null || titleThe == null || titleBill == null)
        {
            enabled = false;
            return;
        }

        view.Initialize(titleThe, titleBill, Pay, Decline);
        references.visual.RegisterBillOptionButtons(view.PayButton, view.NotPayButton);
        Managers.dayCicleManager.BillTime += Schedule;
    }

    private void OnEnable()
    {
        if (references != null)
            Managers.dayCicleManager.BillTime += Schedule;
    }

    private void OnDisable()
    {
        if (references != null)
            Managers.dayCicleManager.BillTime -= Schedule;

        if (openDay > 0)
        {
            scheduledDay = openDay;
            openDay = 0;
            view.Hide();
            ResumeTime();
        }
        else if (penaltyPending)
        {
            FinishPenalty(false);
        }
    }

    private void Schedule()
    {
        int day = references.value.currentDay_HourValues;
        if (day > 1 && Managers.lifeManager.CurrentLives > 0)
            scheduledDay = day;
    }

    private void Update()
    {
        if (GameplayPause.IsPaused || (TutorialReferer.IsPlaying &&
            !TutorialManager.IsWaitForBillEvent(references.tutorial.CurrentStage.Event)))
            return;

        if (scheduledDay <= 0 || Managers.lifeManager.CurrentLives <= 0 ||
            Managers.journalManager.IsPresentingEdition || Time.timeScale <= 0f)
            return;

        int day = scheduledDay;
        scheduledDay = 0;
        previousTimeScale = Time.timeScale;
        ShowBill(day, animate: true);
        GameSaveSystem.RequestAutosave();
    }

    private void ShowBill(int day, bool animate)
    {
        Managers.questManager.CloseVoiceMailForPopup();
        openDay = day;
        Time.timeScale = 0f;
        view.ClearDetails();
        int classCharge = day % Mathf.Max(1, classBillingIntervalDays) == 0 ? Mathf.Max(0, classCost) : 0;

        long employeeCharge = 0;
        foreach (var monster in references.monster.monsters)
        {
            if (monster?.monstersProfile == null || !monster.contracted || monster.contractedDay >= day)
                continue;

            CreateMonster_Data profile = monster.monstersProfile;
            int cost = monster.GetBillCost();
            string name = profile.name.EndsWith("Data", StringComparison.Ordinal) ? profile.name[..^4] : profile.name;
            view.AddEmployee(name, profile.monsterName, cost);
            employeeCharge += cost;
        }

        long damageCharge = 0;
        var editions = references.value.realizedDayRegister;
        if (day < editions.Count)
        {
            foreach (var report in editions[day])
            {
                if (report.isWinned || report.data.type != CreateQuest_Data.QuestType.Route)
                    continue;

                int cost = Mathf.Max(0, report.data.damageCost);
                if (cost == 0)
                    continue;

                view.AddDamage(report.data.name, report.data.questName, cost);
                damageCharge += cost;
            }
        }

        total = classCharge + employeeCharge + damageCharge;
        view.SetAmounts(classCharge, employeeCharge, damageCharge, total);
        view.SetCanPay(Managers.moneyManager.Balance >= total);

        RectTransform room = Managers.roomManager.TryGetRoomScreen(Managers.roomManager.CurrentScreen, out var screen)
            ? screen.parent as RectTransform
            : null;
        view.Show(animate, room);
    }

    private void Pay()
    {
        if (openDay <= 0 || !view.IsReady)
            return;

        if (!Managers.moneyManager.TrySpend(total))
        {
            view.SetCanPay(false);
            return;
        }

        CloseBill();
        ResumeTime();
    }

    private void Decline()
    {
        if (openDay <= 0 || !view.IsReady)
            return;

        CloseBill();
        penaltyPending = true;
        Managers.lifeManager.LoseLife(1);
        Managers.lifeManager.PlayFailedPanel(FinishPenalty);
    }

    private void CloseBill()
    {
        openDay = 0;
        view.Hide();
        GameSaveSystem.RequestAutosave();
    }

    private void FinishPenalty(bool survived)
    {
        if (!penaltyPending)
            return;

        penaltyPending = false;
        ResumeTime();
        GameSaveSystem.RequestAutosave();
    }

    private void ResumeTime()
    {
        Time.timeScale = previousTimeScale;
    }

    internal void CaptureState(GameplaySaveData data)
    {
        data.scheduledBillDay = scheduledDay;
        data.openBillDay = openDay;
        data.billPenaltyPending = penaltyPending;
        data.timeScaleBeforeBill = previousTimeScale;
    }

    internal void RestoreState(GameplaySaveData data)
    {
        if (!isActiveAndEnabled)
            return;

        scheduledDay = data.scheduledBillDay;
        previousTimeScale = data.timeScaleBeforeBill;
        if (data.billPenaltyPending)
        {
            penaltyPending = true;
            Time.timeScale = 0f;
            Managers.lifeManager.PlayFailedPanel(FinishPenalty);
        }
        else if (data.openBillDay > 0)
        {
            ShowBill(data.openBillDay, animate: false);
        }
    }
}
