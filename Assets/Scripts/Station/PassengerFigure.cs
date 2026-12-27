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

    Vector3 target;
    bool hideAtTarget, walking;

    public void Appear(Vector3 position)
    {
        transform.position = target = position;
        transform.rotation = Quaternion.Euler(0f, waitingYaw, 0f);
        hideAtTarget = walking = false;
        gameObject.SetActive(true);
        animator.Play(Waiting);
    }

    public void WalkTo(Vector3 position) => target = position;

    public void WalkAwayTo(Vector3 position)
    {
        target = position;
        hideAtTarget = true;
    }

    void Update()
    {
        Vector3 way = target - transform.position;
        way.y = 0f;
        Quaternion facing = way.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(way) : Quaternion.Euler(0f, waitingYaw, 0f);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, turnSpeed * Time.deltaTime);
        transform.position = Vector3.MoveTowards(transform.position, target, walkSpeed * Time.deltaTime);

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
