using IronCaravan.Simulation;
using UnityEngine;

/// <summary>Trenden kopan vagonlar: sarsılıp geri kalır, yavaşlar ve yolda durur.</summary>
public sealed class LooseWagons
{
    const float Recoil = 6f, Drag = 8f;

    readonly PrototypeTrain train;
    readonly Transform[] cars;
    readonly float[] behindFirst; // ilk kopan vagona göre uzaklık
    readonly float firstLength;
    readonly TrainMotion motion;

    public TrainChain Chain { get; }
    public bool Stopped => motion.Speed == 0f;

    /// <summary>Tren buraya kadar geri gelirse vagonlara dokunur.</summary>
    public float ContactDistance => motion.Distance + train.NextWagonOffset(firstLength);

    /// <param name="cars">Kopan zincirle aynı sırada; hepsi hâlâ trene bağlı olmalı</param>
    public LooseWagons(PrototypeTrain train, TrainChain chain, Transform[] cars)
    {
        this.train = train;
        this.cars = cars;
        Chain = chain;
        firstLength = chain.First.Length;
        float firstOffset = train.OffsetOf(cars[0]);
        behindFirst = new float[cars.Length];
        for (int i = 0; i < cars.Length; i++) behindFirst[i] = train.OffsetOf(cars[i]) - firstOffset;

        motion = new TrainMotion(train.Distance - firstOffset) { Friction = Drag };
        motion.DriveAt(train.Speed - Recoil, 0f);
        train.DetachFrom(cars[0]);
    }

    public void Tick(float deltaTime)
    {
        motion.Tick(0f, false, deltaTime);
        for (int i = 0; i < cars.Length; i++) train.ParkOnTrack(cars[i], motion.Distance - behindFirst[i]);
    }

    /// <summary>Vagonları yeniden trenin arkasına dizer.</summary>
    public void AttachTo(TrainChain target)
    {
        int i = 0;
        for (WagonNode node = Chain.First; node != null; node = node.Next) train.AppendWagon(cars[i++], node.Length);
        target.Concat(Chain);
    }
}
