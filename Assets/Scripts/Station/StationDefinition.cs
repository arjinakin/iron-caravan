using System;
using IronCaravan.Simulation;
using UnityEngine;

[CreateAssetMenu(menuName = "Iron Caravan/İstasyon Tanımı")]
public class StationDefinition : ScriptableObject
{
    [Serializable]
    public struct PassengerEntry
    {
        public string name;
        [Tooltip("Varışta ödeyeceği ücret")] public int fare;
        [Tooltip("Sabrı, saniye")] public float patience;
        public Color color;

        public Passenger Create(bool isVip) => new Passenger(name, fare, patience, isVip);
    }

    [Serializable]
    public struct StockEntry
    {
        public TradeGoodDefinition good;
        public int amount;
    }

    public string displayName;
    [Tooltip("Perona geliş sırasıyla")] public PassengerEntry[] passengers;
    [Tooltip("Sıranın önüne geçen özel yolcu")] public PassengerEntry vip;
    public StockEntry[] stock;
    [TextArea] public string[] telegrams;
}
