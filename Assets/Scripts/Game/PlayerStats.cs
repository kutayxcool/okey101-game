using System;
using UnityEngine;

namespace Okey.Game
{
    [Serializable]
    public sealed class PlayerStatsData
    {
        public int okeyMatches;
        public int okeyWins;
        public int okeyHands;
        public int bestOpenPoints;
        public int pistiMatches;
        public int pistiWins;
        public int pistiCount;
        public int jackPistiCount;
        public int damaMatches;
        public int damaWins;
        public int damaDraws;
        public long netEarnings;
        public long granted;          // Ayarlar'dan kendine verilen fişler
        public string lastDailyChips; // Son günlük bedava fiş tarihi (yyyy-MM-dd)
        public int casinoRounds;
    }

    // Yerel oyuncu profili ve kahvehane istatistikleri (PlayerPrefs JSON).
    public sealed class PlayerStats
    {
        const string PrefKey = "okey_player_stats_v1";
        public PlayerStatsData Data { get; private set; }

        public PlayerStats(PlayerStatsData initial = null)
        {
            Data = initial ?? LoadData();
        }

        public int TotalMatches => Data.okeyMatches + Data.pistiMatches + Data.damaMatches;
        public int TotalWins => Data.okeyWins + Data.pistiWins + Data.damaWins;
        public int WinRatePercent => TotalMatches > 0 ? Mathf.RoundToInt(100f * TotalWins / TotalMatches) : 0;
        public long CurrentBalance => Math.Max(0L, Okey.Core.StakeLedger.DefaultStartingWallet + Data.netEarnings + Data.granted);
        public const int DailyChips = 10000, DailyBelow = 1000;

        // Kumar masasından dönen güncel bakiye: fark net kazanca yazılır.
        public void SetBalance(long balance)
        {
            long diff = Math.Max(0L, balance) - CurrentBalance;
            if (diff == 0) return;
            Data.netEarnings += diff;
            Save();
        }

        public void Grant(long amount)
        {
            if (amount <= 0) return;
            Data.granted += Math.Min(amount, 1_000_000_000L);
            Save();
        }

        // Bakiye azaldıysa günde bir kez bedava fiş. Verildiyse true.
        public bool ClaimDaily(DateTime today)
        {
            string key = today.ToString("yyyy-MM-dd");
            if (CurrentBalance >= DailyBelow || Data.lastDailyChips == key) return false;
            Data.lastDailyChips = key;
            Data.granted += DailyChips;
            Save();
            return true;
        }

        public void RecordOkeyHand(int openedPoints = 0)
        {
            Data.okeyHands++;
            if (openedPoints > Data.bestOpenPoints) Data.bestOpenPoints = openedPoints;
            Save();
        }

        public void RecordOkeyMatch(bool won, int netChange)
        {
            Data.okeyMatches++;
            if (won) Data.okeyWins++;
            Data.netEarnings += netChange;
            Save();
        }

        public void RecordPistiCapture(int points)
        {
            if (points >= 20) Data.jackPistiCount++;
            else if (points >= 10) Data.pistiCount++;
            Save();
        }

        public void RecordPistiMatch(bool won, int netChange)
        {
            Data.pistiMatches++;
            if (won) Data.pistiWins++;
            Data.netEarnings += netChange;
            Save();
        }

        public void RecordDamaMatch(bool won, bool draw, int netChange)
        {
            Data.damaMatches++;
            if (won) Data.damaWins++;
            else if (draw) Data.damaDraws++;
            Data.netEarnings += netChange;
            Save();
        }

        public void Reset()
        {
            Data = new PlayerStatsData();
            Save();
        }

        public string SummaryLine()
        {
            if (TotalMatches == 0 && Data.pistiCount == 0 && Data.jackPistiCount == 0)
                return "İlk maçına hazır";
            int totalPisti = Data.pistiCount + Data.jackPistiCount;
            string earnings = Data.netEarnings == 0 ? ""
                : Data.netEarnings > 0 ? $"  ·  +${Data.netEarnings:N0}" : $"  ·  -${-Data.netEarnings:N0}";
            return $"{TotalWins}/{TotalMatches} galibiyet (%{WinRatePercent})" +
                (totalPisti > 0 ? $"  ·  {totalPisti} pişti" : "") + earnings;
        }

        public static string Serialize(PlayerStatsData d) => JsonUtility.ToJson(d ?? new PlayerStatsData());

        public static PlayerStatsData Deserialize(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new PlayerStatsData();
            try { return JsonUtility.FromJson<PlayerStatsData>(json) ?? new PlayerStatsData(); }
            catch (ArgumentException) { return new PlayerStatsData(); }
        }

        static PlayerStatsData LoadData() => Deserialize(PlayerPrefs.GetString(PrefKey, ""));

        public void Save()
        {
            if (Application.isBatchMode) return;
            PlayerPrefs.SetString(PrefKey, Serialize(Data));
            PlayerPrefs.Save();
        }
    }
}
