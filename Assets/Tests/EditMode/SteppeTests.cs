using System;
using IronCaravan.Collections;
using IronCaravan.Simulation;
using NUnit.Framework;

public class SteppeTests
{
    const float Dt = 0.02f;

    // Mantığı zorlayan kalabalık saldırı; oyundaki saldırı 3 kişiliktir.
    static RaidSettings CrowdedRaid => new RaidSettings
    {
        count = 8, groupSize = 4, spacing = 0.2f, groupPause = 8f,
        startGap = 45f, speed = 17f, cutTime = 1f, fleeDuration = 3f
    };

    static TrainChain Chain(params WagonNode[] nodes)
    {
        var chain = new TrainChain();
        foreach (WagonNode node in nodes) chain.AddLast(node);
        return chain;
    }

    static WagonNode Node(string id, float weight) => new WagonNode(id, weight, 5f);

    static void AssertChain(TrainChain chain, float weight, params WagonNode[] expected)
    {
        Assert.AreEqual(expected.Length, chain.Count);
        Assert.AreEqual(weight, chain.TotalWeight, 0.001f);
        WagonNode node = chain.First;
        foreach (WagonNode e in expected) { Assert.AreSame(e, node); node = node.Next; }
        Assert.IsNull(node);
        node = chain.Last;
        for (int i = expected.Length - 1; i >= 0; i--) { Assert.AreSame(expected[i], node); node = node.Previous; }
        Assert.IsNull(node);
    }

    [Test]
    public void SplitAfter_ThenConcat_RestoresTrain()
    {
        WagonNode a = Node("a", 10f), b = Node("b", 20f), c = Node("c", 30f);
        TrainChain chain = Chain(a, b, c);
        TrainChain rest = chain.SplitAfter(a);
        AssertChain(chain, 10f, a);
        AssertChain(rest, 50f, b, c);
        chain.Concat(rest);
        AssertChain(chain, 60f, a, b, c);
        AssertChain(rest, 0f);
        chain.Remove(b); // sahiplik de geri gelmiş olmalı
        AssertChain(chain, 40f, a, c);
    }

    [Test]
    public void SplitAfter_Ends()
    {
        WagonNode a = Node("a", 10f), b = Node("b", 20f);
        TrainChain chain = Chain(a, b);
        AssertChain(chain.SplitAfter(b), 0f);
        AssertChain(chain, 30f, a, b);
        TrainChain all = chain.SplitAfter(null);
        AssertChain(chain, 0f);
        AssertChain(all, 30f, a, b);
        chain.Concat(all);
        AssertChain(chain, 30f, a, b);
    }

    [Test]
    public void SplitAndConcat_RejectWrongInput()
    {
        TrainChain chain = Chain(Node("a", 10f));
        Assert.Throws<InvalidOperationException>(() => chain.SplitAfter(Node("x", 1f)));
        Assert.Throws<InvalidOperationException>(() => chain.Concat(chain));
        Assert.Throws<ArgumentNullException>(() => chain.Concat(null));
    }

    [Test]
    public void ObjectPool_ReusesReleasedItems()
    {
        var pool = new ObjectPool<object>(() => new object(), 2);
        object first = pool.Get();
        pool.Release(first);
        Assert.AreSame(first, pool.Get());
        pool.Get();
        Assert.AreEqual(2, pool.CreatedCount);
        pool.Get();
        Assert.AreEqual(3, pool.CreatedCount);
    }

    [Test]
    public void Raid_ArrivesInOrder_AndGroupsWait()
    {
        var raid = new BanditRaid(CrowdedRaid);
        raid.Tick(Dt, 0f, 10f, true);
        Assert.AreEqual(BanditState.Riding, raid[0].State);
        Assert.AreEqual(BanditState.Waiting, raid[1].State);
        for (float t = 0f; t < 1f; t += Dt) raid.Tick(Dt, 0f, 1000f, true);
        Assert.AreEqual(BanditState.Riding, raid[3].State);
        Assert.AreEqual(BanditState.Waiting, raid[4].State);
        Assert.Greater(raid[0].Position, raid[1].Position);
    }

