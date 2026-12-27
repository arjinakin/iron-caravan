using UnityEngine;

/// <summary>Taret vagonunun üstü: hedefe döner, ateş edince namlu parlar ve mermi izi görünür.</summary>
public class TurretView : MonoBehaviour
{
    [Tooltip("Yana dönen kısım; ileri yönü namlunun baktığı yön")] [SerializeField] Transform pivot;
    [SerializeField] Transform muzzle;
    [SerializeField] GameObject flash;
    [Tooltip("Boyu z ekseninde 1 metre olan ince kutu")] [SerializeField] Transform tracer;
    [SerializeField] float turnSpeed = 540f;
    [SerializeField] float flashTime = 0.08f;

    float flashLeft;

    void Awake() => ShowShot(false);

    public void AimAt(Vector3 point, float deltaTime)
    {
        Vector3 direction = point - pivot.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.01f) return;
        pivot.rotation = Quaternion.RotateTowards(pivot.rotation, Quaternion.LookRotation(direction), turnSpeed * deltaTime);
    }

    public void Fire(Vector3 point)
    {
        AimAt(point, 1f);
        Vector3 path = point - muzzle.position;
        tracer.SetPositionAndRotation(muzzle.position + path * 0.5f, Quaternion.LookRotation(path));
        Vector3 scale = tracer.localScale;
        scale.z = path.magnitude;
        tracer.localScale = scale;
        flashLeft = flashTime;
        GameAudio.Play(GameSound.TaretAtis);
        ShowShot(true);
    }

    void Update()
    {
        if (flashLeft <= 0f) return;
        flashLeft -= Time.deltaTime;
        if (flashLeft <= 0f) ShowShot(false);
    }

    void ShowShot(bool visible)
    {
        flash.SetActive(visible);
        tracer.gameObject.SetActive(visible);
    }
}
