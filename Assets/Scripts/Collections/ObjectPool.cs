using System;

namespace IronCaravan.Collections
{
    /// <summary>
    /// Kullanılıp bırakılan nesneleri saklar; sefer sırasında sürekli yarat/yok et yapılmaz.
    /// Get ve Release O(1). Havuz boşsa yeni nesne üretilir.
    /// </summary>
    public sealed class ObjectPool<T> where T : class
    {
        readonly ArrayStack<T> free;
        readonly Func<T> create;

        /// <summary>Şimdiye kadar üretilen nesne sayısı.</summary>
        public int CreatedCount { get; private set; }
        public int FreeCount => free.Count;

        public ObjectPool(Func<T> create, int prewarm = 0)
        {
            if (prewarm < 0) throw new ArgumentOutOfRangeException(nameof(prewarm));
            this.create = create ?? throw new ArgumentNullException(nameof(create));
            free = new ArrayStack<T>(Math.Max(1, prewarm));
            for (int i = 0; i < prewarm; i++) free.Push(Create());
        }

        public T Get() => free.Count > 0 ? free.Pop() : Create();

        /// <summary>Nesneyi havuza geri koyar. Aynı nesne iki kez bırakılmamalıdır.</summary>
        public void Release(T item) => free.Push(item ?? throw new ArgumentNullException(nameof(item)));

        T Create()
        {
            CreatedCount++;
            return create();
        }
    }
}
