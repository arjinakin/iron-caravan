namespace IronCaravan.Simulation
{
    /// <summary>Bir vagonun geliştirme seviyesi. Her seviyede kapasite ve sonraki fiyat artar.</summary>
    public sealed class WagonUpgrade
    {
        readonly int baseCapacity, capacityStep, baseCost, costStep;

        public int Level { get; private set; }
        public int Capacity => baseCapacity + Level * capacityStep;
        public int NextCost => baseCost + Level * costStep;

        public WagonUpgrade(int baseCapacity, int capacityStep, int baseCost, int costStep)
        {
            this.baseCapacity = baseCapacity;
            this.capacityStep = capacityStep;
            this.baseCost = baseCost;
            this.costStep = costStep;
        }

        /// <summary>Para yetiyorsa bir seviye geliştirir.</summary>
        public bool TryUpgrade(Wallet wallet)
        {
            if (!wallet.TrySpend(NextCost)) return false;
            Level++;
            return true;
        }
    }
}
