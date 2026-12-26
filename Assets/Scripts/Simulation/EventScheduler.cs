using System;
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    /// <summary>
    /// Zamanı gelince olacak olaylar. En yakın olay min-heap'in tepesindedir;
    /// Schedule ve TryTake O(log n). Aynı ana kurulanlar kurulma sırasıyla çıkar.
    /// </summary>
    public sealed class EventScheduler<T>
    {
        readonly MinHeap<T> events;
        double now;

        public int Count => events.Count;

        public EventScheduler(int capacity = 8)
        {
            events = new MinHeap<T>(capacity);
        }

        /// <param name="delay">Kaç saniye sonra</param>
        public void Schedule(float delay, T item)
        {
            if (!(delay >= 0f)) throw new ArgumentOutOfRangeException(nameof(delay));
            events.Push(item, now + delay);
        }

        public void Advance(float deltaTime) => now += deltaTime;

        /// <summary>Zamanı gelmiş sıradaki olayı verir; yoksa false.</summary>
        public bool TryTake(out T item)
        {
            item = default;
            if (events.Count == 0 || events.PeekPriority() > now) return false;
            item = events.Pop();
            return true;
        }

        public void Clear() => events.Clear();
    }
}
