using UnityEngine;

/// <summary>Vagonu manevra sahasında yeni yerine yumuşakça taşır.</summary>
public class WagonSlider : MonoBehaviour
{
    [SerializeField] float moveTime = 0.7f;

    Vector3 from, target;
    float age;

    public bool IsMoving => enabled;

    void Awake() => enabled = false;

    public void MoveTo(Vector3 position)
    {
        if (enabled && position == target) return;
        from = transform.position;
        target = position;
        age = 0f;
        enabled = true;
    }

    /// <summary>Hareketi bırakır; vagon olduğu yerde kalır.</summary>
    public void Cancel() => enabled = false;

    void Update()
    {
        age += Time.deltaTime;
        float t = Mathf.Clamp01(age / moveTime);
        transform.position = Vector3.Lerp(from, target, Mathf.SmoothStep(0f, 1f, t));
        if (t < 1f) return;
        transform.position = target;
        enabled = false;
    }
}
