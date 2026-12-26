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
    /// Bütün işlemler O(1): düğüm elde olduğu için arama yapılmaz.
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

        void RequireOwned(WagonNode node)
        {
            if (node.Owner != this) throw new InvalidOperationException("Vagon bu trene bağlı değil.");
        }
    }
}
