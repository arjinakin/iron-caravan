using IronCaravan.Simulation;
using UnityEngine;

/// <summary>Kayanın görüntüsü: düşer, yolu kapatır, kenara yuvarlanır. Yeri biliniyorsa raya işaret koyar.</summary>
public class RockView : MonoBehaviour
{
    [SerializeField] Transform rock;
    [Tooltip("Durulması gereken yeri gösteren kırmızı işaret")] [SerializeField] Transform marker;
    [SerializeField] float dropHeight = 16f;
    [Tooltip("Ray üstünde dururken merkezinin yüksekliği")] [SerializeField] float restHeight = 1.3f;
    [SerializeField] float rollDistance = 6f;
    [Tooltip("İşaret kayadan kaç metre önde")] [SerializeField] float markerLead = 6f;

    void Awake()
    {
        rock.gameObject.SetActive(false);
        marker.gameObject.SetActive(false);
    }

    public void Refresh(RockFall fall, PrototypeTrain train)
    {
        bool visible = fall.State != RockState.Waiting;
        if (rock.gameObject.activeSelf != visible) rock.gameObject.SetActive(visible);
        bool marked = fall.Known && fall.State != RockState.Gone;
        if (marker.gameObject.activeSelf != marked) marker.gameObject.SetActive(marked);
        if (marked) marker.position = train.PointAt(fall.Position - markerLead) + Vector3.up * 0.12f;
        if (!visible) return;

        float drop = fall.State == RockState.Falling ? 1f - Mathf.Clamp01(fall.Age / RockFall.FallTime) : 0f;
        float roll = fall.State == RockState.Rolling ? Mathf.Clamp01(fall.Age / RockFall.RollTime)
            : fall.State == RockState.Gone ? 1f : 0f;
        // Kameraya doğru (-z) yuvarlanır, trenin arkasında kaybolmaz.
        rock.position = train.PointAt(fall.Position)
            + new Vector3(0f, restHeight + drop * dropHeight, -roll * rollDistance);
        rock.rotation = Quaternion.Euler(-roll * 270f, 25f, 10f);
    }
}
