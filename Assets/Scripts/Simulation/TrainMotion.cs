using System;

namespace IronCaravan.Simulation
{
    /// <summary>Trenin hızını ve ray üzerindeki mesafesini hesaplar.</summary>
    public sealed class TrainMotion
    {
        public float MaxForward = 14f;
        public float MaxReverse = 5f;
        public float Acceleration = 3f;
        public float Braking = 8f;
        public float Friction = 1f;

        public float Speed { get; private set; }
        public float Distance { get; private set; }

        public TrainMotion(float startDistance)
        {
            Distance = startDistance;
        }

        /// <summary>Ağır tren daha yavaş hızlanır: ivme = çekiş gücü / toplam ağırlık.</summary>
        public void SetLoad(float pullForce, float totalWeight)
        {
            Acceleration = pullForce / totalWeight;
        }

        /// <param name="throttle">-1 geri, 0 boşta, +1 ileri</param>
        public void Tick(float throttle, bool brake, float deltaTime)
        {
            if (brake)
            {
                Speed = MoveTowards(Speed, 0f, Braking * deltaTime);
            }
            else if (throttle == 0f)
            {
                Speed = MoveTowards(Speed, 0f, Friction * deltaTime);
            }
            else
            {
                // Hareketin tersine basmak önce fren yapar.
                float rate = throttle * Speed < 0f ? Braking : Acceleration;
                float target = throttle > 0f ? MaxForward * throttle : MaxReverse * throttle;
                Speed = MoveTowards(Speed, target, rate * deltaTime);
            }
            Distance += Speed * deltaTime;
        }

        /// <summary>Verilen hızla ilerler; istasyona otomatik yaklaşmada kullanılır.</summary>
        public void DriveAt(float speed, float deltaTime)
        {
            Speed = speed;
            Distance += speed * deltaTime;
        }

        /// <summary>Treni durmuş halde verilen mesafeye koyar.</summary>
        public void PlaceAt(float distance)
        {
            Speed = 0f;
            Distance = distance;
        }

        /// <summary>Mesafeyi sınırlar arasında tutar; sınıra dayanan tren durur.</summary>
        public void ClampDistance(float min, float max)
        {
            if (Distance < min) PlaceAt(min);
            else if (Distance > max) PlaceAt(max);
        }

        /// <summary>Uzun oyunda float hassasiyeti bozulmasın diye mesafeyi sarar.</summary>
        public void WrapDistance(ITrack track)
        {
            Distance = track.Wrap(Distance);
        }

        static float MoveTowards(float current, float target, float maxDelta)
        {
            float diff = target - current;
            return Math.Abs(diff) <= maxDelta ? target : current + Math.Sign(diff) * maxDelta;
        }
    }
}
