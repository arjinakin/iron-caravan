using UnityEngine;

/// <summary>Vagonun üstünde duran ağırlık yazısı; vagon dönse de yazı kameraya bakar.</summary>
public class WeightLabel : MonoBehaviour
{
    [SerializeField] WagonView wagon;
    [SerializeField] TextMesh text;
    [SerializeField] Vector3 offset = new Vector3(0f, 4.6f, 0f);

    void OnEnable()
    {
        text.text = wagon.Definition.weight + " ton";
        LateUpdate();
    }

    void LateUpdate()
    {
        transform.position = wagon.transform.position + offset;
        transform.rotation = Camera.main.transform.rotation;
    }
}
