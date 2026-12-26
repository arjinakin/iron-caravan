using System;

namespace IronCaravan.Collections
{
    /// <summary>
    /// Dairesel dizi üzerinde kuyruk: ilk giren ilk çıkar.
    /// Enqueue amortize O(1), Dequeue ve Peek O(1).
    /// </summary>
    public sealed class RingQueue<T>
    {
        T[] items;
        int head;

        public int Count { get; private set; }

        public RingQueue(int capacity = 8)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            items = new T[capacity];
        }

        /// <summary>Sıradaki i. eleman; 0 en öndekidir. O(1).</summary>
        public T this[int index]
        {
            get
            {
                if (index < 0 || index >= Count) throw new ArgumentOutOfRangeException(nameof(index));
                return items[(head + index) % items.Length];
            }
        }

        public void Enqueue(T item)
        {
            if (Count == items.Length) Grow();
            items[(head + Count) % items.Length] = item;
            Count++;
        }

        public T Dequeue()
        {
            T item = Peek();
            items[head] = default;
            head = (head + 1) % items.Length;
            Count--;
            return item;
        }

        public T Peek()
        {
            if (Count == 0) throw new InvalidOperationException("Kuyruk boş.");
            return items[head];
        }

        void Grow()
        {
            var bigger = new T[items.Length * 2];
            for (int i = 0; i < Count; i++) bigger[i] = this[i];
            items = bigger;
            head = 0;
        }
    }
}
