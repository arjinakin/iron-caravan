using System;

namespace IronCaravan.Collections
{
    /// <summary>Dizi üzerinde yığın: son giren ilk çıkar. Push amortize O(1), Pop ve Peek O(1).</summary>
    public sealed class ArrayStack<T>
    {
        T[] items;

        public int Count { get; private set; }

        public ArrayStack(int capacity = 8)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            items = new T[capacity];
        }

        public void Push(T item)
        {
            if (Count == items.Length)
            {
                var bigger = new T[items.Length * 2];
                for (int i = 0; i < Count; i++) bigger[i] = items[i];
                items = bigger;
            }
            items[Count++] = item;
        }

        public T Pop()
        {
            T item = Peek();
            items[--Count] = default;
            return item;
        }

        /// <summary>Hepsini siler. O(n), çünkü referanslar da bırakılır.</summary>
        public void Clear()
        {
            while (Count > 0) items[--Count] = default;
        }

        public T Peek()
        {
            if (Count == 0) throw new InvalidOperationException("Yığın boş.");
            return items[Count - 1];
        }
    }
}
