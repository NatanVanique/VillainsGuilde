using UnityEngine;

public sealed class MoneyManager : MonoBehaviour
{
    [SerializeField] private long balance;

    public long Balance => balance;

    public bool TrySpend(long coins)
    {
        if (coins < 0 || coins > balance)
            return false;

        balance -= coins;
        GameSaveSystem.RequestAutosave();
        return true;
    }

    internal void RestoreBalance(long savedBalance)
    {
        balance = savedBalance;
    }

    public void Credit(long coins)
    {
        if (coins > 0)
        {
            balance = balance > long.MaxValue - coins ? long.MaxValue : balance + coins;
            GameSaveSystem.RequestAutosave();
        }
    }
}
