using System;
using IronCaravan.Collections;
using IronCaravan.Simulation;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

public class StormTests
{
    const float Dt = 0.02f;

    [Test]
    public void RingBuffer_WhenFull_DropsOldest()
    {
        var buffer = new RingBuffer<int>(3);
        for (int i = 1; i <= 5; i++) buffer.Push(i);
        Assert.AreEqual(3, buffer.Count);
        Assert.AreEqual(5, buffer.PopNewest());
        buffer.Push(6);
        Assert.AreEqual(6, buffer.PopNewest());
        Assert.AreEqual(4, buffer.PopNewest());
        Assert.AreEqual(3, buffer.PopNewest());
        Assert.Throws<InvalidOperationException>(() => buffer.PopNewest());
    }

    [Test]
    public void Compass_KeepsLastTenSeconds()
    {
        var compass = new TimeCompass();
        for (int i = 0; i < 700; i++) compass.Record(1f / 50f + 1e-6f, new TimeSnapshot(i, RockState.Waiting, 0f));
        Assert.AreEqual(500, compass.Count);
        TimeSnapshot oldest = default;
        while (compass.Rewind(0.1f, out TimeSnapshot moment)) oldest = moment;
        Assert.IsTrue(compass.IsEmpty);
        Assert.AreEqual(200f, oldest.TrainDistance, 1f);
    }

    [Test]
    public void Compass_RewindsSameDuration_AtAnyFrameRate()
    {
        foreach (float frame in new[] { 1f / 30f, 1f / 60f, 1f / 144f })
        {
            var compass = new TimeCompass();
            float distance = 0f;
            for (float t = 0f; t < 6f; t += frame) compass.Record(frame, new TimeSnapshot(distance += 10f * frame, RockState.Waiting, 0f));
            float back = 0f;
            for (float t = 0f; t < 2f; t += frame)
                if (compass.Rewind(frame, out TimeSnapshot moment)) back = moment.TrainDistance;
            Assert.AreEqual(distance - 20f, back, 1f, "kare süresi " + frame);
        }
    }

    [Test]
    public void Compass_StaysUnder4MB_AndRecordsWithoutGarbage()
    {
        long before = GC.GetTotalMemory(true);
        var compass = new TimeCompass();
        Assert.Less(GC.GetTotalMemory(true) - before, 4 * 1024 * 1024);

        compass.Record(1f, default);
        Assert.That(() =>
        {
            for (int i = 0; i < 1000; i++) compass.Record(Dt, new TimeSnapshot(i, RockState.Waiting, 0f));
            for (int i = 0; i < 100; i++) compass.Rewind(Dt, out _);
        }, Is.Not.AllocatingGCMemory());
        GC.KeepAlive(compass);
    }

    [Test]
    public void Scheduler_GivesEventsInTimeOrder()
    {
        var events = new EventScheduler<string>(1);
        events.Schedule(3f, "c");
        events.Schedule(1f, "a");
        events.Schedule(1f, "b");
        Assert.IsFalse(events.TryTake(out _));
        events.Advance(1f);
        Assert.IsTrue(events.TryTake(out string first));
        Assert.IsTrue(events.TryTake(out string second));
        Assert.AreEqual("ab", first + second);
        Assert.IsFalse(events.TryTake(out _));
        events.Schedule(1f, "d"); // şimdiden 1 saniye sonra, yani c'den önce
        events.Advance(5f);
        events.TryTake(out first);
        events.TryTake(out second);
        Assert.AreEqual("dc", first + second);
        events.Schedule(0f, "e");
        events.Clear();
        Assert.IsFalse(events.TryTake(out _));
    }

    [Test]
    public void Storm_ChangesFastestRoute()
    {
        var lines = new[] { new RouteLine(0, 1, 4f, 0), new RouteLine(0, 2, 3f, 0), new RouteLine(2, 1, 4f, 0) };
        var planner = new RoutePlanner(3, lines);
        CollectionAssert.AreEqual(new[] { 0, 1 }, planner.FindFastest(0, 1).Stops);
        planner.SetMinutes(0, 12f);
        Route detour = planner.FindFastest(0, 1);
        CollectionAssert.AreEqual(new[] { 0, 2, 1 }, detour.Stops);
        Assert.AreEqual(7f, detour.Minutes);
        Assert.AreEqual(4f, lines[0].Minutes, "çağıranın dizisi değişmemeli");
        Assert.Throws<ArgumentOutOfRangeException>(() => planner.SetMinutes(0, -1f));
    }

