using System;

namespace IronCaravan.Simulation
{
    public enum RockState { Waiting, Coming, Blocking, Leaving, Gone }

    /// <summary>
    /// Tepeden yuvarlanıp rayın üstünde duran kaya. İlkinde, yola tam tren gelirken varacak şekilde yola çıkar;
    /// yeri öğrenildikten sonra (geri sarınca) erken yuvarlanır ki tren durabilsin. Her adım O(1).
    /// </summary>
    public sealed class RockFall
    {
        public const float TravelTime = 1.6f; // tepeden raya
        public const float LeaveTime = 1.4f;  // raydan kenara
        public const float Radius = 1.4f;
        const float MinLead = 2.5f; // yavaş giden tren bu arada durabilir
        const float LeadShare = 0.25f;  // vardığında trenle arası, durma mesafesinin ne kadarı olsun
        const float BrakeShare = 0.25f; // yolun son ne kadarında yavaşlar

        readonly float warnDistance, trainBraking;

        public RockState State { get; private set; }
        /// <summary>Bulunduğu durumda geçen süre, saniye.</summary>
        public float Age { get; private set; }
        /// <summary>Kayanın duracağı yer, ray üzerinde metre.</summary>
        public float Position { get; }
        /// <summary>Oyuncu kayanın nereye geleceğini biliyor.</summary>
        public bool Known { get; private set; }

        public RockFall(float position, float warnDistance, float trainBraking)
        {
            if (trainBraking <= 0f) throw new ArgumentOutOfRangeException(nameof(trainBraking));
            Position = position;
            this.warnDistance = warnDistance;
            this.trainBraking = trainBraking;
        }

        /// <summary>Trenin burnu ile rayda duran kaya arasındaki boşluk, metre.</summary>
        public float GapTo(float nose) => Position - Radius - nose;

        /// <summary>Tepeden raya giden yolun ne kadarı bitti, 0-1. Yokuşta hızlanır, sonunda yavaşlayıp durur.</summary>
        public float Travel
        {
            get
            {
                if (State == RockState.Waiting) return 0f;
                if (State != RockState.Coming) return 1f;
                float time = Math.Min(1f, Age / TravelTime);
                float speeding = time / (1f - BrakeShare);
                if (speeding <= 1f) return (1f - BrakeShare) * speeding * speeding;
                float left = (1f - time) / BrakeShare;
                return 1f - BrakeShare * left * left;
            }
        }

        /// <returns>Tren kayaya çarptıysa true.</returns>
        public bool Tick(float deltaTime, float nose, float speed)
        {
            Age += deltaTime;
            switch (State)
            {
                case RockState.Waiting:
                    if (GapTo(nose) <= StartGap(speed)) Enter(RockState.Coming);
                    return false;
                case RockState.Coming:
                    if (Age >= TravelTime) Enter(RockState.Blocking);
                    return false;
                case RockState.Blocking:
                    return GapTo(nose) <= 0f;
                case RockState.Leaving:
                    if (Age >= LeaveTime) Enter(RockState.Gone);
                    return false;
                default:
                    return false;
            }
        }

        /// <summary>Tren kaç metre kala kaya yuvarlanmaya başlar.</summary>
        float StartGap(float speed)
        {
            if (Known) return warnDistance;
            float stopping = speed * speed / (2f * trainBraking);
            return speed * TravelTime + Math.Max(MinLead, stopping * LeadShare);
        }

        public void Reveal() => Known = true;

        public void RollAside()
        {
            if (State == RockState.Blocking) Enter(RockState.Leaving);
        }

        /// <summary>Geri sarmada eski haline döner; öğrenilen yer unutulmaz.</summary>
        public void Restore(RockState state, float age)
        {
            State = state;
            Age = age;
        }

        void Enter(RockState state)
        {
            State = state;
            Age = 0f;
        }
    }
}
