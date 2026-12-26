using IronCaravan.Simulation;
using UnityEngine;

/// <summary>Kanyon bulmacasının ızgarası, eldeki parçalar ve ödül.</summary>
[CreateAssetMenu(menuName = "Iron Caravan/Kanyon Bulmacası")]
public class CanyonDefinition : ScriptableObject
{
    [Min(1)] public int columns = 4;
    [Min(1)] public int rows = 3;
    [Tooltip("Trenin girdiği satır; 0 en alttaki (güney)")] public int entryRow = 0;
    [Tooltip("Trenin çıktığı satır")] public int exitRow = 2;
    [Tooltip("Kayalık kareler: x sütun, y satır")] public Vector2Int[] rocks;

    [Header("Eldeki parçalar")]
    public int straights = 4;
    public int curves = 6;

    [Header("Yıldız ve ödül")]
    [Tooltip("Bu kadar veya daha az parça 3 yıldız verir")] public int bestPieceCount = 6;
    [Tooltip("Bu kadar fazla parça bir yıldız düşürür")] [Min(1)] public int piecesPerLostStar = 2;
    [Tooltip("Yıldız başına dolar")] public int moneyPerStar = 20;

    public TrackGrid CreateGrid()
    {
        var blocked = new int[rocks.Length];
        for (int i = 0; i < rocks.Length; i++) blocked[i] = rocks[i].y * columns + rocks[i].x;
        return new TrackGrid(columns, rows, entryRow, exitRow, blocked, straights, curves);
    }
}
