using IronCaravan.Simulation;
using UnityEngine;

/// <summary>
/// Kayanın görüntüsü: tepede bekler, patikadan aşağı yuvarlanır, rayda durur, sonra öbür yana yuvarlanır.
/// Patika bir tepe parçasıdır; rayda kayanın duracağı noktaya yerleştirilir.
/// </summary>
public class RockView : MonoBehaviour
{
    [Tooltip("Tepe ve patika; başlangıç noktası rayda kayanın duracağı yer")] [SerializeField] Transform slope;
    [Tooltip("Kayanın merkezinin izlediği yol: tepeden raya")] [SerializeField] Transform[] pathPoints;
    [SerializeField] Transform rock;
    [Tooltip("Durulması gereken yeri gösteren kırmızı işaret")] [SerializeField] Transform marker;
    [Tooltip("Raydan kalkınca kaç metre öteye yuvarlansın")] [SerializeField] float leaveDistance = 7f;
    [Tooltip("İşaret kayadan kaç metre önde")] [SerializeField] float markerLead = 6f;

    float[] lengths; // yolun başından her noktaya kadar, metre
    Vector3 direction, rollAxis;

    float PathLength => lengths[lengths.Length - 1];

    void Awake()
    {
        slope.gameObject.SetActive(false);
        rock.gameObject.SetActive(false);
        marker.gameObject.SetActive(false);
    }

    /// <summary>Tepeyi seçilen hattın yanına koyar.</summary>
    public void Place(Vector3 railPoint)
    {
        slope.position = railPoint;
        slope.gameObject.SetActive(true);
        rock.gameObject.SetActive(true);
        lengths = new float[pathPoints.Length];
        for (int i = 1; i < pathPoints.Length; i++)
            lengths[i] = lengths[i - 1] + Vector3.Distance(pathPoints[i - 1].position, pathPoints[i].position);
        direction = Vector3.ProjectOnPlane(pathPoints[pathPoints.Length - 1].position - pathPoints[0].position, Vector3.up).normalized;
        rollAxis = Vector3.Cross(Vector3.up, direction);
    }

    public void Refresh(RockFall fall, PrototypeTrain train)
    {
        bool marked = fall.Known && fall.State != RockState.Gone;
        if (marker.gameObject.activeSelf != marked) marker.gameObject.SetActive(marked);
        if (marked) marker.position = train.PointAt(fall.Position - markerLead) + Vector3.up * 0.12f;

        float rolled = fall.Travel * PathLength;
        Vector3 position = PointAt(rolled);
        float leaving = fall.State == RockState.Leaving ? Mathf.SmoothStep(0f, 1f, fall.Age / RockFall.LeaveTime)
            : fall.State == RockState.Gone ? 1f : 0f;
        rolled += leaving * leaveDistance;
        rock.position = position + direction * (leaving * leaveDistance);
        // Kaymadan yuvarlanma: gidilen yol / yarıçap kadar döner.
        rock.rotation = Quaternion.AngleAxis(rolled / RockFall.Radius * Mathf.Rad2Deg, rollAxis);
    }

    Vector3 PointAt(float distance)
    {
        int i = 1;
        while (i < lengths.Length - 1 && lengths[i] < distance) i++;
        return Vector3.Lerp(pathPoints[i - 1].position, pathPoints[i].position,
            Mathf.InverseLerp(lengths[i - 1], lengths[i], distance));
    }
}
