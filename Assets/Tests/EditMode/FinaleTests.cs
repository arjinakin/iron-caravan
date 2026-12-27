using System;
using IronCaravan.Simulation;
using NUnit.Framework;

public class FinaleTests
{
    static readonly Comparison<int> Up = (a, b) => a.CompareTo(b);

    static int[] Create(string kind, int count)
    {
        var random = new Random(count);
        var items = new int[count];
        for (int i = 0; i < count; i++)
            items[i] = kind == "sıralı" ? i : kind == "ters" ? count - i : kind == "eşit" ? 7 : kind == "az çeşit" ? random.Next(5) : random.Next();
        return items;
    }

    [Test]
    public void HybridQuickSort_MatchesMergeSort(
        [Values("rastgele", "sıralı", "ters", "eşit", "az çeşit")] string kind,
        [Values(0, 1, 2, 16, 17, 18, 1000, 20000)] int count)
    {
        int[] items = Create(kind, count), expected = (int[])items.Clone();
        MarketBoard.HybridQuickSort(items, Up);
        MarketBoard.MergeSort(expected, Up);
        CollectionAssert.AreEqual(expected, items);
    }

    [TestCase("rastgele")] [TestCase("sıralı")] [TestCase("ters")] [TestCase("eşit")]
    public void HybridQuickSort_StaysNearNLogN(string kind)
    {
        int[] items = Create(kind, 20000);
        long steps = 0;
        MarketBoard.HybridQuickSort(items, (a, b) => { steps++; return a.CompareTo(b); });
        Assert.Less(steps, 20000 * 15 * 3); // n · log2(n) · 3; O(n²) olsaydı 200 milyon
    }

    static Leaderboard Board(int money, int drivers = 10000) =>
        new Leaderboard(new[] { "Ali", "Ece" }, drivers, 40, 420, 1882, "Nevra", money);

    [TestCase(354)] [TestCase(210)] [TestCase(-20)] [TestCase(421)]
    public void Leaderboard_IsSortedAndFindsThePlayer(int money)
    {
        Leaderboard board = Board(money);
        Assert.AreEqual(10001, board.Count);
        int richer = 0;
        for (int i = 0; i < board.Count; i++)
        {
            if (i > 0) Assert.GreaterOrEqual(board[i - 1].Money, board[i].Money);
            if (board[i].Money > money) richer++;
        }
        // Eşit kazançta oyuncu öndedir.
        Assert.AreEqual(richer + 1, board.PlayerRank);
        Assert.AreEqual("Nevra", board.Player.Name);
        Assert.AreEqual(money, board.Player.Money);
    }

    [Test]
    public void Leaderboard_BestAndWorstRank()
    {
        Assert.AreEqual(1, Board(421).PlayerRank);
        Assert.AreEqual(10001, Board(39).PlayerRank);
        Assert.AreEqual(1, Board(0, 0).PlayerRank);
    }

    [Test]
    public void Leaderboard_SameSeedGivesSameDrivers()
    {
        Leaderboard a = Board(100), b = Board(100);
        for (int i = 0; i < a.Count; i++) Assert.AreEqual(a[i].Id, b[i].Id);
    }

    [TestCase(354, 3)] [TestCase(300, 3)] [TestCase(299, 2)] [TestCase(200, 2)] [TestCase(199, 1)] [TestCase(0, 1)]
    public void Stars_FollowMoney(int money, int stars) => Assert.AreEqual(stars, StarRating.FromMoney(money, 200, 300));

    [Test]
    public void Journey_SplitsEarnings_LikeDesignDocument()
    {
        var state = new JourneyState(new Wallet(6), new TrainChain(), 40, 4);
        state.Wallet.Earn(150);
        state.Fares += 150;
        state.Wallet.TrySpend(144);
        state.Wallet.Earn(60);
        state.CanyonReward += 60;
        state.Wallet.Earn(288);
        Assert.AreEqual(354, state.Earned);
        Assert.AreEqual(144, state.GoodsProfit);
    }
}
