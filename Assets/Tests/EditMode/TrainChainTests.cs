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

    [Test]
    public void Reverse_TurnsOrderAround()
    {
        chain.Reverse();
        AssertOrder();
        chain.AddLast(a);
        chain.Reverse();
        AssertOrder(a);
        chain.AddLast(b);
        chain.Reverse();
        AssertOrder(b, a);
        chain.AddLast(c);
        chain.Reverse();
        AssertOrder(c, a, b);
        chain.Reverse();
        AssertOrder(b, a, c);
        Assert.AreEqual(60f, chain.TotalWeight);
        chain.Remove(a); // bağlar sağlam: ortadaki çıkarılabiliyor
        AssertOrder(b, c);
    }

    [Test]
    public void SortByWeight_HeavyFirst()
    {
        chain.SortByWeight();
        AssertOrder();
        chain.AddLast(b); chain.AddLast(a); chain.AddLast(c);
        Assert.IsFalse(chain.IsSortedByWeight(chain.First));
        Assert.IsFalse(chain.IsSortedByWeight(a));
        Assert.IsTrue(chain.IsSortedByWeight(c));
        chain.SortByWeight();
        AssertOrder(c, b, a);
        Assert.IsTrue(chain.IsSortedByWeight(chain.First));
        Assert.AreEqual(60f, chain.TotalWeight);
    }

    [TestCase(2)]
    [TestCase(7)]
    [TestCase(64)]
    [TestCase(1000)]
    public void SortByWeight_RandomTrain_IsStable_AndKeepsNodes(int count)
    {
        var random = new Random(count);
        var place = new System.Collections.Generic.Dictionary<WagonNode, int>();
        for (int i = 0; i < count; i++)
        {
            var node = new WagonNode("v" + i, random.Next(1, 20), 5f); // çok sayıda eşit ağırlık
            place[node] = i;
            chain.AddLast(node);
        }
        chain.SortByWeight();

        Assert.AreEqual(count, chain.Count);
        int seen = 0;
        WagonNode previous = null;
        for (WagonNode node = chain.First; node != null; previous = node, node = node.Next)
        {
            seen++;
            Assert.IsTrue(place.ContainsKey(node));
            Assert.AreSame(previous, node.Previous);
            if (previous == null) continue;
            Assert.GreaterOrEqual(previous.Weight, node.Weight);
            if (previous.Weight == node.Weight) Assert.Less(place[previous], place[node]);
        }
        Assert.AreEqual(count, seen);
        Assert.AreSame(previous, chain.Last);
    }

    [Test]
    public void ReverseAndSort_MakeNoGarbage()
    {
        for (int i = 0; i < 100; i++) chain.AddLast(new WagonNode("v", i * 37 % 23, 5f));
        chain.Reverse();
        chain.SortByWeight();
        Assert.That(() =>
        {
            chain.Reverse();
            chain.SortByWeight();
        }, UnityEngine.TestTools.Constraints.ConstraintExtensions.AllocatingGCMemory(NUnit.Framework.Is.Not));
    }
}
