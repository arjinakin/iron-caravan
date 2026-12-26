using IronCaravan.Simulation;
using NUnit.Framework;

public class JourneyTests
{
    [TestCase(1f / 60f)]
    [TestCase(1f / 20f)]
    [TestCase(0.5f)]
    public void Approach_StopsExactlyAtStation(float deltaTime)
    {
        var approach = new StationApproach(70f, 10f, 2f);
        var motion = new TrainMotion(0f);
        float previous = float.MaxValue;
        int steps = 0;
        while (!approach.Finished && steps++ < 10000)
        {
            float speed = approach.Step(deltaTime);
            Assert.LessOrEqual(speed, previous + 0.001f);
            previous = speed;
            motion.DriveAt(speed, deltaTime);
        }
        Assert.IsTrue(approach.Finished);
        Assert.AreEqual(70f, motion.Distance, 0.01f);
        Assert.AreEqual(0f, approach.Step(deltaTime));
    }
}
