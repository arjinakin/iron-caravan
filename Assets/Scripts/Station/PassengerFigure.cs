using UnityEngine;

/// <summary>Perondaki yolcunun sahnedeki geçici modeli. Hedefine yürür.</summary>
public class PassengerFigure : MonoBehaviour
{
    [SerializeField] Renderer body;
    [SerializeField] float walkSpeed = 4f;

    Vector3 target;
    bool hideAtTarget;

    public void Appear(Vector3 position, Color color)
    {
        transform.position = target = position;
        body.material.color = color;
        hideAtTarget = false;
        gameObject.SetActive(true);
    }

    public void WalkTo(Vector3 position) => target = position;

    public void WalkAwayTo(Vector3 position)
    {
        target = position;
        hideAtTarget = true;
    }

    void Update()
    {
        transform.position = Vector3.MoveTowards(transform.position, target, walkSpeed * Time.deltaTime);
        if (hideAtTarget && transform.position == target) gameObject.SetActive(false);
    }
}
