using System;

namespace IronCaravan.Simulation
{
    public enum RockState { Waiting, Falling, Blocking, Rolling, Gone }

    /// <summary>
    /// Raya düşen kaya. İlkinde hızlı trenin duramayacağı kadar yakına düşer;
    /// yeri öğrenildikten sonra (geri sarınca) erken düşer ki tren durabilsin. Her adım O(1).
    /// </summary>
    public sealed class RockFall
    {
        public const float FallTime = 0.25f;
        public const float RollTime = 1.2f;
        public const float Radius = 1.4f;
        const float MinGap = 2f;
        const float SurpriseShare = 0.6f; // durma mesafesinin ne kadarı önüne düşsün

        readonly float triggerAt, warnDistance, trainBraking;

        public RockState State { get; private set; }
        /// <summary>Bulunduğu durumda geçen süre, saniye.</summary>
        public float Age { get; private set; }
        /// <summary>Kayanın ray üzerindeki yeri; düşeceği yer belli değilse anlamsızdır.</summary>
        public float Position { get; private set; }
        /// <summary>Oyuncu kayanın nereye düşeceğini biliyor.</summary>
        public bool Known { get; private set; }

        public RockFall(float triggerAt, float warnDistance, float trainBraking)
        {
            if (trainBraking <= 0f) throw new ArgumentOutOfRangeException(nameof(trainBraking));
            this.triggerAt = triggerAt;
            this.warnDistance = warnDistance;
            this.trainBraking = trainBraking;
        }

        /// <summary>Trenin burnu ile kaya arasındaki boşluk, metre.</summary>
        public float GapTo(float nose) => Position - Radius - nose;

        /// <returns>Tren kayaya çarptıysa true.</returns>
        public bool Tick(float deltaTime, float nose, float speed)
        {
            Age += deltaTime;
            switch (State)
            {
                case RockState.Waiting:
                    if (Known ? GapTo(nose) > warnDistance : nose < triggerAt) return false;
                    if (!Known)
                    {
                        float stopping = speed * speed / (2f * trainBraking);
                        Position = nose + Radius + Math.Max(MinGap, stopping * SurpriseShare);
                    }
                    Enter(RockState.Falling);
                    return false;
                case RockState.Falling:
                    if (Age >= FallTime) Enter(RockState.Blocking);
                    return false;
                case RockState.Blocking:
                    return GapTo(nose) <= 0f;
                case RockState.Rolling:
                    if (Age >= RollTime) Enter(RockState.Gone);
                    return false;
                default:
                    return false;
            }
        }

        public void Reveal() => Known = true;

        public void RollAside()
        {
            if (State == RockState.Blocking) Enter(RockState.Rolling);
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
