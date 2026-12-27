using UnityEngine;

/// <summary>Yolcunun sahnedeki modeli. Hedefine yürür, varınca bekler.</summary>
public class PassengerFigure : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] float walkSpeed = 4f;
    [Tooltip("Saniyede kaç derece döner")] [SerializeField] float turnSpeed = 540f;
    [Tooltip("Beklerken baktığı yön, derece")] [SerializeField] float waitingYaw = 130f;

    const float Blend = 0.12f;
    static readonly int Walking = Animator.StringToHash("Yuru");
    static readonly int Waiting = Animator.StringToHash("Durus");

    Vector3 target, corner;
    float hiddenTime;
    bool hideAtTarget, throughCorner, walking;

    /// <summary>Yerine vardı, bekliyor.</summary>
    public bool IsWaiting => hiddenTime <= 0f && !hideAtTarget && transform.position == target;

    /// <param name="delay">Kaç saniye sonra ortaya çıkacağı; art arda gelenler iç içe geçmesin</param>
    public void Appear(Vector3 position, float delay = 0f)
    {
        transform.position = target = position;
        transform.rotation = Quaternion.Euler(0f, waitingYaw, 0f);
        hideAtTarget = throughCorner = walking = false;
        hiddenTime = delay;
        gameObject.SetActive(true);
        animator.gameObject.SetActive(delay <= 0f); // görününce bekleme duruşuyla başlar
    }

    public void WalkTo(Vector3 position) => target = position;

    public void WalkAwayTo(Vector3 position)
    {
        target = position;
        hideAtTarget = true;
    }

    /// <summary>Önce köşeye, oradan hedefe yürür ve kaybolur.</summary>
    public void WalkAwayTo(Vector3 through, Vector3 position)
    {
        WalkAwayTo(position);
        corner = through;
        throughCorner = true;
    }

    void Update()
    {
        if (hiddenTime > 0f)
        {
            hiddenTime -= Time.deltaTime;
            if (hiddenTime > 0f) return;
            animator.gameObject.SetActive(true);
        }
        if (throughCorner && transform.position == corner) throughCorner = false;
        Vector3 goal = throughCorner ? corner : target;
        Vector3 way = goal - transform.position;
        way.y = 0f;
        Quaternion facing = way.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(way) : Quaternion.Euler(0f, waitingYaw, 0f);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, turnSpeed * Time.deltaTime);
        transform.position = Vector3.MoveTowards(transform.position, goal, walkSpeed * Time.deltaTime);

        bool arrived = transform.position == target;
        if (arrived && hideAtTarget)
        {
            gameObject.SetActive(false);
            return;
        }
        if (walking == !arrived) return;
        walking = !arrived;
        animator.CrossFadeInFixedTime(walking ? Walking : Waiting, Blend);
    }
}
