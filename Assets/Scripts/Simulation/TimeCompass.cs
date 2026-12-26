using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    /// <summary>Bir anın geri sarılabilir hali.</summary>
    public readonly struct TimeSnapshot
    {
        public readonly float TrainDistance, RockAge;
        public readonly RockState Rock;

        public TimeSnapshot(float trainDistance, RockState rock, float rockAge)
        {
            TrainDistance = trainDistance;
            Rock = rock;
            RockAge = rockAge;
        }
    }

    /// <summary>
    /// Zaman Pusulası: son 10 saniyeyi halka tamponda tutar ve geri sarar.
    /// Saniyede 50 kayıt; kayıt başına O(1), kurulduktan sonra bellek ayırmaz.
    /// </summary>
    public sealed class TimeCompass
    {
        public const int RecordsPerSecond = 50;
        public const int Seconds = 10;

        readonly RingBuffer<TimeSnapshot> records = new RingBuffer<TimeSnapshot>(RecordsPerSecond * Seconds);
        float recordDebt, rewindDebt; // henüz kayda dönüşmemiş süre, kayıt cinsinden

        public int Count => records.Count;
        public bool IsEmpty => records.Count == 0;

        public void Record(float deltaTime, TimeSnapshot now)
        {
            rewindDebt = 0f;
            for (recordDebt += deltaTime * RecordsPerSecond; recordDebt >= 1f; recordDebt--) records.Push(now);
        }

        /// <summary>Verilen süre kadar geriye gider. Yeni bir an çıktıysa true döner.</summary>
        public bool Rewind(float seconds, out TimeSnapshot moment)
        {
            recordDebt = 0f;
            moment = default;
            bool found = false;
            for (rewindDebt += seconds * RecordsPerSecond; rewindDebt >= 1f && !IsEmpty; rewindDebt--)
            {
                moment = records.PopNewest();
                found = true;
            }
            return found;
        }

        public void Clear()
        {
            records.Clear();
            recordDebt = rewindDebt = 0f;
        }
    }
}
