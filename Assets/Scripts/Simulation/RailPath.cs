using System;

namespace IronCaravan.Simulation
{
    /// <summary>
    /// Düz parçalar ve virajlardan oluşan açık hat. İki ucundan sonrası düz devam eder.
    /// Sample O(log n), n parça sayısıdır.
    /// </summary>
    public sealed class RailPath : ITrack
    {
        struct Segment
        {
            public float Start, X, Z, DirX, DirZ, Radius;
            public int Turn; // 0 düz, +1 sola, -1 sağa
        }

        const float QuarterTurn = (float)(Math.PI / 2.0);

        readonly Segment[] segments;
        int count;
        float x, z, dirX, dirZ;

        public float Length { get; private set; }

        public RailPath(int capacity, float x, float z, float dirX, float dirZ)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            segments = new Segment[capacity];
            this.x = x;
            this.z = z;
            this.dirX = dirX;
            this.dirZ = dirZ;
        }

        public void AddStraight(float length)
        {
            Add(0, 0f);
            x += dirX * length;
            z += dirZ * length;
            Length += length;
        }

        /// <param name="angle">Dönüş açısı, radyan; verilmezse 90 derece</param>
        public void AddTurn(bool left, float radius, float angle = QuarterTurn)
        {
            int turn = left ? 1 : -1;
            Add(turn, radius);
            float sideX = -dirZ * turn, sideZ = dirX * turn; // viraj merkezinin yönü
            float sin = (float)Math.Sin(angle), cos = (float)Math.Cos(angle);
            x += (dirX * sin + sideX * (1f - cos)) * radius;
            z += (dirZ * sin + sideZ * (1f - cos)) * radius;
            float newDirX = dirX * cos + sideX * sin;
            dirZ = dirZ * cos + sideZ * sin;
            dirX = newDirX;
            Length += angle * radius;
        }

        void Add(int turn, float radius)
        {
            segments[count++] = new Segment
            {
                Start = Length, X = x, Z = z, DirX = dirX, DirZ = dirZ, Radius = radius, Turn = turn
            };
        }

        public float Wrap(float distance) => distance;

        public void Sample(float distance, out float px, out float pz)
        {
            if (distance >= Length)
            {
                px = x + dirX * (distance - Length);
                pz = z + dirZ * (distance - Length);
                return;
            }
            int low = 0, high = count - 1;
            while (low < high)
            {
                int middle = (low + high + 1) / 2;
                if (segments[middle].Start <= distance) low = middle;
                else high = middle - 1;
            }
            Segment s = segments[low];
            float along = distance - s.Start;
            float side = 0f;
            if (s.Turn != 0 && along > 0f)
            {
                float angle = along / s.Radius;
                along = s.Radius * (float)Math.Sin(angle);
                side = s.Radius * (1f - (float)Math.Cos(angle)) * s.Turn;
            }
            px = s.X + s.DirX * along - s.DirZ * side;
            pz = s.Z + s.DirZ * along + s.DirX * side;
        }
    }
}
