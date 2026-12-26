using System;

namespace IronCaravan.Simulation
{
    /// <summary>Oyuncunun parası (dolar).</summary>
    public sealed class Wallet
    {
        public int Money { get; private set; }

        public Wallet(int money) { Money = money; }

        public bool CanAfford(int amount) => Money >= amount;

        public void Earn(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            Money += amount;
        }

        /// <summary>Para yetiyorsa harcar; yetmiyorsa hiçbir şey değiştirmez ve false döner.</summary>
        public bool TrySpend(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (!CanAfford(amount)) return false;
            Money -= amount;
            return true;
        }
    }
}
