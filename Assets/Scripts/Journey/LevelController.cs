using IronCaravan.Simulation;
using UnityEngine;

/// <summary>Bir bölümün akışını yöneten sınıfların ortak tabanı.</summary>
public abstract class LevelController : MonoBehaviour
{
    /// <summary>Tren daha yoldayken sefer bilgisini alır.</summary>
    public abstract void Prepare(JourneyState journey);
}
