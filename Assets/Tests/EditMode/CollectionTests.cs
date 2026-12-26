using System;
using IronCaravan.Collections;
using IronCaravan.Simulation;
using NUnit.Framework;

public class CollectionTests
{
    [Test]
    public void RingQueue_WrapAndGrow_KeepsOrder()
    {
        var queue = new RingQueue<int>(3);
        int next = 0, expected = 0;
        for (int round = 0; round < 50; round++)
        {
            for (int i = 0; i < 3; i++) queue.Enqueue(next++);
            Assert.AreEqual(expected, queue[0]);
            Assert.AreEqual(next - 1, queue[queue.Count - 1]);
            for (int i = 0; i < 2; i++) Assert.AreEqual(expected++, queue.Dequeue());
        }
        while (queue.Count > 0) Assert.AreEqual(expected++, queue.Dequeue());
        Assert.AreEqual(next, expected);
        Assert.Throws<InvalidOperationException>(() => queue.Dequeue());
    }

    [Test]
    public void ArrayStack_ReturnsInReverseOrder()
    {
        var stack = new ArrayStack<int>(2);
        for (int i = 0; i < 20; i++) stack.Push(i);
        for (int i = 19; i >= 0; i--) Assert.AreEqual(i, stack.Pop());
        Assert.Throws<InvalidOperationException>(() => stack.Pop());
    }

    [Test]
    public void MinHeap_RandomOperations_PopsInPriorityThenArrivalOrder()
    {
        var random = new Random(7);
        var heap = new MinHeap<int>(1);
        for (int round = 0; round < 5; round++)
        {
            var priorities = new int[300];
            var handles = new int[300];
            for (int i = 0; i < 300; i++)
            {
                priorities[i] = random.Next(40);
                handles[i] = heap.Push(i, priorities[i]);
            }
            for (int i = 0; i < 300; i += 3)
            {
                priorities[i] -= random.Next(20);
                heap.DecreasePriority(handles[i], priorities[i]);
            }
            int previous = heap.Pop();
            while (heap.Count > 0)
            {
                int current = heap.Pop();
                Assert.IsTrue(priorities[previous] < priorities[current]
                    || (priorities[previous] == priorities[current] && previous < current));
                previous = current;
            }
        }
    }

    [Test]
    public void MinHeap_InvalidUse_Throws()
    {
        var heap = new MinHeap<string>();
        int handle = heap.Push("a", 1);
        Assert.Throws<ArgumentOutOfRangeException>(() => heap.DecreasePriority(handle, 2));
        heap.Pop();
        Assert.Throws<ArgumentException>(() => heap.DecreasePriority(handle, 0));
        Assert.Throws<InvalidOperationException>(() => heap.Pop());
    }

    sealed class FakeScreen : IScreen
    {
        public bool Visible;
        public void Show() => Visible = true;
        public void Hide() => Visible = false;
    }

    [Test]
    public void UIScreenStack_Back_ReturnsToPreviousScreen()
    {
        var stack = new UIScreenStack();
        var pause = new FakeScreen();
        var settings = new FakeScreen();
        stack.Open(pause);
        stack.Open(settings);
        Assert.IsFalse(pause.Visible);
        Assert.IsTrue(settings.Visible);
        Assert.IsTrue(stack.Back());
        Assert.IsTrue(pause.Visible);
        Assert.IsFalse(settings.Visible);
        Assert.IsTrue(stack.Back());
        Assert.IsFalse(pause.Visible);
        Assert.IsFalse(stack.Back());
    }
}
