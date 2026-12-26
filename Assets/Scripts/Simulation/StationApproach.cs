using System;

namespace IronCaravan.Simulation
{
    /// <summary>Treni sabit hızla götürür, yavaşlatır ve tam hedefte durdurur.</summary>
    public sealed class StationApproach
    {
        readonly float cruiseSpeed, braking, acceleration;
        float speed;

        /// <summary>Hedefe kalan yol, metre.</summary>
        public float Remaining { get; private set; }
        public bool Finished => Remaining <= 0f;

        /// <param name="acceleration">Verilmezse tren baştan tam hızdadır; verilirse duruştan hızlanır.</param>
        /// <param name="startSpeed">Tren zaten gidiyorsa hızı</param>
        public StationApproach(float distance, float cruiseSpeed, float braking, float acceleration = float.PositiveInfinity,
            float startSpeed = 0f)
        {
            if (distance < 0f) throw new ArgumentOutOfRangeException(nameof(distance));
            if (cruiseSpeed <= 0f) throw new ArgumentOutOfRangeException(nameof(cruiseSpeed));
            if (braking <= 0f) throw new ArgumentOutOfRangeException(nameof(braking));
            if (!(acceleration > 0f)) throw new ArgumentOutOfRangeException(nameof(acceleration));
            speed = Math.Max(0f, startSpeed);
            Remaining = distance;
            this.cruiseSpeed = cruiseSpeed;
            this.braking = braking;
            this.acceleration = acceleration;
        }

        /// <summary>Bu karede gidilecek hızı döndürür ve kalan yolu azaltır. O(1).</summary>
        public float Step(float deltaTime)
        {
            if (Finished || deltaTime <= 0f) return 0f;
            speed = Math.Min(speed + acceleration * deltaTime, Math.Min(cruiseSpeed, (float)Math.Sqrt(2f * braking * Remaining)));
            if (speed * deltaTime >= Remaining)
            {
                speed = Remaining / deltaTime;
                Remaining = 0f;
            }
            else Remaining -= speed * deltaTime;
            return speed;
        }
    }
}
