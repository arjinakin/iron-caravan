using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    /// <summary>Izgarada geri alınabilen bir işlem (Command deseni).</summary>
    public interface ITrackCommand
    {
        void Do(TrackGrid grid);
        void Undo(TrackGrid grid);
    }

    public sealed class PlacePiece : ITrackCommand
    {
        readonly int cell;
        readonly TrackPiece piece;
        TrackPiece previous;

        public PlacePiece(int cell, TrackPieceType type)
        {
            this.cell = cell;
            piece = new TrackPiece(type, 0);
        }

        public void Do(TrackGrid grid)
        {
            previous = grid[cell];
            grid.Set(cell, piece);
        }

        public void Undo(TrackGrid grid) => grid.Set(cell, previous);
    }

    public sealed class RotatePiece : ITrackCommand
    {
        readonly int cell;
        TrackPiece previous;

        public RotatePiece(int cell) { this.cell = cell; }

        public void Do(TrackGrid grid)
        {
            previous = grid[cell];
            grid.Set(cell, previous.Rotated);
        }

        public void Undo(TrackGrid grid) => grid.Set(cell, previous);
    }

    public sealed class RemovePiece : ITrackCommand
    {
        readonly int cell;
        TrackPiece previous;

        public RemovePiece(int cell) { this.cell = cell; }

        public void Do(TrackGrid grid)
        {
            previous = grid[cell];
            grid.Set(cell, default);
        }

        public void Undo(TrackGrid grid) => grid.Set(cell, previous);
    }

    /// <summary>
    /// Geri al / yinele: iki yığın. Execute, Undo ve Redo O(1);
    /// yeni işlem yinele yığınını temizler (temizleme O(yinelenecek işlem sayısı)).
    /// </summary>
    public sealed class TrackEditHistory
    {
        readonly TrackGrid grid;
        readonly ArrayStack<ITrackCommand> undo = new ArrayStack<ITrackCommand>(32);
        readonly ArrayStack<ITrackCommand> redo = new ArrayStack<ITrackCommand>(32);

        public bool CanUndo => undo.Count > 0;
        public bool CanRedo => redo.Count > 0;

        public TrackEditHistory(TrackGrid grid) { this.grid = grid; }

        public void Execute(ITrackCommand command)
        {
            command.Do(grid);
            undo.Push(command);
            redo.Clear();
        }

        public bool Undo()
        {
            if (!CanUndo) return false;
            ITrackCommand command = undo.Pop();
            command.Undo(grid);
            redo.Push(command);
            return true;
        }

        public bool Redo()
        {
            if (!CanRedo) return false;
            ITrackCommand command = redo.Pop();
            command.Do(grid);
            undo.Push(command);
            return true;
        }
    }
}
