using System;
using UnityEngine;

namespace ColorSortMaster.Systems
{
    public static class DailyRewardManager
    {
        private static readonly int[] DailyRewards = { 50, 75, 100, 125, 150, 200, 300 };

        public static bool CanClaimToday()
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            return SaveManager.GetLastDailyRewardDate() != today;
        }

        public static int GetNextRewardCoins()
        {
            int streak = SaveManager.GetDailyStreak();
            int dayIndex = Mathf.Clamp(streak % DailyRewards.Length, 0, DailyRewards.Length - 1);
            return DailyRewards[dayIndex];
        }

        public static int ClaimDailyReward()
        {
            if (!CanClaimToday()) return 0;

            string today = DateTime.Now.ToString("yyyy-MM-dd");
            string yesterday = DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");
            string lastDate = SaveManager.GetLastDailyRewardDate();

            int newStreak = lastDate == yesterday ? SaveManager.GetDailyStreak() + 1 : 1;
            int reward = GetNextRewardCoins();

            SaveManager.SetDailyRewardClaimed(today, newStreak);
            CoinManager.AddCoins(reward);
            return reward;
        }
    }
}
