using System;

namespace IronCaravan.Collections
{
    /// <summary>
    /// Sabit boyutlu halka tampon: dolunca en eski kaydın üzerine yazar.
    /// Push ve PopNewest O(1); kurulduktan sonra bellek ayırmaz.
    /// </summary>
    public sealed class RingBuffer<T>
    {
        readonly T[] items;
        int next; // sıradaki kaydın yazılacağı yer

        public int Count { get; private set; }
        public int Capacity => items.Length;

        public RingBuffer(int capacity)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            items = new T[capacity];
        }

        public void Push(T item)
        {
            items[next] = item;
            next = (next + 1) % items.Length;
            if (Count < items.Length) Count++;
        }

        /// <summary>En son yazılan kaydı çıkarır.</summary>
        public T PopNewest()
        {
            if (Count == 0) throw new InvalidOperationException("Halka tampon boş.");
            next = (next + items.Length - 1) % items.Length;
            T item = items[next];
            items[next] = default;
            Count--;
            return item;
        }

        /// <summary>O(n).</summary>
        public void Clear()
        {
            Array.Clear(items, 0, items.Length);
            Count = 0;
            next = 0;
        }
    }
}
