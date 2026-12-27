using UnityEngine;

/// <summary>İskeletli bir kolu iki açı arasında döndürür: makas kolu, semafor kolu.</summary>
public class SwingArm : MonoBehaviour
{
    [Tooltip("Dönen kemik")] [SerializeField] Transform bone;
    [Tooltip("Derece")] [SerializeField] float restAngle, thrownAngle = -45f;
    [Tooltip("Saniye")] [SerializeField] float swingTime = 0.6f;

    Quaternion rest;
    Vector3 axis; // kemiğin üst nesnesine göre
    float thrown, goal;

    void Awake()
    {
        rest = bone.localRotation;
        axis = bone.parent.InverseTransformDirection(transform.forward);
        Turn();
        enabled = false;
    }

    /// <summary>true: kolu çevirir, false: eski yerine döndürür.</summary>
    public void Throw(bool value)
    {
        goal = value ? 1f : 0f;
        if (goal == thrown) return;
        enabled = true;
        GameAudio.Play(GameSound.MakasKolu);
    }

    void Update()
    {
        thrown = Mathf.MoveTowards(thrown, goal, Time.deltaTime / swingTime);
        Turn();
        if (thrown == goal) enabled = false;
    }

    void Turn()
    {
        float angle = Mathf.Lerp(restAngle, thrownAngle, Mathf.SmoothStep(0f, 1f, thrown));
        bone.localRotation = Quaternion.AngleAxis(angle, axis) * rest;
    }
}
