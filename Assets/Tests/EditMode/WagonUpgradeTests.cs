using System;
using IronCaravan.Simulation;
using NUnit.Framework;

public class WagonUpgradeTests
{
    [Test]
    public void TrySpend_ExactMoney_LeavesZero()
    {
        var wallet = new Wallet(100);
        Assert.IsTrue(wallet.TrySpend(100));
        Assert.AreEqual(0, wallet.Money);
    }

    [Test]
    public void TrySpend_NotEnoughMoney_ChangesNothing()
    {
        var wallet = new Wallet(99);
        Assert.IsFalse(wallet.TrySpend(100));
        Assert.AreEqual(99, wallet.Money);
    }

    [TestCase(100, 99, true)]
    [TestCase(100, 100, true)]
    [TestCase(100, 101, false)]
    public void CanAfford_ComparesMoneyWithPrice(int money, int price, bool expected)
    {
        Assert.AreEqual(expected, new Wallet(money).CanAfford(price));
    }

    [Test]
    public void Earn_AddsMoney_AndRejectsNegative()
    {
        var wallet = new Wallet(0);
        wallet.Earn(25);
        Assert.AreEqual(25, wallet.Money);
        Assert.Throws<ArgumentOutOfRangeException>(() => wallet.Earn(-1));
    }

    [Test]
    public void TrySpend_NegativeAmount_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Wallet(10).TrySpend(-5));
    }

    [Test]
    public void TryUpgrade_IncreasesCapacityAndNextCost()
    {
        var wallet = new Wallet(1000);
        var upgrade = new WagonUpgrade(20, 5, 100, 50);
        Assert.AreEqual(20, upgrade.Capacity);
        Assert.AreEqual(100, upgrade.NextCost);

        Assert.IsTrue(upgrade.TryUpgrade(wallet));
        Assert.IsTrue(upgrade.TryUpgrade(wallet));

        Assert.AreEqual(2, upgrade.Level);
        Assert.AreEqual(30, upgrade.Capacity);
        Assert.AreEqual(200, upgrade.NextCost);
        Assert.AreEqual(1000 - 100 - 150, wallet.Money);
    }

    [Test]
    public void TryUpgrade_NotEnoughMoney_ChangesNothing()
    {
        var wallet = new Wallet(99);
        var upgrade = new WagonUpgrade(20, 5, 100, 50);
        Assert.IsFalse(upgrade.TryUpgrade(wallet));
        Assert.AreEqual(20, upgrade.Capacity);
        Assert.AreEqual(100, upgrade.NextCost);
        Assert.AreEqual(99, wallet.Money);
    }
}
