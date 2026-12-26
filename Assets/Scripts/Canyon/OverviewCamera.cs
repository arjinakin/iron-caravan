using System.Collections;
using UnityEngine;

/// <summary>
/// Kamerayı takipten ayırıp ızgarayı yukarıdan gösterir, sonra takibe geri verir.
/// Uzaklığı ekran oranına göre hesaplar; ızgara her telefonda düğmelerin üstünde kalır.
/// </summary>
[RequireComponent(typeof(Camera), typeof(PrototypeFollowCamera))]
public class OverviewCamera : MonoBehaviour
{
    [Tooltip("Görünmesi gereken alanın ortası")] [SerializeField] Vector3 areaCenter;
    [Tooltip("Alanın genişliği (x) ve derinliği (z), metre")] [SerializeField] Vector2 areaSize;
    [Tooltip("Aşağı bakış açısı, derece")] [SerializeField] float pitch = 62f;
    [SerializeField] float moveTime = 1.2f;

    [Header("Ekranda kullanılacak bölge (-1 alt/sol, 1 üst/sağ)")]
    [SerializeField] float bottom = -0.62f;
    [SerializeField] float top = 0.78f;
    [SerializeField] float side = 0.94f;

    const int SearchSteps = 24;
    const float MinDistance = 10f, MaxDistance = 400f;

    Camera view;
    PrototypeFollowCamera follow;
    Quaternion followRotation;
    Coroutine move;

    void Awake()
    {
        view = GetComponent<Camera>();
        follow = GetComponent<PrototypeFollowCamera>();
        followRotation = transform.rotation;
    }

    public void ShowOverview()
    {
        follow.enabled = false;
        Quaternion rotation = Quaternion.Euler(pitch, 0f, 0f);
        Move(FindPosition(rotation), rotation, true);
    }

    public void ReturnToTrain()
    {
        follow.enabled = true;
        Move(Vector3.zero, followRotation, false);
    }

    void Move(Vector3 position, Quaternion rotation, bool movePosition)
    {
        if (move != null) StopCoroutine(move);
        move = StartCoroutine(MoveRoutine(position, rotation, movePosition));
    }

    IEnumerator MoveRoutine(Vector3 position, Quaternion rotation, bool movePosition)
    {
        Vector3 fromPosition = transform.position;
        Quaternion fromRotation = transform.rotation;
        for (float t = 0f; t < 1f;)
        {
            t = Mathf.Min(1f, t + Time.deltaTime / moveTime);
            float eased = Mathf.SmoothStep(0f, 1f, t);
            if (movePosition) transform.position = Vector3.Lerp(fromPosition, position, eased);
            transform.rotation = Quaternion.Slerp(fromRotation, rotation, eased);
            yield return null;
        }
        move = null;
    }

    /// <summary>Alanın dört köşesi bölgeye sığan en yakın yeri ikili aramayla bulur.</summary>
    Vector3 FindPosition(Quaternion rotation)
    {
        float near = MinDistance, far = MaxDistance;
        for (int i = 0; i < SearchSteps; i++)
        {
            float middle = (near + far) * 0.5f;
            if (Fits(rotation, middle, out _)) far = middle;
            else near = middle;
        }
        Fits(rotation, far, out float shift);
        return areaCenter - rotation * Vector3.forward * far + rotation * Vector3.up * shift;
    }

    bool Fits(Quaternion rotation, float distance, out float shift)
    {
        float tanY = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float tanX = tanY * view.aspect;
        // Alanın yakın ve uzak kenarı; yanlar simetrik olduğu için tek taraf yeter.
        Quaternion inverse = Quaternion.Inverse(rotation);
        Vector3 nearEdge = inverse * new Vector3(areaSize.x * 0.5f, 0f, -areaSize.y * 0.5f);
        Vector3 farEdge = inverse * new Vector3(areaSize.x * 0.5f, 0f, areaSize.y * 0.5f);
        float nearDepth = distance + nearEdge.z, farDepth = distance + farEdge.z;
        shift = 0f;
        if (nearDepth <= 1f) return false;

        // Alt kenarı bölgenin altına oturtur.
        shift = nearEdge.y - bottom * nearDepth * tanY;
        float farY = (farEdge.y - shift) / (farDepth * tanY);
        float nearX = nearEdge.x / (nearDepth * tanX);
        return farY <= top && nearX <= side;
    }
}
