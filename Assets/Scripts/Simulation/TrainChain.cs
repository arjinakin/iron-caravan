using System;

namespace IronCaravan.Simulation
{
    /// <summary>Trene takılabilen vagon; aynı zamanda listenin düğümü.</summary>
    public sealed class WagonNode
    {
        public readonly string Id;
        public readonly float Weight;
        public readonly float Length;
        public WagonNode Previous { get; internal set; }
        public WagonNode Next { get; internal set; }
        internal TrainChain Owner;
        /// <summary>Döner platformda çevrildi: arkası öne bakıyor.</summary>
        public bool Turned;
        public bool IsAttached => Owner != null;

        public WagonNode(string id, float weight, float length)
        {
            Id = id;
            Weight = weight;
            Length = length;
        }
    }

    /// <summary>
    /// Vagonların çift yönlü bağlı listesi. First lokomotife en yakın vagondur.
    /// Ekleme, çıkarma ve taşıma O(1): düğüm elde olduğu için arama yapılmaz.
    /// SplitAfter ve Concat, taşınan k vagonun sahibi değiştiği için O(k).
    /// Reverse O(n), SortByWeight O(n log n); ikisi de ek bellek ayırmaz.
    /// </summary>
    public sealed class TrainChain
    {
        public WagonNode First { get; private set; }
        public WagonNode Last { get; private set; }
        public int Count { get; private set; }
        public float TotalWeight { get; private set; }

        /// <summary>Vagonu trenin sonuna takar. O(1).</summary>
        public void AddLast(WagonNode node) => InsertAfter(Last, node);

        /// <summary>Vagonu verilen vagonun arkasına takar; existing null ise en öne. O(1).</summary>
        public void InsertAfter(WagonNode existing, WagonNode node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            if (node.Owner != null) throw new InvalidOperationException("Vagon zaten bir trene bağlı.");
            if (existing != null) RequireOwned(existing);

            WagonNode next = existing == null ? First : existing.Next;
            node.Previous = existing;
            node.Next = next;
            if (existing == null) First = node; else existing.Next = node;
            if (next == null) Last = node; else next.Previous = node;

            node.Owner = this;
            Count++;
            TotalWeight += node.Weight;
        }

        /// <summary>Vagonu çıkarır ve iki yanını birbirine bağlar. O(1).</summary>
        public void Remove(WagonNode node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            RequireOwned(node);

            if (node.Previous == null) First = node.Next; else node.Previous.Next = node.Next;
            if (node.Next == null) Last = node.Previous; else node.Next.Previous = node.Previous;

            node.Previous = null;
            node.Next = null;
            node.Owner = null;
            Count--;
            TotalWeight -= node.Weight;
        }

        /// <summary>Vagonu bir sıra öne alır. Zaten en öndeyse false döner. O(1).</summary>
        public bool MoveForward(WagonNode node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            RequireOwned(node);
            if (node.Previous == null) return false;

            WagonNode target = node.Previous.Previous;
            Remove(node);
            InsertAfter(target, node);
            return true;
        }

        /// <summary>Verilen vagondan sonrasını koparıp ayrı bir zincir olarak döndürür; null ise hepsini. O(k).</summary>
        public TrainChain SplitAfter(WagonNode node)
        {
            if (node != null) RequireOwned(node);
            var rest = new TrainChain();
            WagonNode first = node == null ? First : node.Next;
            if (first == null) return rest;

            rest.First = first;
            rest.Last = Last;
            first.Previous = null;
            Last = node;
            if (node == null) First = null; else node.Next = null;
            for (WagonNode moved = first; moved != null; moved = moved.Next)
            {
                moved.Owner = rest;
                rest.Count++;
                rest.TotalWeight += moved.Weight;
            }
            Count -= rest.Count;
            TotalWeight -= rest.TotalWeight;
            return rest;
        }

        /// <summary>Diğer zincirin bütün vagonlarını sona bağlar; diğeri boş kalır. O(k).</summary>
        public void Concat(TrainChain other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            if (other == this) throw new InvalidOperationException("Tren kendisine bağlanamaz.");
            if (other.First == null) return;

            for (WagonNode moved = other.First; moved != null; moved = moved.Next) moved.Owner = this;
            other.First.Previous = Last;
            if (Last == null) First = other.First; else Last.Next = other.First;
            Last = other.Last;
            Count += other.Count;
            TotalWeight += other.TotalWeight;

            other.First = null;
            other.Last = null;
            other.Count = 0;
            other.TotalWeight = 0f;
        }

        /// <summary>Vagon sırasını ters çevirir: her düğümün iki bağı yer değiştirir. O(n), ek bellek O(1).</summary>
        public void Reverse()
        {
            WagonNode node = First;
            First = Last;
            Last = node;
            while (node != null)
            {
                WagonNode next = node.Next;
                node.Next = node.Previous;
                node.Previous = next;
                node = next;
            }
        }

        /// <summary>
        /// Ağırdan hafife dizer (bağlı liste üzerinde merge sort). Veri kopyalanmaz, düğümler yeniden bağlanır.
        /// Kararlıdır: eşit ağırlıktakiler önceki sırasını korur. O(n log n), ek bellek O(1).
        /// </summary>
        public void SortByWeight()
        {
            // Önce 1'erli, sonra 2'şerli, 4'erli... sıralı parçalar birleştirilir.
            for (int size = 1; size < Count; size *= 2)
            {
                WagonNode left = First, tail = null;
                while (left != null)
                {
                    WagonNode right = left;
                    int leftCount = 0;
                    for (; leftCount < size && right != null; leftCount++) right = right.Next;
                    int rightCount = size;

                    while (leftCount > 0 || (rightCount > 0 && right != null))
                    {
                        // Eşitlikte soldaki önce: kararlılık buradan gelir.
                        bool takeLeft = leftCount > 0 && (rightCount == 0 || right == null || left.Weight >= right.Weight);
                        WagonNode taken;
                        if (takeLeft)
                        {
                            taken = left;
                            left = left.Next;
                            leftCount--;
                        }
                        else
                        {
                            taken = right;
                            right = right.Next;
                            rightCount--;
                        }
                        taken.Previous = tail;
                        if (tail == null) First = taken; else tail.Next = taken;
                        tail = taken;
                    }
                    left = right;
                }
                tail.Next = null;
                Last = tail;
            }
        }

        /// <summary>Verilen vagondan sona kadar ağırdan hafife mi? O(n).</summary>
        public bool IsSortedByWeight(WagonNode from)
        {
            if (from == null) return true;
            RequireOwned(from);
            for (; from.Next != null; from = from.Next)
                if (from.Next.Weight > from.Weight) return false;
            return true;
        }

        void RequireOwned(WagonNode node)
        {
            if (node.Owner != this) throw new InvalidOperationException("Vagon bu trene bağlı değil.");
        }
    }
}
