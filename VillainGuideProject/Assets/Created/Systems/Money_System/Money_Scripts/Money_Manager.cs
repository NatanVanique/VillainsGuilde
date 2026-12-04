using UnityEngine;

public sealed class MoneyManager : MonoBehaviour
{
    private void Start()
    {
        RefreshBalanceText();
    }

    public long Balance => Main_Referencer.Instance.value.balance_InventoryValues;

    public bool TrySpend(long coins)
    {
        if (coins < 0 || coins > Main_Referencer.Instance.value.balance_InventoryValues)
            return false;

        Main_Referencer.Instance.value.balance_InventoryValues -= coins;
        RefreshBalanceText();
        GameSaveSystem.RequestAutosave();
        return true;
    }

    internal void RestoreBalance(long savedBalance)
    {
        Main_Referencer.Instance.value.balance_InventoryValues = savedBalance;
        RefreshBalanceText();
    }

    public void Credit(long coins)
    {
        if (coins > 0)
        {
            Main_Referencer.Instance.value.balance_InventoryValues = Main_Referencer.Instance.value.balance_InventoryValues > long.MaxValue - coins ? long.MaxValue : Main_Referencer.Instance.value.balance_InventoryValues + coins;
            RefreshBalanceText();
            GameSaveSystem.RequestAutosave();
        }
    }

    private void RefreshBalanceText()
    {
        var moneyText = Main_Referencer.Instance.visual.moneyText;
        if (moneyText != null)
            moneyText.text = Balance.ToString("N0");
    }
}
