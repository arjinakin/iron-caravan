using UnityEngine;

/// <summary>
/// Aracın tekerleklerini gittiği yola göre döndürür. Aracı kimin taşıdığı önemli değildir:
/// trende, kopmuşken veya tek başına gelirken de kendi yerinin ne kadar değiştiğine bakar.
/// </summary>
public class WheelSpin : MonoBehaviour
{
    [Tooltip("Dingiller; merkezleri tekerleğin ortasında, eksenleri x")] [SerializeField] Transform[] axles;

    const float LongestStep = 5f; // bir karede bundan uzağa giden araç yuvarlanmadı, yeri değiştirildi, metre

    Vector3 lastPosition;

    void OnEnable() => lastPosition = transform.position;

    void LateUpdate()
    {
        Vector3 position = transform.position;
        float path = Vector3.Dot(position - lastPosition, transform.forward); // yana kayma tekerleği döndürmez
        lastPosition = position;
        if (path == 0f || Mathf.Abs(path) > LongestStep) return;
        foreach (Transform axle in axles)
        {
            float radius = axle.localPosition.y; // dingilin raydan yüksekliği
            axle.Rotate(path / radius * Mathf.Rad2Deg, 0f, 0f, Space.Self);
        }
    }
}
