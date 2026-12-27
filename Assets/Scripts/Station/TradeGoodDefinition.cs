using IronCaravan.Simulation;
using UnityEngine;

[CreateAssetMenu(menuName = "Iron Caravan/Mal Tanımı")]
public class TradeGoodDefinition : ScriptableObject
{
    public string displayName;
    [Min(1)] public int weight = 1;
    public int buyPrice = 5;
    public int sellPrice = 10;
    public Rarity rarity;

    public TradeGood Create() => new TradeGood(displayName, weight, buyPrice, sellPrice, rarity);
}
