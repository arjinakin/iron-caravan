using System;

namespace IronCaravan.Simulation
{
    public readonly struct LeaderboardRow
    {
        public readonly string Name;
        public readonly int Money;
        /// <summary>Eşit kazançta küçük olan önce gelir. Oyuncununki 0'dır.</summary>
        public readonly int Id;

        public LeaderboardRow(string name, int money, int id)
        {
            Name = name;
            Money = money;
            Id = id;
        }
    }

    /// <summary>Sıralama tablosu: uydurma sürücüler ve oyuncu, kazanca göre çoktan aza (Hybrid Quick Sort).</summary>
    public sealed class Leaderboard
    {
        const int PlayerId = 0;

        static readonly Comparison<LeaderboardRow> MoneyDown = (a, b) =>
        {
            int order = b.Money.CompareTo(a.Money);
            return order != 0 ? order : a.Id.CompareTo(b.Id);
        };

        readonly LeaderboardRow[] rows;

        public int Count => rows.Length;
        public LeaderboardRow this[int index] => rows[index];
        /// <summary>Oyuncunun sırası, 1'den başlar.</summary>
        public int PlayerRank { get; }
        public LeaderboardRow Player => rows[PlayerRank - 1];

        /// <summary>Aynı tohum hep aynı sürücüleri üretir. Ortalama O(n log n).</summary>
        public Leaderboard(string[] names, int driverCount, int minMoney, int maxMoney, int seed, string playerName, int playerMoney)
        {
            if (names.Length == 0) throw new ArgumentException("En az bir isim gerekli.", nameof(names));
            if (maxMoney < minMoney) throw new ArgumentOutOfRangeException(nameof(maxMoney));
            var random = new Random(seed);
            rows = new LeaderboardRow[driverCount + 1];
            rows[0] = new LeaderboardRow(playerName, playerMoney, PlayerId);
            int range = maxMoney - minMoney + 1;
            for (int i = 1; i < rows.Length; i++)
            {
                // İki sayının ortalaması: çoğu sürücü ortalarda, azı uçlarda olur.
                int money = minMoney + (random.Next(range) + random.Next(range)) / 2;
                rows[i] = new LeaderboardRow(names[random.Next(names.Length)], money, i);
            }
            MarketBoard.HybridQuickSort(rows, MoneyDown);
            for (int i = 0; i < rows.Length; i++)
                if (rows[i].Id == PlayerId) PlayerRank = i + 1;
        }
    }
}
