using System;
using IronCaravan.Simulation;
using NUnit.Framework;

public class MarketTests
{
    [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(8)] [TestCase(1000)]
    public void MergeSort_SortsAndKeepsEqualOrder(int count)
    {
        var random = new Random(count);
        var items = new (int key, int arrival)[count];
        long sum = 0;
        for (int i = 0; i < count; i++)
        {
            items[i] = (random.Next(10), i);
            sum += items[i].key;
        }
        MarketBoard.MergeSort(items, (a, b) => a.key.CompareTo(b.key));
        for (int i = 0; i < count; i++) sum -= items[i].key;
        Assert.AreEqual(0, sum);
        for (int i = 1; i < count; i++)
        {
            Assert.LessOrEqual(items[i - 1].key, items[i].key);
            if (items[i - 1].key == items[i].key) Assert.Less(items[i - 1].arrival, items[i].arrival);
        }
    }

    [Test]
    public void MergeSort_ByRarityAfterPrice_KeepsPriceOrderInsideRarity()
    {
        var goods = new[]
        {
            new TradeGood("Tuz", 2, 5, 11), new TradeGood("Kumaş", 1, 18, 30, Rarity.Uncommon),
            new TradeGood("Kömür", 3, 8, 14), new TradeGood("Yağ", 3, 22, 34, Rarity.Uncommon),
            new TradeGood("İlaç", 1, 45, 70, Rarity.Rare)
        };
        MarketBoard.MergeSort(goods, MarketBoard.PriceDown);
        MarketBoard.MergeSort(goods, MarketBoard.RarityUp);
        CollectionAssert.AreEqual(new[] { "Kömür", "Tuz", "Yağ", "Kumaş", "İlaç" }, Array.ConvertAll(goods, g => g.Name));
    }

    static CargoHold DesignCargo()
    {
        var hold = new CargoHold(40);
        for (int i = 0; i < 3; i++) hold.Add(Cloth);
        for (int i = 0; i < 18; i++) hold.Add(Salt);
        return hold;
    }

    static readonly TradeGood Cloth = new TradeGood("Kumaş", 1, 18, 30), Salt = new TradeGood("Tuz", 2, 5, 11);

    [Test]
    public void SellAll_MatchesDesignDocumentExample()
    {
        CargoHold hold = DesignCargo();
        var wallet = new Wallet(6);
        // Pazardaki mal başka bir nesnedir; adıyla eşleşir ve pazarın fiyatı geçer.
        Assert.AreEqual(90, MarketBoard.SellAll(new TradeGood("Kumaş", 1, 18, 30), wallet, hold));
        Assert.AreEqual(1, hold.Count);
        Assert.AreEqual("Tuz", hold[0].Good.Name);
        Assert.AreEqual(36, hold.UsedWeight);
        Assert.AreEqual(198, MarketBoard.SellAll(Salt, wallet, hold));
        Assert.AreEqual(6 + 288, wallet.Money);
        Assert.AreEqual(0, hold.Count);
        Assert.AreEqual(0, hold.UsedWeight);
        Assert.AreEqual(0, hold.ExpectedProfit);
    }

    [Test]
    public void SellAll_NotOwned_ChangesNothing()
    {
        CargoHold hold = DesignCargo();
        var wallet = new Wallet(6);
        Assert.AreEqual(0, MarketBoard.SellAll(new TradeGood("İlaç", 1, 45, 70), wallet, hold));
        Assert.AreEqual(6, wallet.Money);
        Assert.AreEqual(39, hold.UsedWeight);
    }

    [Test]
    public void Hill_StartsFlat_EndsAtFullHeight_NeverJumps()
    {
        var hill = new HillProfile(100f, 50f, 7f);
        Assert.AreEqual(0f, hill.HeightAt(-5f));
        Assert.AreEqual(0f, hill.HeightAt(100f));
        Assert.AreEqual(3.5f, hill.HeightAt(125f), 0.001f);
        Assert.AreEqual(7f, hill.HeightAt(150f));
        Assert.AreEqual(7f, hill.HeightAt(900f));
        for (float d = 95f; d < 155f; d += 0.5f)
        {
            float rise = hill.HeightAt(d + 0.5f) - hill.HeightAt(d);
            Assert.GreaterOrEqual(rise, 0f);
            Assert.Less(rise, 0.12f);
        }
    }
}
