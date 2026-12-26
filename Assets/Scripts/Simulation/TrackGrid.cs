using System;

namespace IronCaravan.Simulation
{
    public enum TrackPieceType { None, Straight, Curve }

    /// <summary>Karedeki ray parçası. Yönler: 0 kuzey, 1 doğu, 2 güney, 3 batı.</summary>
    public readonly struct TrackPiece
    {
        public readonly TrackPieceType Type;
        /// <summary>Saat yönünde kaç çeyrek tur. Düz 0: doğu-batı. Viraj 0: kuzey-doğu.</summary>
        public readonly int Rotation;

        public TrackPiece(TrackPieceType type, int rotation)
        {
            Type = type;
            Rotation = type == TrackPieceType.Straight ? rotation % 2 : rotation % 4;
        }

        public TrackPiece Rotated => new TrackPiece(Type, Rotation + 1);

        /// <summary>Verilen kenardan giren tren hangi kenardan çıkar? Ray o kenara bağlı değilse -1.</summary>
        public int ExitFrom(int side)
        {
            if (Type == TrackPieceType.Straight) return side % 2 != Rotation ? (side + 2) % 4 : -1;
            if (Type == TrackPieceType.Curve)
            {
                int other = (Rotation + 1) % 4;
                if (side == Rotation) return other;
                if (side == other) return Rotation;
            }
            return -1;
        }
    }

    /// <summary>
    /// Kanyondaki ray karesi. Tren batıdan giriş satırına girer, doğuda çıkış satırından çıkar.
    /// Kare numarası = satır * sütun sayısı + sütun; satır 0 en güneydedir.
    /// </summary>
    public sealed class TrackGrid
    {
        const int West = 3;

        public readonly int Columns, Rows, EntryRow, ExitRow;
        readonly TrackPiece[] pieces;
        readonly bool[] blocked;
        readonly int[] remaining = new int[3];

        public int CellCount => pieces.Length;
        public int PlacedCount { get; private set; }
        public TrackPiece this[int cell] => pieces[cell];

        public TrackGrid(int columns, int rows, int entryRow, int exitRow, int[] blockedCells, int straights, int curves)
        {
            if (columns < 1) throw new ArgumentOutOfRangeException(nameof(columns));
            if (rows < 1) throw new ArgumentOutOfRangeException(nameof(rows));
            Columns = columns;
            Rows = rows;
            EntryRow = entryRow;
            ExitRow = exitRow;
            pieces = new TrackPiece[columns * rows];
            blocked = new bool[pieces.Length];
            foreach (int cell in blockedCells) blocked[cell] = true;
            remaining[(int)TrackPieceType.Straight] = straights;
            remaining[(int)TrackPieceType.Curve] = curves;
        }

        public bool IsBlocked(int cell) => blocked[cell];
        public int Remaining(TrackPieceType type) => remaining[(int)type];

        /// <summary>Karedeki parçayı değiştirir, eldeki parça sayılarını günceller. O(1).</summary>
        internal void Set(int cell, TrackPiece piece)
        {
            TrackPieceType old = pieces[cell].Type;
            if (old != piece.Type)
            {
                if (blocked[cell]) throw new InvalidOperationException("Kayalık kareye ray konmaz.");
                if (piece.Type != TrackPieceType.None)
                {
                    if (remaining[(int)piece.Type] == 0) throw new InvalidOperationException("Bu parçadan kalmadı.");
                    remaining[(int)piece.Type]--;
                    PlacedCount++;
                }
                if (old != TrackPieceType.None)
                {
                    remaining[(int)old]++;
                    PlacedCount--;
                }
            }
            pieces[cell] = piece;
        }

        /// <summary>
        /// Girişten başlayıp bağlı rayları izler. O(kare sayısı).
        /// Dışarıdan girilen yol kendi üstüne dönemez, çünkü her parçanın iki ucu vardır.
        /// </summary>
        /// <param name="exits">Sırayla her parçadan çıkılan kenar; en az CellCount uzunlukta</param>
        /// <param name="breakCell">Yolun koptuğu kare; yol ızgaranın dışına çıktıysa -1</param>
        /// <returns>Bağlı parça sayısı</returns>
        public int Trace(int[] exits, out bool complete, out int breakCell)
        {
            int column = 0, row = EntryRow, side = West, count = 0;
            while (column >= 0 && column < Columns && row >= 0 && row < Rows)
            {
                int cell = row * Columns + column;
                int exit = pieces[cell].ExitFrom(side);
                if (exit < 0)
                {
                    complete = false;
                    breakCell = cell;
                    return count;
                }
                exits[count++] = exit;
                if (exit == 0) row++;
                else if (exit == 1) column++;
                else if (exit == 2) row--;
                else column--;
                side = (exit + 2) % 4;
            }
            complete = column == Columns && row == ExitRow;
            breakCell = -1;
            return count;
        }
    }
}
