using System;
using UnityEngine;

namespace ColorSortMaster.Systems
{
    public static class CoinManager
    {
        public static event Action<int> OnCoinsChanged;

        public static int Coins => SaveManager.GetCoins();

        public static void Initialize()
        {
            SaveManager.Initialize();
        }

        public static void AddCoins(int amount)
        {
            if (amount <= 0) return;
            int updated = Coins + amount;
            SaveManager.SetCoins(updated);
            OnCoinsChanged?.Invoke(updated);
        }

        public static bool TrySpendCoins(int amount)
        {
            if (amount <= 0) return true;
            if (Coins < amount) return false;

            int updated = Coins - amount;
            SaveManager.SetCoins(updated);
            OnCoinsChanged?.Invoke(updated);
            return true;
        }
    }
}
