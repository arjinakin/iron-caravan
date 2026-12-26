using IronCaravan.Simulation;
using UnityEngine;

/// <summary>Bozkır bölümünün ayarları: iki saldırı, taret ve fırtına.</summary>
[CreateAssetMenu(menuName = "Iron Caravan/Bozkır Tanımı")]
public class SteppeDefinition : ScriptableObject
{
    [Tooltip("Savunmasız yakalanılan saldırı")] public RaidSettings firstRaid;
    [Tooltip("Taret takıldıktan sonraki saldırı")] public RaidSettings secondRaid;

    [Header("Taret")]
    [Tooltip("Metre")] public float turretRange = 25f;
    [Tooltip("İki atış arası, saniye")] public float turretReload = 1.5f;
    [Tooltip("Yeni hedefe dönme süresi, saniye")] public float turretAim = 0.3f;

    [Header("Fırtına")]
    [Tooltip("Haydutlar bittikten kaç saniye sonra başlar")] public float stormDelay = 3f;
    [Tooltip("Yol ayrımından Manevra'ya giden hatlar")] public RouteMapDefinition stormMap;
    [Tooltip("Fırtınanın yavaşlattığı hattın haritadaki sırası")] public int stormLine;
    [Tooltip("O hattın fırtınadaki süresi, dakika")] public float stormMinutes = 12f;
    [Tooltip("Fırtınalı hatta trenin en yüksek hızı, m/s")] public float stormTopSpeed = 7f;
    [Tooltip("İki şimşek arası, saniye")] public float lightningInterval = 6f;

    [Header("Kaya")]
    [Tooltip("Yeri bilinen kaya, tren kaç metre yaklaşınca yuvarlansın")] public float rockWarnDistance = 45f;
    [Tooltip("Tren durduktan kaç saniye sonra kenara yuvarlansın")] public float rockClearDelay = 3f;
    [Tooltip("Geri sarma normal akışın kaç katı hızlı")] public float rewindSpeed = 2.5f;
}
