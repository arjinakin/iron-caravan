using System;

namespace IronCaravan.Simulation
{
    public enum RockState { Waiting, Falling, Gone }

    /// <summary>
    /// Büyük bir kayanın tepesinden düşüp seken, rayı geçen ve öbür yana yuvarlanıp giden kaya. Rayda durmaz.
    /// Tren gelirken, raya trenden hemen önce varacak şekilde kopar: hızlı giden çarpar, çok yavaş giden kurtulur.
    /// Yakınında duran trenin önünden de geçer. Her adım O(1).
    /// </summary>
    public sealed class RockFall
    {
        public const float Radius = 1.4f;
        public const float CliffHeight = 7f;
        public const float StartAcross = 12.5f; // rayın ortasından uzaklık, metre
        const float EdgeAcross = 10f;
        const float EndAcross = -22f;
        const float Gravity = 9.81f;
        const float TipTime = 0.8f;             // tepede kenara yuvarlanma
        const float FallSpeed = 2f * (StartAcross - EdgeAcross) / TipTime;
        const float FirstHopSpeed = 5.5f, FirstHopLift = 3.2f;
        const float SecondHopSpeed = 5f, SecondHopLift = 1.6f;
        const float RollDrag = 0.4f;
        const float TrackHalfWidth = 2.6f;      // tren + kaya yarı genişliği
        const float MinLead = 3.5f;             // raya vardığında trenle arası, metre
        const float StoppedSpeed = 0.1f;

        static readonly float FallTime = (float)Math.Sqrt(2f * CliffHeight / Gravity);
        const float FirstHopTime = 2f * FirstHopLift / Gravity;
        const float SecondHopTime = 2f * SecondHopLift / Gravity;

        /// <summary>Koptuktan kaç saniye sonra raya varır.</summary>
        public static readonly float ReachTime = TipTime + FallTime;

        readonly float stopDistance;

        public RockState State { get; private set; }
        /// <summary>Bulunduğu durumda geçen süre, saniye.</summary>
        public float Age { get; private set; }
        /// <summary>Kayanın geçeceği yer, ray üzerinde metre.</summary>
        public float Position { get; }
        /// <summary>Oyuncu kayanın nereden geçeceğini biliyor.</summary>
        public bool Known { get; private set; }
        /// <summary>Rayın ortasından uzaklık, metre; artı kayalık tarafı, eksi öbür yan.</summary>
        public float Across { get; private set; }
        /// <summary>Kayanın altının yerden yüksekliği, metre.</summary>
        public float Height { get; private set; }

        public bool OnTrack => State == RockState.Falling && Math.Abs(Across) < TrackHalfWidth;
        public bool Crossed => State == RockState.Gone || Across <= -TrackHalfWidth;

        /// <param name="stopDistance">Tren bu kadar yakında durursa kaya yine düşer, metre</param>
        public RockFall(float position, float stopDistance)
        {
            Position = position;
            this.stopDistance = stopDistance;
            Move();
        }

        /// <summary>Trenin burnu ile kayanın geçeceği yer arasındaki boşluk, metre.</summary>
        public float GapTo(float nose) => Position - Radius - nose;

        /// <returns>Tren ile kaya çarpıştıysa true.</returns>
        public bool Tick(float deltaTime, float tail, float nose, float speed)
        {
            if (State == RockState.Gone) return false;
            if (State == RockState.Waiting)
            {
                float gap = GapTo(nose);
                bool stoppedNear = Math.Abs(speed) < StoppedSpeed && gap <= stopDistance;
                if (stoppedNear || gap <= Math.Max(0f, speed) * ReachTime + MinLead) Restore(RockState.Falling, 0f);
                return false;
            }
            Age += deltaTime;
            Move();
            if (Across <= EndAcross) State = RockState.Gone;
            return OnTrack && GapTo(nose) <= 0f && tail <= Position + Radius;
        }

        public void Reveal() => Known = true;

        /// <summary>Geri sarmada eski haline döner; öğrenilen yer unutulmaz.</summary>
        public void Restore(RockState state, float age)
        {
            State = state;
            Age = age;
            Move();
        }

        /// <summary>Kenara yuvarlanma → serbest düşüş → iki sekme → yavaşlayan yuvarlanma.</summary>
        void Move()
        {
            Height = 0f;
            float time = State == RockState.Waiting ? 0f : Age;
            if (time < TipTime)
            {
                Height = CliffHeight;
                Across = StartAcross - (StartAcross - EdgeAcross) * time * time / (TipTime * TipTime);
                return;
            }
            time -= TipTime;
            Across = EdgeAcross - FallSpeed * Math.Min(time, FallTime);
            if (time < FallTime)
            {
                Height = CliffHeight - 0.5f * Gravity * time * time;
                return;
            }
            time -= FallTime;
            Across -= FirstHopSpeed * Math.Min(time, FirstHopTime);
            if (time < FirstHopTime)
            {
                Height = (FirstHopLift - 0.5f * Gravity * time) * time;
                return;
            }
            time -= FirstHopTime;
            Across -= SecondHopSpeed * Math.Min(time, SecondHopTime);
            if (time < SecondHopTime)
            {
                Height = (SecondHopLift - 0.5f * Gravity * time) * time;
                return;
            }
            time = Math.Min(time - SecondHopTime, SecondHopSpeed / RollDrag);
            Across -= (SecondHopSpeed - 0.5f * RollDrag * time) * time;
        }
    }
}
