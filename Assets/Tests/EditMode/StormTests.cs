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

    /// <summary>Kaya düşer düşmez fren yapan tren çarpıyor mu?</summary>
    static bool CrashesWhenBraking(RockFall rock, float start, float speed)
    {
        var motion = new TrainMotion(start) { MaxForward = speed };
        motion.DriveAt(speed, 0f);
        for (float t = 0f; t < 60f; t += Dt)
        {
            motion.Tick(1f, rock.State != RockState.Waiting, Dt);
            if (rock.Tick(Dt, motion.Distance, motion.Speed)) return true;
            if (rock.State == RockState.Blocking && motion.Speed == 0f) return false;
        }
        throw new Exception("Kaya düşmedi.");
    }

    [TestCase(14f, true)]
    [TestCase(7f, true)]
    [TestCase(3f, false)]
    public void Surprise_HitsFastTrain_SparesSlowTrain(float speed, bool crash)
    {
        Assert.AreEqual(crash, CrashesWhenBraking(new RockFall(100f, 35f, 8f), 50f, speed));
    }

    [Test]
    public void AfterRewind_TrainCanStop()
    {
        var rock = new RockFall(100f, 35f, 8f);
        Assert.IsTrue(CrashesWhenBraking(rock, 50f, 14f));
        float position = rock.Position;
        rock.Reveal();
        rock.Restore(RockState.Waiting, 0f);
        Assert.IsFalse(CrashesWhenBraking(rock, 20f, 14f));
        Assert.AreEqual(position, rock.Position);
        rock.RollAside();
        for (int i = 0; i < 100; i++) Assert.IsFalse(rock.Tick(Dt, position, 14f));
        Assert.AreEqual(RockState.Gone, rock.State);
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
