using System;

namespace IronCaravan.Simulation
{
    /// <summary>İki düz hat ve iki yarım daireden oluşan kapalı ray. Merkez (0,0), saat yönünün tersine.</summary>
    public readonly struct OvalTrack : ITrack
    {
        public readonly float HalfStraight;
        public readonly float Radius;

        public OvalTrack(float halfStraight, float radius)
        {
            HalfStraight = halfStraight;
            Radius = radius;
        }

        public float Length => 4f * HalfStraight + 2f * (float)Math.PI * Radius;

        /// <summary>Ray üzerindeki mesafeyi [0, Length) aralığına sarar.</summary>
        public float Wrap(float distance)
        {
            float length = Length;
            distance %= length;
            if (distance < 0f) distance += length;
            return distance >= length ? 0f : distance;
        }

        /// <summary>Verilen mesafedeki noktayı döndürür. O(1).</summary>
        public void Sample(float distance, out float x, out float z)
        {
            float s = Wrap(distance);
            float straight = 2f * HalfStraight;
            float arc = (float)Math.PI * Radius;

            if (s < straight)
            {
                x = -HalfStraight + s;
                z = -Radius;
                return;
            }
            s -= straight;
            if (s < arc)
            {
                float a = s / Radius;
                x = HalfStraight + Radius * (float)Math.Sin(a);
                z = -Radius * (float)Math.Cos(a);
                return;
            }
            s -= arc;
            if (s < straight)
            {
                x = HalfStraight - s;
                z = Radius;
                return;
            }
            s -= straight;
            float b = s / Radius;
            x = -HalfStraight - Radius * (float)Math.Sin(b);
            z = Radius * (float)Math.Cos(b);
        }
    }
}
