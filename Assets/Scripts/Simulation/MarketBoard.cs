using System;

namespace IronCaravan.Simulation
{
    public enum Rarity { Common, Uncommon, Rare }

    /// <summary>Alınıp satılan mal.</summary>
    public sealed class TradeGood
    {
        public readonly string Name;
        public readonly int Weight, BuyPrice, SellPrice;
        public readonly Rarity Rarity;

        public int Profit => SellPrice - BuyPrice;
        public float ProfitPerWeight => (float)Profit / Weight;

        public TradeGood(string name, int weight, int buyPrice, int sellPrice, Rarity rarity = Rarity.Common)
        {
            if (weight <= 0) throw new ArgumentOutOfRangeException(nameof(weight));
            Name = name;
            Weight = weight;
            BuyPrice = buyPrice;
            SellPrice = sellPrice;
            Rarity = rarity;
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

        /// <summary>Bu maldan kaç tane var. Mallar sahneler arasında adlarıyla tanınır. O(n).</summary>
        public int AmountOf(string goodName)
        {
            int index = IndexOf(goodName);
            return index < 0 ? 0 : stacks[index].Amount;
        }

        /// <summary>Malın hepsini indirir, kaç tane olduğunu döndürür; kalanların sırası bozulmaz. O(n).</summary>
        public int RemoveAll(string goodName)
        {
            int index = IndexOf(goodName);
            if (index < 0) return 0;
            GoodStack removed = stacks[index];
            Count--;
            for (int i = index; i < Count; i++) stacks[i] = stacks[i + 1];
            stacks[Count] = null;
            UsedWeight -= removed.Good.Weight * removed.Amount;
            ExpectedProfit -= removed.Good.Profit * removed.Amount;
            return removed.Amount;
        }

        int IndexOf(string goodName)
        {
            for (int i = 0; i < Count; i++)
                if (stacks[i].Good.Name == goodName) return i;
            return -1;
        }
    }

    /// <summary>Alım ve sıralama işlemleri.</summary>
    public static class MarketBoard
    {
        /// <summary>Kâr/ağırlık oranı yüksek olan önce.</summary>
        public static readonly Comparison<GoodStack> ByProfitPerWeight =
            (a, b) => b.Good.ProfitPerWeight.CompareTo(a.Good.ProfitPerWeight);

        // Pazar tablosu: çoktan aza ve azdan çoğa.
        public static readonly Comparison<TradeGood> PriceDown = (a, b) => b.SellPrice.CompareTo(a.SellPrice);
        public static readonly Comparison<TradeGood> PriceUp = (a, b) => a.SellPrice.CompareTo(b.SellPrice);
        public static readonly Comparison<TradeGood> WeightDown = (a, b) => b.Weight.CompareTo(a.Weight);
        public static readonly Comparison<TradeGood> WeightUp = (a, b) => a.Weight.CompareTo(b.Weight);
        public static readonly Comparison<TradeGood> RarityDown = (a, b) => ((int)b.Rarity).CompareTo((int)a.Rarity);
        public static readonly Comparison<TradeGood> RarityUp = (a, b) => ((int)a.Rarity).CompareTo((int)b.Rarity);

        /// <summary>
        /// Merge Sort: önce 1'erli, sonra 2'şerli, 4'erli... sıralı parçalar birleştirilir.
        /// Kararlıdır: eşit olanlar önceki sırasını korur. O(n log n), ek bellek O(n).
        /// </summary>
        public static void MergeSort<T>(T[] items, Comparison<T> compare)
        {
            T[] from = items, to = new T[items.Length];
            for (int size = 1; size < items.Length; size *= 2)
            {
                for (int start = 0; start < items.Length; start += size * 2)
                {
                    int middle = Math.Min(start + size, items.Length);
                    int end = Math.Min(start + size * 2, items.Length);
                    int left = start, right = middle;
                    for (int i = start; i < end; i++)
                    {
                        // Eşitlikte soldaki önce: kararlılık buradan gelir.
                        bool takeLeft = left < middle && (right >= end || compare(from[left], from[right]) <= 0);
                        to[i] = takeLeft ? from[left++] : from[right++];
                    }
                }
                (from, to) = (to, from);
            }
            if (from != items) Array.Copy(from, items, items.Length);
        }

        const int SmallPart = 16;

        /// <summary>
        /// Hybrid Quick Sort: büyük parçaları Quick Sort böler, 16'dan küçük kalanları sondaki Insertion Sort düzeltir.
        /// Yerinde çalışır. Ortalama O(n log n), en kötü O(n²); yığın derinliği O(log n). Kararlı değildir.
        /// </summary>
        public static void HybridQuickSort<T>(T[] items, Comparison<T> compare)
        {
            QuickPart(items, 0, items.Length - 1, compare);
            InsertionSort(items, compare); // her eleman yerine en çok 16 adım uzakta
        }

        static void QuickPart<T>(T[] items, int low, int high, Comparison<T> compare)
        {
            while (high - low >= SmallPart)
            {
                // Pivot, baştaki, ortadaki ve sondaki elemanın ortancası: sıralı listede de iyi böler.
                int middle = low + (high - low) / 2;
                if (compare(items[middle], items[low]) < 0) Swap(items, middle, low);
                if (compare(items[high], items[low]) < 0) Swap(items, high, low);
                if (compare(items[high], items[middle]) < 0) Swap(items, high, middle);
                T pivot = items[middle];

                int left = low, right = high;
                while (left <= right)
                {
                    while (compare(items[left], pivot) < 0) left++;
                    while (compare(items[right], pivot) > 0) right--;
                    if (left <= right) Swap(items, left++, right--);
                }

                // Küçük parça için kendini çağırır, büyük parçayla döngüde devam eder.
                if (right - low < high - left)
                {
                    QuickPart(items, low, right, compare);
                    low = left;
                }
                else
                {
                    QuickPart(items, left, high, compare);
                    high = right;
                }
            }
        }

        static void Swap<T>(T[] items, int a, int b) => (items[a], items[b]) = (items[b], items[a]);

        /// <summary>Trendeki bu malın hepsini pazar fiyatına satar, kazanılan parayı döndürür.</summary>
        public static int SellAll(TradeGood marketGood, Wallet wallet, CargoHold hold)
        {
            int earned = hold.RemoveAll(marketGood.Name) * marketGood.SellPrice;
            wallet.Earn(earned);
            return earned;
        }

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