    [Test]
    public void Raid_WithoutTurret_CutsOnce_ThenFlees()
    {
        RaidSettings settings = CrowdedRaid;
        settings.count = settings.groupSize = 3;
        var raid = new BanditRaid(settings);
        int cuts = 0;
        bool connected = true;
        for (float t = 0f; t < 20f; t += Dt)
            if (raid.Tick(Dt, 0f, 12f, connected)) { cuts++; connected = false; }
        Assert.AreEqual(1, cuts);
        Assert.IsTrue(raid.IsOver);
        for (int i = 0; i < raid.Count; i++) Assert.AreEqual(BanditState.Gone, raid[i].State);
    }

    [Test]
    public void Raid_NoNewBandits_WhileWagonsAreLoose()
    {
        var raid = new BanditRaid(CrowdedRaid);
        for (float t = 0f; t < 30f; t += Dt) raid.Tick(Dt, 0f, 12f, false);
        Assert.AreEqual(BanditState.Waiting, raid[0].State);
        Assert.IsFalse(raid.IsOver);
    }

    [Test]
    public void Turret_ShootsFirstSeenFirst_AndReloads()
    {
        var raid = new BanditRaid(CrowdedRaid);
        var turret = new TurretLogic(1000f, 1.5f, 0.3f);
        float lastShot = -10f;
        int expected = 0;
        for (float t = 0f; t < 6f; t += Dt)
        {
            raid.Tick(Dt, 0f, 1000f, true);
            Bandit hit = turret.Tick(Dt, 0f, raid);
            if (hit == null) continue;
            Assert.AreEqual(expected++, hit.Index);
            Assert.GreaterOrEqual(t - lastShot, 1.5f - Dt);
            lastShot = t;
        }
        Assert.AreEqual(4, expected);
    }

    [Test]
    public void Turret_SkipsDeadTarget_AndIgnoresFarOnes()
    {
        var raid = new BanditRaid(CrowdedRaid);
        for (float t = 0f; t < 0.5f; t += Dt) raid.Tick(Dt, 0f, 1000f, true);
        Assert.IsNull(new TurretLogic(5f, 1f, 0f).Tick(Dt, 500f, raid));

        var turret = new TurretLogic(1000f, 0f, 0.1f);
        Assert.IsNull(turret.Tick(Dt, 0f, raid));
        raid[0].Kill();
        Bandit hit = null;
        for (int i = 0; i < 20 && hit == null; i++) hit = turret.Tick(Dt, 0f, raid);
        Assert.AreSame(raid[1], hit);
    }

    // Trenin ölçüleri: bağlantı 13 m, taret 27 m, arka uç 29,5 m geride.
    static int SimulateCuts(RaidSettings settings, float trainSpeed)
    {
        var raid = new BanditRaid(settings);
        var turret = new TurretLogic(25f, 1.5f, 0.3f);
        float train = 0f;
        int cuts = 0;
        for (float t = 0f; t < 90f && !raid.IsOver; t += Dt)
        {
            train += trainSpeed * Dt;
            if (raid.Tick(Dt, train - 29.5f, train - 13f, true)) cuts++;
            turret.Tick(Dt, train - 27f, raid);
        }
        Assert.IsTrue(raid.IsOver);
        return cuts;
    }

    // Data/Bozkir.asset içindeki ikinci saldırıyla aynı ayarlar: üç haydut da vurulur.
    [TestCase(0f)]
    [TestCase(7f)]
    [TestCase(14f)]
    public void GameRaid_IsAlwaysStoppedByTurret(float trainSpeed)
    {
        RaidSettings settings = CrowdedRaid;
        settings.count = settings.groupSize = 3;
        settings.spacing = 0.5f;
        Assert.AreEqual(0, SimulateCuts(settings, trainSpeed));
    }

    [Test]
    public void FastTrain_IsProtected_StandingTrain_IsNot()
    {
        Assert.AreEqual(0, SimulateCuts(CrowdedRaid, 13f));
        Assert.Greater(SimulateCuts(CrowdedRaid, 0f), 0);
    }
}
