using System;
using System.Collections.Generic;
using IronCaravan.Simulation;
using NUnit.Framework;

public class CanyonTests
{
    const TrackPieceType S = TrackPieceType.Straight, C = TrackPieceType.Curve;

    // Assets/Data/Kanyon.asset ile aynı: 4x3, giriş alt satır, çıkış üst satır, iki kaya.
    static readonly int[] Rocks = { 1, 10 };
    static TrackGrid DemoGrid() => new TrackGrid(4, 3, 0, 2, Rocks, 4, 6);

    static void Lay(TrackEditHistory history, int cell, TrackPieceType type, int turns)
    {
        history.Execute(new PlacePiece(cell, type));
        for (int i = 0; i < turns; i++) history.Execute(new RotatePiece(cell));
    }

    static void LaySolution(TrackEditHistory history)
    {
        Lay(history, 0, C, 3); // batı-kuzey
        Lay(history, 4, C, 1); // güney-doğu
        Lay(history, 5, S, 0);
        Lay(history, 6, S, 0);
        Lay(history, 7, C, 3); // batı-kuzey
        Lay(history, 11, C, 1); // güney-doğu
    }

    static TrackPiece[] Snapshot(TrackGrid grid)
    {
        var pieces = new TrackPiece[grid.CellCount];
        for (int i = 0; i < pieces.Length; i++) pieces[i] = grid[i];
        return pieces;
    }

    [Test]
    public void Trace_Solution_IsComplete()
    {
        TrackGrid grid = DemoGrid();
        LaySolution(new TrackEditHistory(grid));
        var exits = new int[grid.CellCount];
        int count = grid.Trace(exits, out bool complete, out int breakCell);
        Assert.IsTrue(complete);
        Assert.AreEqual(-1, breakCell);
        Assert.AreEqual(6, count);
        CollectionAssert.AreEqual(new[] { 0, 1, 1, 1, 0, 1 }, new ArraySegment<int>(exits, 0, 6));
        Assert.AreEqual(2, grid.Remaining(S));
        Assert.AreEqual(2, grid.Remaining(C));
    }

    [Test]
    public void Trace_ReportsWhereTrackBreaks()
    {
        TrackGrid grid = DemoGrid();
        var history = new TrackEditHistory(grid);
        var exits = new int[grid.CellCount];
        Assert.AreEqual(0, grid.Trace(exits, out bool complete, out int breakCell));
        Assert.IsFalse(complete);
        Assert.AreEqual(0, breakCell);

        Lay(history, 0, S, 0); // düz gidince kayaya çıkar
        Assert.AreEqual(1, grid.Trace(exits, out complete, out breakCell));
        Assert.AreEqual(1, breakCell);

        Lay(history, 0, C, 2); // güneye, ızgaranın dışına
        Assert.AreEqual(1, grid.Trace(exits, out complete, out breakCell));
        Assert.IsFalse(complete);
        Assert.AreEqual(-1, breakCell);
    }

    [Test]
    public void DemoGrid_ShortestSolution_UsesSixPieces()
    {
        TrackGrid grid = DemoGrid();
        var lengths = new List<int>();
        var visited = new bool[grid.CellCount];
        Walk(grid, 0, 0, visited, 1, lengths);
        lengths.Sort();
        Assert.AreEqual(6, lengths[0]);
        Assert.Greater(lengths.Count, 1, "Daha uzun bir çözüm de olmalı, yoksa yıldızın anlamı kalmaz.");
    }

    static void Walk(TrackGrid grid, int column, int row, bool[] visited, int count, List<int> lengths)
    {
        if (column == grid.Columns && row == grid.ExitRow) lengths.Add(count - 1);
        if (column < 0 || row < 0 || column >= grid.Columns || row >= grid.Rows) return;
        int cell = row * grid.Columns + column;
        if (visited[cell] || grid.IsBlocked(cell)) return;
        visited[cell] = true;
        Walk(grid, column + 1, row, visited, count + 1, lengths);
        Walk(grid, column - 1, row, visited, count + 1, lengths);
        Walk(grid, column, row + 1, visited, count + 1, lengths);
        Walk(grid, column, row - 1, visited, count + 1, lengths);
        visited[cell] = false;
    }

