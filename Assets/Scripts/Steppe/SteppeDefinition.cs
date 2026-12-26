using IronCaravan.Simulation;
using UnityEngine;

/// <summary>Bozkır bölümünün ayarları: iki saldırı ve taret.</summary>
[CreateAssetMenu(menuName = "Iron Caravan/Bozkır Tanımı")]
public class SteppeDefinition : ScriptableObject
{
    [Tooltip("Savunmasız yakalanılan saldırı")] public RaidSettings firstRaid;
    [Tooltip("Taret takıldıktan sonraki saldırı")] public RaidSettings secondRaid;

    [Header("Taret")]
    [Tooltip("Metre")] public float turretRange = 25f;
    [Tooltip("İki atış arası, saniye")] public float turretReload = 1.5f;
    [Tooltip("Yeni hedefe dönme süresi, saniye")] public float turretAim = 0.3f;
}
