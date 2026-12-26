using UnityEngine;

[CreateAssetMenu(menuName = "Iron Caravan/Vagon Tanımı")]
public class WagonDefinition : ScriptableObject
{
    public string id;
    public string displayName;
    [Tooltip("Ton")] public float weight = 20f;
    [Tooltip("Metre")] public float length = 5f;

    [Header("Tür")]
    [Tooltip("Açıksa kapasite yük değil koltuk sayısıdır")] public bool carriesPassengers;
    [Tooltip("Açıksa hep takılıdır, çıkarılamaz")] public bool fixedToTrain;

    [Header("Kapasite ve geliştirme")]
    public int baseCapacity = 20;
    [Tooltip("Her geliştirmede eklenen kapasite")] public int capacityStep = 5;
    [Tooltip("İlk geliştirmenin fiyatı, dolar")] public int baseCost = 100;
    [Tooltip("Her geliştirmede fiyata eklenen tutar")] public int costStep = 50;
}
