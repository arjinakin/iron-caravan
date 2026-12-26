using System;

namespace IronCaravan.Collections
{
    /// <summary>
    /// İkili yığın üzerinde öncelikli kuyruk: en küçük öncelik önce çıkar, eşitlikte önce gelen önce çıkar.
    /// Push, Pop ve DecreasePriority O(log n), Peek O(1).
    /// </summary>
    public sealed class MinHeap<T>
    {
        // Eleman verisi "yuva"da durur; heap dizisi yalnızca yuva numaralarını taşır.
        T[] items;
        double[] priorities;
        long[] arrivals;
        int[] positions; // yuva -> heap'teki yeri, -1 ise boş
        int[] heap;
        int[] freeSlots;
        int freeCount;
        long nextArrival;

        public int Count { get; private set; }

        public MinHeap(int capacity = 8)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            Allocate(capacity);
        }

        /// <summary>Ekler ve DecreasePriority için bir tutamak döndürür. Tutamak, eleman çıkana kadar geçerlidir.</summary>
        public int Push(T item, double priority)
        {
            if (Count == heap.Length) Allocate(heap.Length * 2);
            int slot = freeSlots[--freeCount];
            items[slot] = item;
            priorities[slot] = priority;
            arrivals[slot] = nextArrival++;
            heap[Count] = slot;
            positions[slot] = Count;
            SiftUp(Count++);
            return slot;
        }

        public T Peek()
        {
            RequireNotEmpty();
            return items[heap[0]];
        }

        public double PeekPriority()
        {
            RequireNotEmpty();
            return priorities[heap[0]];
        }

        public T Pop()
        {
            RequireNotEmpty();
            int slot = heap[0];
            T item = items[slot];
            Release(slot);
            Count--;
            if (Count > 0)
            {
                heap[0] = heap[Count];
                positions[heap[0]] = 0;
                SiftDown(0);
            }
            return item;
        }

        /// <summary>Elemanı öne alır. Yeni öncelik eskisinden büyük olamaz.</summary>
        public void DecreasePriority(int handle, double priority)
        {
            if (handle < 0 || handle >= positions.Length || positions[handle] < 0)
                throw new ArgumentException("Geçersiz tutamak.", nameof(handle));
            if (priority > priorities[handle]) throw new ArgumentOutOfRangeException(nameof(priority));
            priorities[handle] = priority;
            SiftUp(positions[handle]);
        }

        /// <summary>Bellek ayırmadan boşaltır. O(n).</summary>
        public void Clear()
        {
            for (int i = 0; i < Count; i++) Release(heap[i]);
            Count = 0;
            nextArrival = 0;
        }

        void Release(int slot)
        {
            items[slot] = default;
            positions[slot] = -1;
            freeSlots[freeCount++] = slot;
        }

        bool Before(int a, int b) =>
            priorities[a] < priorities[b] || (priorities[a] == priorities[b] && arrivals[a] < arrivals[b]);

        void SiftUp(int index)
        {
            int slot = heap[index];
            while (index > 0)
            {
                int parent = (index - 1) / 2;
                if (!Before(slot, heap[parent])) break;
                Place(heap[parent], index);
                index = parent;
            }
            Place(slot, index);
        }

        void SiftDown(int index)
        {
            int slot = heap[index];
            while (true)
            {
                int child = index * 2 + 1;
                if (child >= Count) break;
                if (child + 1 < Count && Before(heap[child + 1], heap[child])) child++;
                if (!Before(heap[child], slot)) break;
                Place(heap[child], index);
                index = child;
            }
            Place(slot, index);
        }

        void Place(int slot, int index)
        {
            heap[index] = slot;
            positions[slot] = index;
        }

        void Allocate(int capacity)
        {
            int old = heap == null ? 0 : heap.Length;
            Array.Resize(ref items, capacity);
            Array.Resize(ref priorities, capacity);
            Array.Resize(ref arrivals, capacity);
            Array.Resize(ref positions, capacity);
            Array.Resize(ref heap, capacity);
            Array.Resize(ref freeSlots, capacity);
            for (int slot = capacity - 1; slot >= old; slot--)
            {
                positions[slot] = -1;
                freeSlots[freeCount++] = slot;
            }
        }

        void RequireNotEmpty()
        {
            if (Count == 0) throw new InvalidOperationException("Öncelikli kuyruk boş.");
        }
    }
}
