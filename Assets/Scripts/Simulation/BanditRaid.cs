using System;
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    public enum BanditState { Waiting, Riding, Fleeing, Dead, Gone }

    /// <summary>Tek haydut. Yeri, trenle aynı ray mesafesi cinsindendir.</summary>
    public sealed class Bandit
    {
        public readonly int Index;
        public BanditState State { get; internal set; }
        public float Position { get; internal set; }
        /// <summary>Kaçmaya başlayalı geçen süre, saniye.</summary>
        public float FleeTime { get; internal set; }
        internal float CutProgress;
        internal bool Targeted; // taretin kuyruğunda

        public bool IsAlive => State == BanditState.Riding || State == BanditState.Fleeing;

        internal Bandit(int index) => Index = index;

        public void Kill()
        {
            if (IsAlive) State = BanditState.Dead;
        }
    }

    /// <summary>Bir saldırının ayarları.</summary>
    [Serializable]
    public struct RaidSettings
    {
        public int count;
        public int groupSize;
        /// <summary>Aynı gruptaki iki haydut arası, saniye.</summary>
        public float spacing;
        /// <summary>İki grup arası, saniye.</summary>
        public float groupPause;
        /// <summary>Haydutun trenin kaç metre arkasından başladığı.</summary>
        public float startGap;
        public float speed;
        /// <summary>Bağlantıyı kesme süresi, saniye.</summary>
        public float cutTime;
        public float fleeDuration;
    }

    /// <summary>
    /// Haydut saldırısı: haydutlar kuyruktan sırayla çıkar, trene yetişir, bağlantıyı keser ve hepsi kaçar.
    /// Tick O(n), n saldırıdaki haydut sayısıdır; bellek ayırmaz.
    /// </summary>
    public sealed class BanditRaid
    {
        readonly RaidSettings settings;
        readonly Bandit[] bandits;
        readonly RingQueue<Bandit> waiting;
        float nextArrival;
        int arrived;

        public int Count => bandits.Length;
        public Bandit this[int index] => bandits[index];

        public BanditRaid(RaidSettings settings)
        {
            if (settings.count < 1 || settings.groupSize < 1) throw new ArgumentOutOfRangeException(nameof(settings));
            this.settings = settings;
            bandits = new Bandit[settings.count];
            waiting = new RingQueue<Bandit>(settings.count);
            for (int i = 0; i < bandits.Length; i++) waiting.Enqueue(bandits[i] = new Bandit(i));
        }

        /// <summary>Sırada, yolda veya kaçan haydut kalmadı.</summary>
        public bool IsOver
        {
            get
            {
                if (waiting.Count > 0) return false;
                foreach (Bandit bandit in bandits) if (bandit.IsAlive) return false;
                return true;
            }
        }

        /// <param name="tail">Trenin arka ucu</param>
        /// <param name="coupler">Kesilecek bağlantının yeri</param>
        /// <param name="connected">Vagonlar bağlı mı; kopukken yeni haydut gelmez</param>
        /// <returns>Bağlantı bu karede kesildiyse true</returns>
        public bool Tick(float deltaTime, float tail, float coupler, bool connected)
        {
            if (connected) SendNext(deltaTime, tail);
            bool cut = false;
            foreach (Bandit bandit in bandits)
            {
                if (bandit.State == BanditState.Fleeing) Flee(bandit, deltaTime);
                else if (bandit.State == BanditState.Riding && connected && !cut) cut = Chase(bandit, deltaTime, coupler);
            }
            if (cut) ScatterAll();
            return cut;
        }

        void SendNext(float deltaTime, float tail)
        {
            nextArrival -= deltaTime;
            while (nextArrival <= 0f && waiting.Count > 0)
            {
                Bandit bandit = waiting.Dequeue();
                bandit.State = BanditState.Riding;
                bandit.Position = tail - settings.startGap;
                nextArrival += ++arrived % settings.groupSize == 0 ? settings.groupPause : settings.spacing;
            }
        }

        bool Chase(Bandit bandit, float deltaTime, float coupler)
        {
            bandit.Position += settings.speed * deltaTime;
            if (bandit.Position < coupler) return false;
            bandit.Position = coupler; // yetişti, bağlantının yanında gider
            bandit.CutProgress += deltaTime;
            return bandit.CutProgress >= settings.cutTime;
        }

        void Flee(Bandit bandit, float deltaTime)
        {
            bandit.FleeTime += deltaTime;
            bandit.Position += settings.speed * 0.5f * deltaTime;
            if (bandit.FleeTime >= settings.fleeDuration) bandit.State = BanditState.Gone;
        }

        void ScatterAll()
        {
            foreach (Bandit bandit in bandits)
                if (bandit.State == BanditState.Riding) bandit.State = BanditState.Fleeing;
            nextArrival = settings.groupPause;
            arrived = 0;
        }
    }
}