    /// <summary>Kaya yuvarlanmaya başladıktan "reaction" saniye sonra fren yapan tren çarpıyor mu?</summary>
    static bool Crashes(RockFall rock, float start, float speed, float reaction, out float gap)
    {
        var motion = new TrainMotion(start) { MaxForward = speed };
        motion.DriveAt(speed, 0f);
        float seen = 0f;
        for (float t = 0f; t < 60f; t += Dt)
        {
            motion.Tick(1f, seen > reaction, Dt);
            bool crashed = rock.Tick(Dt, motion.Distance, motion.Speed);
            gap = rock.GapTo(motion.Distance);
            if (crashed) return true;
            if (rock.State != RockState.Waiting) seen += Dt;
            if (rock.State == RockState.Blocking && motion.Speed == 0f) return false;
        }
        throw new Exception("Kaya yuvarlanmadı.");
    }

    [TestCase(14f, 1.2f, true)]
    [TestCase(14f, 0.3f, false)]
    [TestCase(7f, 1.6f, true)]
    [TestCase(3f, 1.6f, false)]
    [TestCase(3f, 2.1f, false)] // kaya raya vardıktan yarım saniye sonra fren
    public void Surprise_HitsFastTrain_SparesSlowOrQuickPlayer(float speed, float reaction, bool crash)
    {
        Assert.AreEqual(crash, Crashes(new RockFall(150f, 45f, 8f), 50f, speed, reaction, out _));
    }

    [TestCase(14f)]
    [TestCase(7f)]
    public void Rock_ReachesRail_JustBeforeTrain(float speed)
    {
        var rock = new RockFall(150f, 45f, 8f);
        float nose = 50f;
        while (rock.State != RockState.Blocking) rock.Tick(Dt, nose += speed * Dt, speed);
        Assert.That(rock.GapTo(nose), NUnit.Framework.Is.InRange(0f, 4f));
    }

    [Test]
    public void AfterRewind_TrainStopsBeforeMarker()
    {
        var rock = new RockFall(150f, 45f, 8f);
        Assert.IsTrue(Crashes(rock, 50f, 14f, 1.2f, out _));
        rock.Reveal();
        rock.Restore(RockState.Waiting, 0f);
        Assert.IsFalse(Crashes(rock, 50f, 14f, 1f, out float gap));
        Assert.Greater(gap, 6f);
        rock.RollAside();
        for (int i = 0; i < 100; i++) Assert.IsFalse(rock.Tick(Dt, 150f, 14f));
        Assert.AreEqual(RockState.Gone, rock.State);
    }

    [Test]
    public void Rock_SpeedsUpOnSlope_ThenSlowsToStop()
    {
        var rock = new RockFall(0f, 45f, 8f);
        Assert.AreEqual(0f, rock.Travel);
        float previous = 0f, first = 0f, fastest = 0f, last = 0f;
        for (int i = 0; i <= 100; i++)
        {
            rock.Restore(RockState.Coming, RockFall.TravelTime * i / 100f);
            float step = rock.Travel - previous;
            previous = rock.Travel;
            Assert.GreaterOrEqual(step, 0f);
            if (i == 1) first = step;
            fastest = Math.Max(fastest, step);
            last = step;
        }
        Assert.AreEqual(1f, previous, 0.0001f);
        Assert.Less(first, fastest * 0.1f);
        Assert.Less(last, fastest * 0.1f);
    }

    [Test]
    public void Approach_KeepsSpeedOfMovingTrain()
    {
        var approach = new StationApproach(45f, 14f, 3f, 3f, 14f);
        Assert.AreEqual(14f, approach.Step(Dt), 0.1f);
        for (int i = 0; i < 2000 && !approach.Finished; i++) approach.Step(Dt);
        Assert.IsTrue(approach.Finished);
    }
}
