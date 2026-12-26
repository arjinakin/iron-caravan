using IronCaravan.Simulation;
using NUnit.Framework;

public class StationTests
{
    [Test]
    public void Platform_BoardsInArrivalOrder_SkipsLeft_VipFirst()
    {
        var platform = new PlatformQueue();
        var woman = new Passenger("Kadın", 25, 60f);
        var porter = new Passenger("Hamal", 25, 5f);
        var third = new Passenger("Yolcu", 25, 60f);
        platform.Arrive(woman);
        platform.Arrive(porter);
        platform.Arrive(third);

        Assert.AreSame(woman, platform.BoardNext());
        Assert.IsFalse(platform.Tick(4f));
        Assert.IsTrue(platform.Tick(2f));
        Assert.AreEqual(PassengerState.Left, porter.State);
        Assert.AreEqual(1, platform.WaitingCount);

        var governor = new Passenger("Vali", 75, 0f, true);
        platform.Arrive(governor);
        Assert.IsFalse(platform.Tick(1f));
        Assert.AreSame(governor, platform.BoardNext());
        Assert.AreSame(third, platform.BoardNext());
        Assert.IsNull(platform.BoardNext());
        Assert.AreEqual(0, platform.WaitingCount);
    }

    static GoodStack[] TuzkayaStock() => new[]
    {
        new GoodStack(new TradeGood("Kömür", 3, 8, 14), 10),
        new GoodStack(new TradeGood("Tuz", 2, 5, 11), 20),
        new GoodStack(new TradeGood("Tahıl", 2, 6, 10), 10),
        new GoodStack(new TradeGood("Kumaş", 1, 18, 30), 3)
    };

    [Test]
    public void AutoLoad_MatchesDesignDocumentExample()
    {
        var wallet = new Wallet(100);
        var hold = new CargoHold(20);
        Assert.AreEqual(11, MarketBoard.AutoLoad(TuzkayaStock(), wallet, hold));
        Assert.AreEqual(6, wallet.Money);
        Assert.AreEqual(19, hold.UsedWeight);
        Assert.AreEqual(178 - 94, hold.ExpectedProfit);
        Assert.AreEqual("Kumaş", hold[0].Good.Name);
        Assert.AreEqual(3, hold[0].Amount);
        Assert.AreEqual("Tuz", hold[1].Good.Name);
        Assert.AreEqual(8, hold[1].Amount);
    }

    [Test]
    public void ManualLoading_KeepsCargoSorted()
    {
        GoodStack[] stock = TuzkayaStock();
        var wallet = new Wallet(1000);
        var hold = new CargoHold(100);
        foreach (GoodStack good in stock) Assert.IsTrue(MarketBoard.TryBuy(good, wallet, hold));
        Assert.IsTrue(MarketBoard.TryBuy(stock[0], wallet, hold));

        Assert.AreEqual(4, hold.Count);
        for (int i = 1; i < hold.Count; i++)
            Assert.GreaterOrEqual(hold[i - 1].Good.ProfitPerWeight, hold[i].Good.ProfitPerWeight);
        // Eşit oranda önce yüklenen önde kalır.
        Assert.AreEqual("Kömür", hold[2].Good.Name);
        Assert.AreEqual(2, hold[2].Amount);
        Assert.AreEqual("Tahıl", hold[3].Good.Name);
    }

    [Test]
    public void TryBuy_FullOrPoorOrOutOfStock_ChangesNothing()
    {
        var salt = new TradeGood("Tuz", 2, 5, 11);
        var stock = new GoodStack(salt, 1);
        Assert.IsFalse(MarketBoard.TryBuy(stock, new Wallet(4), new CargoHold(10)));
        Assert.IsFalse(MarketBoard.TryBuy(stock, new Wallet(50), new CargoHold(1)));
        Assert.AreEqual(1, stock.Amount);
        var wallet = new Wallet(50);
        var hold = new CargoHold(10);
        Assert.IsTrue(MarketBoard.TryBuy(stock, wallet, hold));
        Assert.IsFalse(MarketBoard.TryBuy(stock, wallet, hold));
        Assert.AreEqual(45, wallet.Money);
        Assert.AreEqual(2, hold.UsedWeight);
    }
}
