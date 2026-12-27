using UnityEngine;

/// <summary>Bir pazarın malları ve orada gelen telgraf.</summary>
[CreateAssetMenu(menuName = "Iron Caravan/Pazar Tanımı")]
public class MarketDefinition : ScriptableObject
{
    public string displayName;
    [Tooltip("Tablodaki ilk sırasıyla")] public TradeGoodDefinition[] goods;
    [TextArea] public string[] telegrams;
}
