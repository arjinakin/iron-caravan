using UnityEngine;

/// <summary>Hedefi sabit bir açıdan yumuşak biçimde takip eder.</summary>
public class PrototypeFollowCamera : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] Vector3 offset = new Vector3(0f, 14f, -20f);
    [SerializeField] float smoothTime = 0.3f;
    [Tooltip("Geniş açı: trenin arkası da görünsün diye geri çekilir (haydut saldırısı)")]
    [SerializeField] Vector3 wideOffset = new Vector3(-14f, 18f, -25.7f);
    [Tooltip("Geniş açıya geçme ve geri dönme süresi, saniye")] [SerializeField] float wideTime = 2.5f;
    [Tooltip("Açıksa kamera hedef bu x değerine gelene kadar orada bekler; tren ekrana yandan girer")]
    [SerializeField] bool waitForTarget;
    [SerializeField] float waitX;

    [Tooltip("Önceki sahnenin kamera açısından bu sahneninkine geçme süresi, saniye")]
    [SerializeField] float resumeTime = 4f;

    Vector3 velocity;
    CameraPose resumed;
    Quaternion ownRotation;
    float resumeLeft; // 1: önceki sahnenin açısı, 0: kendi açısı
    float lookAhead, lookAheadGoal;
    float wide; // 0: normal açı, 1: geniş açı

    /// <summary>true iken geniş açıya geçer, false olunca normal açıya döner.</summary>
    public bool Wide { get; set; }

    /// <summary>Kamerayı +x yönünde ileri kaydırır; trenin önündeki yol daha çok görünür.</summary>
    public void LookAhead(float metres) => lookAheadGoal = metres;

    /// <summary>Sahne değişirken kameranın halini verir.</summary>
    public CameraPose Capture() => new CameraPose
    {
        FromTarget = transform.position - target.position,
        Offset = Goal() - target.position,
        Velocity = velocity,
        Rotation = transform.rotation
    };

    /// <summary>Önceki sahnenin kamerası gibi başlar, yavaşça bu sahnenin açısına geçer.</summary>
    public void Resume(CameraPose pose)
    {
        waitForTarget = false;
        resumed = pose;
        resumeLeft = 1f;
        ownRotation = transform.rotation;
        velocity = pose.Velocity;
        transform.SetPositionAndRotation(target.position + pose.FromTarget, pose.Rotation);
    }

    /// <summary>Kamerayı beklemeden hedefin yanına koyar.</summary>
    public void SnapToTarget()
    {
        velocity = Vector3.zero;
        transform.position = Goal();
    }

    Vector3 Goal()
    {
        Vector3 goal = target.position;
        if (waitForTarget) goal.x = Mathf.Max(goal.x, waitX);
        goal.x += lookAhead;
        Vector3 own = Vector3.Lerp(offset, wideOffset, Mathf.SmoothStep(0f, 1f, wide));
        return goal + Vector3.Lerp(own, resumed.Offset, Mathf.SmoothStep(0f, 1f, resumeLeft));
    }

    void LateUpdate()
    {
        if (target == null) return;
        if (resumeLeft > 0f)
        {
            resumeLeft = Mathf.Max(0f, resumeLeft - Time.deltaTime / resumeTime);
            transform.rotation = Quaternion.Slerp(ownRotation, resumed.Rotation, Mathf.SmoothStep(0f, 1f, resumeLeft));
        }
        wide = Mathf.MoveTowards(wide, Wide ? 1f : 0f, Time.deltaTime / wideTime);
        lookAhead = Mathf.MoveTowards(lookAhead, lookAheadGoal, 8f * Time.deltaTime);
        transform.position = Vector3.SmoothDamp(transform.position, Goal(), ref velocity, smoothTime);
    }
}
