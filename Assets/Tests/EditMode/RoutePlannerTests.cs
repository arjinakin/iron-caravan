using System;
using System.Diagnostics;
using IronCaravan.Simulation;
using NUnit.Framework;

public class RoutePlannerTests
{
    // 0 Tuzkaya, 1 Kanyon, 2 Bozkır, 3 Manevra, 4 Pazar, 5 Maden
    static RoutePlanner DemoMap() => new RoutePlanner(6, new[]
    {
        new RouteLine(0, 1, 3, 4), new RouteLine(1, 2, 3, 4), new RouteLine(2, 3, 2, 3),
        new RouteLine(3, 4, 2, 3), new RouteLine(0, 5, 9, 14), new RouteLine(5, 4, 8, 12),
        new RouteLine(0, 2, 8, 12), new RouteLine(1, 5, 5, 9), new RouteLine(5, 3, 6, 10)
    });

    [Test]
    public void DemoMap_FewestStopsAndFastestDiffer()
    {
        RoutePlanner map = DemoMap();
        Route fewest = map.FindFewestStops(0, 4);
        CollectionAssert.AreEqual(new[] { 0, 5, 4 }, fewest.Stops);
        Assert.AreEqual(17f, fewest.Minutes);
        Route fastest = map.FindFastest(0, 4);
        CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4 }, fastest.Stops);
        Assert.AreEqual(10f, fastest.Minutes);
        Assert.AreEqual(14, fastest.Cost);
    }

    [Test]
    public void DemoMap_TopFive_StartsWithCanyonAndIsOrdered()
    {
        RoutePlanner map = DemoMap();
        Route[] top = map.FindMostProfitable(0, 4, 5);
        Route[] all = map.FindMostProfitable(0, 4, 1000);
        Assert.AreEqual(5, top.Length);
        Assert.Greater(all.Length, 5);
        CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4 }, top[0].Stops);
        for (int i = 0; i < 5; i++) Assert.AreEqual(all[i].Cost, top[i].Cost);
        for (int i = 1; i < all.Length; i++) Assert.LessOrEqual(all[i - 1].Cost, all[i].Cost);
    }

    // Haritada bu ikisinin ayrı düğmesi yok; en kârlı 5 içinde işaretlenirler.
    [Test]
    public void DemoMap_TopFive_ContainsFastestAndFewestStopsOnce()
    {
        RoutePlanner map = DemoMap();
        Route fewest = map.FindFewestStops(0, 4);
        Route fastest = map.FindFastest(0, 4);
        Route[] top = map.FindMostProfitable(0, 4, 5);
        Assert.AreEqual(1, Array.FindAll(top, r => r.SameStops(fewest)).Length);
        Assert.AreEqual(1, Array.FindAll(top, r => r.SameStops(fastest)).Length);
        Assert.IsFalse(fewest.SameStops(fastest));
        Assert.IsFalse(fewest.SameStops(null));
    }

    [Test]
    public void UnreachableStop_HasNoRoute()
    {
        var map = new RoutePlanner(3, new[] { new RouteLine(0, 1, 1, 1) });
        Assert.IsNull(map.FindFastest(0, 2));
        Assert.IsNull(map.FindFewestStops(0, 2));
        CollectionAssert.AreEqual(new[] { true, true, false }, map.FindReachable(0));
        Assert.IsEmpty(map.FindMostProfitable(0, 2, 5));
    }

    static RouteLine[] RandomLines(int stops, int count, int seed)
    {
        var random = new Random(seed);
        var lines = new RouteLine[count];
        for (int i = 0; i < count; i++)
        {
            int from = i < stops - 1 ? i + 1 : random.Next(stops);
            int to = i < stops - 1 ? random.Next(i + 1) : (from + 1 + random.Next(stops - 1)) % stops;
            lines[i] = new RouteLine(from, to, 1 + random.Next(20), 1);
        }
        return lines;
    }

    [Test]
    public void Fastest_MatchesBellmanFordOnRandomMaps()
    {
        for (int seed = 0; seed < 20; seed++)
        {
            RouteLine[] lines = RandomLines(30, 70, seed);
            var expected = new float[30];
            for (int i = 1; i < 30; i++) expected[i] = float.MaxValue;
            for (int round = 0; round < 30; round++)
                foreach (RouteLine line in lines)
                {
                    if (expected[line.From] + line.Minutes < expected[line.To]) expected[line.To] = expected[line.From] + line.Minutes;
                    if (expected[line.To] + line.Minutes < expected[line.From]) expected[line.From] = expected[line.To] + line.Minutes;
                }
            var map = new RoutePlanner(30, lines);
            for (int to = 0; to < 30; to++) Assert.AreEqual(expected[to], map.FindFastest(0, to).Minutes, 0.001f);
        }
    }

    [Test]
    public void Fastest_200Stops600Lines_UnderOneMillisecond()
    {
        var map = new RoutePlanner(200, RandomLines(200, 600, 1));
        for (int i = 0; i < 200; i++) map.ComputeFastest(0, i);
        var watch = Stopwatch.StartNew();
        for (int i = 0; i < 200; i++) map.ComputeFastest(0, i);
        watch.Stop();
        Assert.Less(watch.Elapsed.TotalMilliseconds / 200, 1.0);
    }
}
