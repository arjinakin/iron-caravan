using UnityEngine;

/// <summary>GEÇİCİ atlı haydut modeli: dörtnala gider, vurulunca haydut attan düşer ve at uzaklaşır.</summary>
public class BanditView : MonoBehaviour
{
    [SerializeField] Transform horse;
    [SerializeField] Transform rider;
    [SerializeField] float gallopRate = 14f;
    [SerializeField] float gallopHeight = 0.25f;
    [Tooltip("Düştükten sonra görünme süresi, saniye")] [SerializeField] float fallDuration = 1.4f;
    [SerializeField] float dustInterval = 0.18f;

    Vector3 riderRest;
    float phase, fallAge, nextDust;
    bool falling;

    /// <summary>Hedef alınacak yer.</summary>
    public Vector3 Chest => rider.position + Vector3.up * 0.4f;
    public bool FallFinished => falling && fallAge >= fallDuration;

    void Awake() => riderRest = rider.localPosition;

    public void Appear(float startPhase)
    {
        phase = startPhase;
        falling = false;
        nextDust = 0f;
        rider.localPosition = riderRest;
        rider.localRotation = Quaternion.identity;
        horse.localPosition = Vector3.zero;
        horse.localRotation = Quaternion.identity;
        gameObject.SetActive(true);
    }

    /// <returns>Bu karede toz çıkmalı mı</returns>
    public bool Ride(Vector3 position, Quaternion rotation, float deltaTime)
    {
        phase += gallopRate * deltaTime;
        transform.SetPositionAndRotation(position + Vector3.up * (Mathf.Abs(Mathf.Sin(phase)) * gallopHeight), rotation);
        nextDust -= deltaTime;
        if (nextDust > 0f) return false;
        nextDust = dustInterval;
        return true;
    }

    public void Fall()
    {
        falling = true;
        fallAge = 0f;
        Vector3 ground = transform.position;
        ground.y = 0f;
        transform.position = ground;
    }

    public bool IsFalling => falling;

    /// <summary>Haydut yana devrilir, at koşup gider.</summary>
    public void TickFall(float deltaTime)
    {
        fallAge += deltaTime;
        float t = Mathf.Clamp01(fallAge / 0.5f);
        rider.localPosition = Vector3.Lerp(riderRest, new Vector3(1.3f, 0.3f, -0.8f), t);
        rider.localRotation = Quaternion.Euler(0f, 0f, -90f * t);
        horse.localRotation = Quaternion.Euler(0f, 35f * t, 0f);
        horse.localPosition += horse.localRotation * Vector3.forward * (12f * deltaTime);
    }

    public void Hide() => gameObject.SetActive(false);
}