    [Test]
    public void History_Undo200Steps_RestoresEmptyGrid_AndRedoRepeats()
    {
        TrackGrid grid = DemoGrid();
        var history = new TrackEditHistory(grid);
        var random = new Random(7);
        int steps = 0;
        while (steps < 200)
        {
            int cell = random.Next(grid.CellCount);
            if (grid.IsBlocked(cell)) continue;
            TrackPieceType type = random.Next(2) == 0 ? S : C;
            if (grid[cell].Type == TrackPieceType.None || random.Next(4) == 0)
            {
                if (grid[cell].Type == type || grid.Remaining(type) == 0) continue;
                history.Execute(new PlacePiece(cell, type));
            }
            else if (random.Next(3) == 0) history.Execute(new RemovePiece(cell));
            else history.Execute(new RotatePiece(cell));
            steps++;
        }
        TrackPiece[] final = Snapshot(grid);

        for (int i = 0; i < 200; i++) Assert.IsTrue(history.Undo());
        Assert.IsFalse(history.Undo());
        CollectionAssert.AreEqual(Snapshot(DemoGrid()), Snapshot(grid));
        Assert.AreEqual(0, grid.PlacedCount);
        Assert.AreEqual(4, grid.Remaining(S));
        Assert.AreEqual(6, grid.Remaining(C));

        for (int i = 0; i < 200; i++) Assert.IsTrue(history.Redo());
        CollectionAssert.AreEqual(final, Snapshot(grid));
    }

    [Test]
    public void History_NewEdit_ClearsRedo()
    {
        var history = new TrackEditHistory(DemoGrid());
        history.Execute(new PlacePiece(0, S));
        history.Undo();
        Assert.IsTrue(history.CanRedo);
        history.Execute(new PlacePiece(4, C));
        Assert.IsFalse(history.CanRedo);
        Assert.IsFalse(history.Redo());
    }

    [Test]
    public void Grid_RejectsRocksAndMissingPieces()
    {
        TrackGrid grid = DemoGrid();
        var history = new TrackEditHistory(grid);
        Assert.Throws<InvalidOperationException>(() => history.Execute(new PlacePiece(1, S)));
        foreach (int cell in new[] { 0, 2, 3, 4 }) history.Execute(new PlacePiece(cell, S));
        Assert.Throws<InvalidOperationException>(() => history.Execute(new PlacePiece(5, S)));
        Assert.AreEqual(4, grid.PlacedCount);
    }

    [Test]
    public void RailPath_IsContinuous_AndEndsWhereItShould()
    {
        var path = new RailPath(4, -10f, 6f, 1f, 0f);
        path.AddStraight(10f);
        path.AddTurn(true, 6f);  // (6, 12) kuzeye
        path.AddTurn(false, 6f); // (12, 18) doğuya
        path.AddStraight(12f);   // (24, 18)
        path.Sample(path.Length, out float x, out float z);
        Assert.AreEqual(24f, x, 0.001f);
        Assert.AreEqual(18f, z, 0.001f);
        path.Sample(-5f, out x, out z);
        Assert.AreEqual(-15f, x, 0.001f);

        path.Sample(-5f, out float px, out float pz);
        for (float d = -4.9f; d < path.Length + 5f; d += 0.1f)
        {
            path.Sample(d, out x, out z);
            float dx = x - px, dz = z - pz;
            Assert.AreEqual(0.1f, (float)Math.Sqrt(dx * dx + dz * dz), 0.002f);
            px = x;
            pz = z;
        }
    }

    [TestCase(true, 1f)]
    [TestCase(false, -1f)]
    public void RailPath_PartialTurn_IsContinuous(bool left, float sign)
    {
        const float angle = (float)(Math.PI / 6.0); // 30 derece
        var path = new RailPath(3, 0f, 0f, 1f, 0f);
        path.AddStraight(10f);
        path.AddTurn(left, 20f, angle);
        path.AddStraight(10f);
        path.Sample(10f + 20f * angle, out float x, out float z);
        Assert.AreEqual(20f, x, 0.001f);
        Assert.AreEqual(sign * 2.679f, z, 0.001f);
        path.Sample(path.Length, out x, out z);
        Assert.AreEqual(28.660f, x, 0.001f);
        Assert.AreEqual(sign * 7.679f, z, 0.001f);

        path.Sample(0f, out float px, out float pz);
        for (float d = 0.1f; d < path.Length + 5f; d += 0.1f)
        {
            path.Sample(d, out x, out z);
            Assert.AreEqual(0.1f, (float)Math.Sqrt((x - px) * (x - px) + (z - pz) * (z - pz)), 0.002f);
            px = x;
            pz = z;
        }
    }

    [TestCase(5, 3)]
    [TestCase(6, 3)]
    [TestCase(7, 2)]
    [TestCase(8, 2)]
    [TestCase(9, 1)]
    [TestCase(20, 1)]
    public void Stars_DropWithExtraPieces(int used, int expected)
    {
        Assert.AreEqual(expected, StarRating.Rate(used, 6, 2));
    }

    [Test]
    public void Approach_WithAcceleration_StartsSlowAndStopsExactly()
    {
        var approach = new StationApproach(40f, 8f, 4f, 3f);
        float travelled = 0f, first = approach.Step(0.02f);
        travelled += first * 0.02f;
        Assert.AreEqual(0.06f, first, 0.001f);
        for (int i = 0; i < 2000 && !approach.Finished; i++) travelled += approach.Step(0.02f) * 0.02f;
        Assert.IsTrue(approach.Finished);
        Assert.AreEqual(40f, travelled, 0.01f);
    }
}
