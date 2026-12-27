using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    /// <summary>Sahneden sahneye taşınan sefer bilgisi.</summary>
    public sealed class JourneyState
    {
        public readonly Wallet Wallet;
        public readonly TrainChain Chain;
        /// <summary>Takılı vagonların toplam yük kapasitesi, geliştirmeler dahil.</summary>
        public readonly int Capacity;
        /// <summary>Yolcu vagonundaki koltuk sayısı, geliştirmeler dahil.</summary>
        public readonly int Seats;
        /// <summary>İstasyonda yüklenen mallar.</summary>
        public readonly CargoHold Cargo;
        /// <summary>Binen yolcular; ilk binen ilk iner.</summary>
        public readonly RingQueue<Passenger> Passengers = new RingQueue<Passenger>();

        public JourneyState(Wallet wallet, TrainChain chain, int capacity, int seats)
        {
            Wallet = wallet;
            Chain = chain;
            Capacity = capacity;
            Seats = seats;
            Cargo = new CargoHold(capacity);
        }
    }
}
