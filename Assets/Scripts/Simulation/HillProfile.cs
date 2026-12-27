using System;

namespace IronCaravan.Simulation
{
    /// <summary>Yokuş: ray mesafesinden yükseklik. Eğim yumuşak başlar ve yumuşak biter.</summary>
    public sealed class HillProfile
    {
        readonly float start, length, height;

        public HillProfile(float start, float length, float height)
        {
            if (length <= 0f) throw new ArgumentOutOfRangeException(nameof(length));
            this.start = start;
            this.length = length;
            this.height = height;
        }

        /// <summary>O(1).</summary>
        public float HeightAt(float distance)
        {
            float t = Math.Min(1f, Math.Max(0f, (distance - start) / length));
            return height * t * t * (3f - 2f * t);
        }
    }
}
