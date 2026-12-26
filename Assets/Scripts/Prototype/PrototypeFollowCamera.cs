using UnityEngine;

/// <summary>Hedefi sabit bir açıdan yumuşak biçimde takip eder.</summary>
public class PrototypeFollowCamera : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] Vector3 offset = new Vector3(0f, 14f, -20f);
    [SerializeField] float smoothTime = 0.3f;
    [Tooltip("Açıksa kamera hedef bu x değerine gelene kadar orada bekler; tren ekrana yandan girer")]
    [SerializeField] bool waitForTarget;
    [SerializeField] float waitX;

    Vector3 velocity;
    float lookAhead, lookAheadGoal;

    /// <summary>Kamerayı +x yönünde ileri kaydırır; trenin önündeki yol daha çok görünür.</summary>
    public void LookAhead(float metres) => lookAheadGoal = metres;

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
        return goal + offset;
    }

    void LateUpdate()
    {
        if (target == null) return;
        lookAhead = Mathf.MoveTowards(lookAhead, lookAheadGoal, 8f * Time.deltaTime);
        transform.position = Vector3.SmoothDamp(transform.position, Goal(), ref velocity, smoothTime);
    }
}
