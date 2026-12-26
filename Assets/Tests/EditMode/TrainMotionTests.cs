using IronCaravan.Simulation;
using NUnit.Framework;

public class TrainMotionTests
{
    static void Run(TrainMotion m, float throttle, bool brake, int ticks)
    {
        for (int i = 0; i < ticks; i++) m.Tick(throttle, brake, 0.02f);
    }

    [Test]
    public void SetLoad_HeavierTrain_AcceleratesSlower()
    {
        var light = new TrainMotion(0f);
        var heavy = new TrainMotion(0f);
        light.SetLoad(270f, 60f);
        heavy.SetLoad(270f, 120f);
        Run(light, 1f, false, 50);
        Run(heavy, 1f, false, 50);
        Assert.AreEqual(4.5f, light.Speed, 0.01f);
        Assert.AreEqual(2.25f, heavy.Speed, 0.01f);
    }

    [Test]
    public void Tick_Forward_StopsAtMaxSpeed()
    {
        var m = new TrainMotion(0f);
        Run(m, 1f, false, 1000);
        Assert.AreEqual(m.MaxForward, m.Speed);
    }

    [Test]
    public void Tick_Brake_StopsWithoutReversing()
    {
        var m = new TrainMotion(0f);
        Run(m, 1f, false, 200);
        Run(m, 0f, true, 500);
        Assert.AreEqual(0f, m.Speed);
    }

    [Test]
    public void Tick_Reverse_StopsAtMaxReverse()
    {
        var m = new TrainMotion(0f);
        Run(m, -1f, false, 1000);
        Assert.AreEqual(-m.MaxReverse, m.Speed);
    }

    [Test]
    public void OvalTrack_WrapsBackwardAndIsContinuous()
    {
        var track = new OvalTrack(30f, 15f);
        Assert.AreEqual(track.Length - 1f, track.Wrap(-1f), 0.001f);
        track.Sample(0f, out float px, out float pz);
        for (float s = 0.1f; s <= track.Length; s += 0.1f)
        {
            track.Sample(s, out float x, out float z);
            float dx = x - px, dz = z - pz;
            Assert.Less(dx * dx + dz * dz, 0.0121f);
            px = x; pz = z;
        }
    }
}
