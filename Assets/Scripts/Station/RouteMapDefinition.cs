using System;
using IronCaravan.Simulation;
using UnityEngine;

[CreateAssetMenu(menuName = "Iron Caravan/Rota Haritası")]
public class RouteMapDefinition : ScriptableObject
{
    [Serializable]
    public struct Stop
    {
        public string name;
        [Tooltip("Harita panelindeki yeri, piksel")] public Vector2 position;
    }

    [Serializable]
    public struct Line
    {
        public int from, to;
        public float minutes;
        public int cost;
    }

    public Stop[] stops;
    public Line[] lines;
    public int start;
    public int destination;
    [Tooltip("Demoda onaylanabilen tek rota, durak numaralarıyla")] public int[] openRoute;

    public RoutePlanner CreatePlanner()
    {
        var result = new RouteLine[lines.Length];
        for (int i = 0; i < lines.Length; i++)
            result[i] = new RouteLine(lines[i].from, lines[i].to, lines[i].minutes, lines[i].cost);
        return new RoutePlanner(stops.Length, result);
    }

    public bool IsOpen(Route route)
    {
        if (route.Stops.Length != openRoute.Length) return false;
        for (int i = 0; i < openRoute.Length; i++)
            if (route.Stops[i] != openRoute[i]) return false;
        return true;
    }
}
