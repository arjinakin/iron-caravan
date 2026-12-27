using UnityEngine;

/// <summary>
/// Hedefi sabit bir açıdan yumuşak biçimde takip eder. Trenin boyuna göre geri çekilir ve kayar:
/// bağlı vagonların hepsi, virajda bile, ekranda kalır.
/// </summary>
public class PrototypeFollowCamera : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] Vector3 offset = new Vector3(0f, 14f, -20f);
    [SerializeField] float smoothTime = 0.3f;

    [Header("Bütün tren ekranda kalsın (metre)")]
    [Tooltip("Son vagonun arkasında kalan boşluk")] [SerializeField] float backMargin = 3f;
    [Tooltip("Lokomotifin önünde görünen yol")] [SerializeField] float aheadMargin = 18f;
    [Tooltip("Ekranın bu kadarı kullanılır: 1 tamamı")] [SerializeField] float usedWidth = 0.97f, usedHeight = 0.85f;
    [Tooltip("Vagon eklenince veya ayrılınca yeni açıya geçme süresi, saniye")] [SerializeField] float fitTime = 0.8f;

    [Header("Geniş açı (haydut saldırısı): trenin arkası da görünür")]
    [SerializeField] float wideBackMargin = 12f;
    [Tooltip("Vagonlar kopsa da lokomotifin arkasında en az bu kadar yer görünür")] [SerializeField] float wideBack = 46f;
    [Tooltip("Geniş açıya geçme ve geri dönme süresi, saniye")] [SerializeField] float wideTime = 2.5f;
    [Tooltip("Açıksa kamera hedef bu x değerine gelene kadar orada bekler; tren ekrana yandan girer")]
    [SerializeField] bool waitForTarget;
    [SerializeField] float waitX;

    [Tooltip("Önceki sahnenin kamera açısından bu sahneninkine geçme süresi, saniye")]
    [SerializeField] float resumeTime = 4f;

    const float MaxFollowSpeed = 16f; // m/s; trenin sürüş hızının biraz üstü

    Camera view;
    PrototypeTrain train;
    Quaternion pitch; // sahnedeki bakış açısı; hesap buna göre yapılır
    Vector3 fitted, fitVelocity; // hedefe göre kameranın yeri
    Vector3 velocity;
    Vector3 lastTarget;
    CameraPose resumed;
    Quaternion ownRotation;
    float resumeLeft; // 1: önceki sahnenin açısı, 0: kendi açısı
    float lookAhead, lookAheadGoal;
    float wide; // 0: normal açı, 1: geniş açı

    /// <summary>true iken geniş açıya geçer, false olunca normal açıya döner.</summary>
    public bool Wide { get; set; }

    /// <summary>Trenin önündeki yoldan bu kadar metre daha gösterir.</summary>
    public void LookAhead(float metres) => lookAheadGoal = metres;

    void Awake()
    {
        view = GetComponent<Camera>();
        train = target.GetComponentInParent<PrototypeTrain>();
        pitch = transform.rotation;
        fitted = offset;
    }

    void OnEnable() => lastTarget = target.position;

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
        SnapFit();
        transform.SetPositionAndRotation(target.position + pose.FromTarget, pose.Rotation);
    }

    /// <summary>Kamerayı beklemeden hedefin yanına koyar.</summary>
    public void SnapToTarget()
    {
        velocity = Vector3.zero;
        SnapFit();
        transform.position = Goal();
    }

    void SnapFit()
    {
        fitted = FitTrain();
        lastTarget = target.position;
        fitVelocity = Vector3.zero;
    }

    /// <summary>
    /// Trenin kapladığı alanın dört köşesi ekrana sığacak kadar geri çekilir. Kısa trende kendi yerinde kalır.
    /// </summary>
    Vector3 FitTrain()
    {
        if (train == null) return offset;
        Vector3 head = target.position;
        train.GetExtent(out Vector3 min, out Vector3 max);
        Vector3 ahead = head + target.forward * (aheadMargin + lookAhead);
        float w = Mathf.SmoothStep(0f, 1f, wide);
        float left = Mathf.Lerp(min.x - backMargin, Mathf.Min(min.x - wideBackMargin, head.x - wideBack), w);
        left = Mathf.Min(left, ahead.x);
        float right = Mathf.Max(max.x, ahead.x);
        float near = Mathf.Min(min.z, ahead.z), far = Mathf.Max(max.z, ahead.z);

        float tanY = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float tanX = tanY * view.aspect * usedWidth;
        tanY *= usedHeight;
        // Kameraya göre: y yukarı, z ileri.
        Vector3 up = pitch * Vector3.up, forward = pitch * Vector3.forward;
        float height = offset.y * up.y + offset.z * up.z;         // kamera hedeften ne kadar yukarıda
        float depth = -(offset.y * forward.y + offset.z * forward.z); // ve ne kadar geride
        float halfWidth = (right - left) * 0.5f, halfDepth = (far - near) * 0.5f;

        float scale = 1f;
        for (int side = -1; side <= 1; side += 2)
        {
            float y = up.z * halfDepth * side, z = forward.z * halfDepth * side;
            scale = Mathf.Max(scale, (halfWidth / tanX - z) / depth);
            scale = Mathf.Max(scale, (y - z * tanY) / (depth * tanY + height));
            scale = Mathf.Max(scale, (-y - z * tanY) / (depth * tanY - height));
        }

        // Yer kaldıysa sahnenin kendi kaymasına en yakın yerde durur.
        float spare = Mathf.Max(0f, (depth * scale + forward.z * -halfDepth) * tanX - halfWidth);
        float middle = (left + right) * 0.5f;
        float x = Mathf.Clamp(head.x + offset.x, middle - spare, middle + spare);
        return new Vector3(x - head.x, offset.y * scale, (near + far) * 0.5f - head.z + offset.z * scale);
    }

    Vector3 Goal()
    {
        Vector3 goal = target.position;
        if (waitForTarget) goal.x = Mathf.Max(goal.x, waitX);
        return goal + Vector3.Lerp(fitted, resumed.Offset, Mathf.SmoothStep(0f, 1f, resumeLeft));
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
        // Zaman geri sarılırken tren çok hızlıdır: takip hızını aşan kısım doğrudan eklenir, kamera geride kalmaz.
        Vector3 moved = target.position - lastTarget;
        lastTarget = target.position;
        transform.position += moved - Vector3.ClampMagnitude(moved, MaxFollowSpeed * Time.deltaTime);
        fitted = Vector3.SmoothDamp(fitted, FitTrain(), ref fitVelocity, fitTime);
        transform.position = Vector3.SmoothDamp(transform.position, Goal(), ref velocity, smoothTime);
    }
}
