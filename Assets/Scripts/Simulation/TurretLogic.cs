using System;
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    /// <summary>
    /// Otomatik taret: menzile giren haydut kuyruğa girer, ilk görülen ilk vurulur.
    /// Ölen veya menzilden çıkan hedef atlanır. Tick O(n), n saldırıdaki haydut sayısıdır.
    /// </summary>
    public sealed class TurretLogic
    {
        readonly float range, reloadTime, aimTime;
        readonly RingQueue<Bandit> targets = new RingQueue<Bandit>(16);
        Bandit current;
        float reload, aim;

        /// <summary>Şu an nişan alınan haydut; yoksa null.</summary>
        public Bandit Target => current;

        public TurretLogic(float range, float reloadTime, float aimTime)
        {
            if (range <= 0f) throw new ArgumentOutOfRangeException(nameof(range));
            this.range = range;
            this.reloadTime = reloadTime;
            this.aimTime = aimTime;
        }

        /// <returns>Bu karede vurulan haydut; ateş edilmediyse null</returns>
        public Bandit Tick(float deltaTime, float position, BanditRaid raid)
        {
            for (int i = 0; i < raid.Count; i++)
            {
                Bandit bandit = raid[i];
                if (bandit.Targeted || !CanHit(bandit, position)) continue;
                bandit.Targeted = true;
                targets.Enqueue(bandit);
            }

            reload = Math.Max(0f, reload - deltaTime);
            if (current != null && !CanHit(current, position)) Drop();
            while (current == null && targets.Count > 0)
            {
                current = targets.Dequeue();
                aim = aimTime;
                if (!CanHit(current, position)) Drop();
            }
            if (current == null) return null;

            aim -= deltaTime;
            if (aim > 0f || reload > 0f) return null;
            Bandit hit = current;
            hit.Kill();
            reload = reloadTime;
            Drop();
            return hit;
        }

        void Drop()
        {
            current.Targeted = false;
            current = null;
        }

        bool CanHit(Bandit bandit, float position) =>
            bandit.IsAlive && Math.Abs(bandit.Position - position) <= range;
    }
}
