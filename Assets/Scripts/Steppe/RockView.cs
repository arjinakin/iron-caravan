using IronCaravan.Simulation;
using UnityEngine;

/// <summary>
/// Düşen kayanın görüntüsü: büyük kayanın tepesinde bekler, düşer, seker, rayı geçip yuvarlanarak gider.
/// Büyük kaya, seçilen hattın yanına yerleştirilir. Yolun kenarında uyarı levhası vardır.
/// </summary>
public class RockView : MonoBehaviour
{
    [Tooltip("Kayanın düştüğü büyük kaya; başlangıç noktası rayda kayanın geçeceği yer")] [SerializeField] Transform cliff;
    [SerializeField] Transform rock;
    [Tooltip("Durulması gereken yeri gösteren kırmızı işaret")] [SerializeField] Transform marker;
    [Tooltip("İşaret kayadan kaç metre önde")] [SerializeField] float markerLead = 6f;
    [Tooltip("\"Kaya düşebilir\" levhası")] [SerializeField] Transform sign;
    [Tooltip("Levha kayadan kaç metre önde")] [SerializeField] float signLead = 45f;
    [Tooltip("Levha rayın kaç metre yanında")] [SerializeField] float signAside = 5.5f;

    Vector3 railPoint;

    void Awake()
    {
        cliff.gameObject.SetActive(false);
        rock.gameObject.SetActive(false);
        marker.gameObject.SetActive(false);
        sign.gameObject.SetActive(false);
    }

    /// <summary>Büyük kayayı ve levhayı seçilen hattın yanına koyar.</summary>
    public void Place(RockFall fall, PrototypeTrain train)
    {
        railPoint = train.PointAt(fall.Position);
        cliff.position = railPoint;
        sign.position = train.PointAt(fall.Position - signLead) + Vector3.forward * signAside;
        marker.position = train.PointAt(fall.Position - markerLead) + Vector3.up * 0.12f;
        cliff.gameObject.SetActive(true);
        sign.gameObject.SetActive(true);
        Refresh(fall);
    }

    public void Refresh(RockFall fall)
    {
        SetActive(marker, fall.Known && !fall.Crossed);
        SetActive(rock, fall.State != RockState.Gone);
        rock.position = railPoint + new Vector3(0f, fall.Height + RockFall.Radius, fall.Across);
        // Gidilen yol / yarıçap kadar döner.
        float turned = (RockFall.StartAcross - fall.Across) / RockFall.Radius * Mathf.Rad2Deg;
        rock.rotation = Quaternion.AngleAxis(turned, Vector3.left);
    }

    static void SetActive(Transform item, bool active)
    {
        if (item.gameObject.activeSelf != active) item.gameObject.SetActive(active);
    }
}
