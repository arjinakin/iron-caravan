using System;

namespace IronCaravan.Simulation
{
    /// <summary>Alınıp satılan mal.</summary>
    public sealed class TradeGood
    {
        public readonly string Name;
        public readonly int Weight, BuyPrice, SellPrice;

        public int Profit => SellPrice - BuyPrice;
        public float ProfitPerWeight => (float)Profit / Weight;

        public TradeGood(string name, int weight, int buyPrice, int sellPrice)
        {
            if (weight <= 0) throw new ArgumentOutOfRangeException(nameof(weight));
            Name = name;
            Weight = weight;
            BuyPrice = buyPrice;
            SellPrice = sellPrice;
        }
    }

    /// <summary>Bir maldan kaç tane olduğu (istasyon stoku veya vagondaki yük).</summary>
    public sealed class GoodStack
    {
        public readonly TradeGood Good;
        public int Amount { get; internal set; }

        public GoodStack(TradeGood good, int amount)
        {
            Good = good;
            Amount = amount;
        }
    }

    /// <summary>Vagonlardaki yük. Yığınlar kâr/ağırlık oranına göre azalan sırada tutulur.</summary>
    public sealed class CargoHold
    {
        GoodStack[] stacks = new GoodStack[4];

        public readonly int Capacity;
        public int UsedWeight { get; private set; }
        public int ExpectedProfit { get; private set; }
        /// <summary>Kaç çeşit mal var.</summary>
        public int Count { get; private set; }
        public GoodStack this[int index] => index < Count ? stacks[index] : throw new ArgumentOutOfRangeException(nameof(index));

        public CargoHold(int capacity) { Capacity = capacity; }

        public bool Fits(TradeGood good) => UsedWeight + good.Weight <= Capacity;

        /// <summary>Bir tane yükler. Yeni mal, Insertion Sort adımıyla yerine oturur. O(n).</summary>
        public void Add(TradeGood good)
        {
            if (!Fits(good)) throw new InvalidOperationException("Vagonda yer yok.");
            UsedWeight += good.Weight;
            ExpectedProfit += good.Profit;

            for (int i = 0; i < Count; i++)
                if (stacks[i].Good == good) { stacks[i].Amount++; return; }

            if (Count == stacks.Length) Array.Resize(ref stacks, Count * 2);
            stacks[Count++] = new GoodStack(good, 1);
            MarketBoard.InsertLast(stacks, Count, MarketBoard.ByProfitPerWeight);
        }
    }

    /// <summary>Alım ve sıralama işlemleri.</summary>
    public static class MarketBoard
    {
        /// <summary>Kâr/ağırlık oranı yüksek olan önce.</summary>
        public static readonly Comparison<GoodStack> ByProfitPerWeight =
            (a, b) => b.Good.ProfitPerWeight.CompareTo(a.Good.ProfitPerWeight);

        /// <summary>İlk count-1 eleman sıralıyken son elemanı yerine kaydırır. O(n), kararlı.</summary>
        public static void InsertLast<T>(T[] items, int count, Comparison<T> compare)
        {
            T item = items[count - 1];
            int i = count - 1;
            while (i > 0 && compare(item, items[i - 1]) < 0)
            {
                items[i] = items[i - 1];
                i--;
            }
            items[i] = item;
        }

        /// <summary>Az sayıda eleman için kararlı sıralama. En kötü O(n²).</summary>
        public static void InsertionSort<T>(T[] items, Comparison<T> compare)
        {
            for (int count = 2; count <= items.Length; count++) InsertLast(items, count, compare);
        }

        public static bool CanBuy(GoodStack stock, Wallet wallet, CargoHold hold) =>
            stock.Amount > 0 && hold.Fits(stock.Good) && wallet.CanAfford(stock.Good.BuyPrice);

        /// <summary>Bir tane alıp vagona yükler; olmuyorsa hiçbir şey değiştirmez.</summary>
        public static bool TryBuy(GoodStack stock, Wallet wallet, CargoHold hold)
        {
            if (!CanBuy(stock, wallet, hold)) return false;
            wallet.TrySpend(stock.Good.BuyPrice);
            stock.Amount--;
            hold.Add(stock.Good);
            return true;
        }

        /// <summary>
        /// Oto Yükle: malları kâr/ağırlık oranına göre azalan sıralar, sırayla sığdığı kadar alır (açgözlü).
        /// Yüklenen adedi döndürür. O(n² + yüklenen).
        /// </summary>
        public static int AutoLoad(GoodStack[] stocks, Wallet wallet, CargoHold hold)
        {
            var sorted = (GoodStack[])stocks.Clone();
            InsertionSort(sorted, ByProfitPerWeight);
            int loaded = 0;
            foreach (GoodStack stock in sorted)
            {
                if (stock.Good.Profit <= 0) break;
                while (TryBuy(stock, wallet, hold)) loaded++;
            }
            return loaded;
        }
    }
}
