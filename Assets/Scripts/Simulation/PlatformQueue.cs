using System;
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    public enum PassengerState { Waiting, Boarded, Left }

    /// <summary>Perondaki yolcu.</summary>
    public sealed class Passenger
    {
        public readonly string Name;
        public readonly int Fare;
        public readonly float Patience;
        public readonly bool IsVip;

        /// <summary>Kalan sabır, saniye. Özel yolcunun sabrı azalmaz.</summary>
        public float Remaining { get; internal set; }
        public PassengerState State { get; internal set; }

        public Passenger(string name, int fare, float patience, bool isVip = false)
        {
            Name = name;
            Fare = fare;
            Patience = patience;
            IsVip = isVip;
            Remaining = patience;
        }
    }

    /// <summary>
    /// Peron sırası. Normal yolcular kuyrukta bekler; özel yolcular öncelikli kuyruktan önce biner.
    /// Sabrı biten yolcu yalnızca işaretlenir, BoardNext onu atlar (amortize O(1)).
    /// </summary>
    public sealed class PlatformQueue
    {
        readonly RingQueue<Passenger> line = new RingQueue<Passenger>();
        readonly MinHeap<Passenger> vips = new MinHeap<Passenger>();

        public int WaitingCount { get; private set; }

        public void Arrive(Passenger passenger)
        {
            if (passenger == null) throw new ArgumentNullException(nameof(passenger));
            // Ücreti yüksek olan özel yolcu önce biner.
            if (passenger.IsVip) vips.Push(passenger, -passenger.Fare);
            else line.Enqueue(passenger);
            WaitingCount++;
        }

        /// <summary>Sabırları azaltır; birinin sabrı bittiyse true döner. O(n).</summary>
        public bool Tick(float deltaTime)
        {
            bool someoneLeft = false;
            for (int i = 0; i < line.Count; i++)
            {
                Passenger passenger = line[i];
                if (passenger.State != PassengerState.Waiting) continue;
                passenger.Remaining = Math.Max(0f, passenger.Remaining - deltaTime);
                if (passenger.Remaining > 0f) continue;
                passenger.State = PassengerState.Left;
                WaitingCount--;
                someoneLeft = true;
            }
            return someoneLeft;
        }

        /// <summary>Sıradaki yolcuyu bindirir; bekleyen yoksa null döner.</summary>
        public Passenger BoardNext()
        {
            if (vips.Count > 0) return Board(vips.Pop());
            while (line.Count > 0)
            {
                Passenger next = line.Dequeue();
                if (next.State == PassengerState.Waiting) return Board(next);
            }
            return null;
        }

        Passenger Board(Passenger passenger)
        {
            passenger.State = PassengerState.Boarded;
            WaitingCount--;
            return passenger;
        }
    }
}
