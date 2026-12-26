using System;
using IronCaravan.Simulation;
using NUnit.Framework;

public class TrainChainTests
{
    TrainChain chain;
    WagonNode a, b, c;

    [SetUp]
    public void SetUp()
    {
        chain = new TrainChain();
        a = new WagonNode("a", 10f, 5f);
        b = new WagonNode("b", 20f, 5f);
        c = new WagonNode("c", 30f, 5f);
    }

    // Zinciri iki yönde de dolaşır; kopuk Previous bağlarını da yakalar.
    void AssertOrder(params WagonNode[] expected)
    {
        Assert.AreEqual(expected.Length, chain.Count);
        WagonNode node = chain.First;
        foreach (WagonNode e in expected) { Assert.AreSame(e, node); node = node.Next; }
        Assert.IsNull(node);
        node = chain.Last;
        for (int i = expected.Length - 1; i >= 0; i--) { Assert.AreSame(expected[i], node); node = node.Previous; }
        Assert.IsNull(node);
    }

    [Test]
    public void AddLast_KeepsOrder()
    {
        chain.AddLast(a); chain.AddLast(b); chain.AddLast(c);
        AssertOrder(a, b, c);
    }

    [Test]
    public void InsertAfter_PutsWagonInMiddle()
    {
        chain.AddLast(a); chain.AddLast(c);
        chain.InsertAfter(a, b);
        AssertOrder(a, b, c);
    }

    [Test]
    public void InsertAfter_LastWagon_UpdatesLast()
    {
        chain.AddLast(a);
        chain.InsertAfter(a, b);
        AssertOrder(a, b);
    }

    [Test]
    public void InsertAfter_Null_PutsWagonAtFront()
    {
        chain.AddLast(a);
        chain.InsertAfter(null, b);
        AssertOrder(b, a);
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    public void Remove_ReconnectsNeighbours(int index)
    {
        var all = new[] { a, b, c };
        foreach (var n in all) chain.AddLast(n);
        chain.Remove(all[index]);
        AssertOrder(Array.FindAll(all, n => n != all[index]));
        Assert.IsFalse(all[index].IsAttached);
    }

    [Test]
    public void Remove_OnlyWagon_EmptiesChain()
    {
        chain.AddLast(a);
        chain.Remove(a);
        AssertOrder();
    }

    [Test]
    public void TotalWeight_FollowsAddAndRemove()
    {
        chain.AddLast(a); chain.InsertAfter(a, b);
        Assert.AreEqual(30f, chain.TotalWeight);
        chain.Remove(a);
        Assert.AreEqual(20f, chain.TotalWeight);
    }

    [Test]
    public void AddLast_AlreadyAttachedWagon_Throws()
    {
        chain.AddLast(a);
        Assert.Throws<InvalidOperationException>(() => chain.AddLast(a));
        AssertOrder(a);
    }

    [Test]
    public void Remove_WagonOfAnotherTrain_Throws()
    {
        new TrainChain().AddLast(a);
        Assert.Throws<InvalidOperationException>(() => chain.Remove(a));
    }

    [Test]
    public void MoveForward_SwapsWithPrevious()
    {
        chain.AddLast(a); chain.AddLast(b); chain.AddLast(c);
        Assert.IsTrue(chain.MoveForward(c));
        AssertOrder(a, c, b);
        Assert.IsTrue(chain.MoveForward(c));
        AssertOrder(c, a, b);
    }

    [Test]
    public void MoveForward_FirstWagon_DoesNothing()
    {
        chain.AddLast(a); chain.AddLast(b);
        Assert.IsFalse(chain.MoveForward(a));
        AssertOrder(a, b);
    }
}
