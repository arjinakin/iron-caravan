using UnityEngine;

/// <summary>Bir düğmeyi göstermek için yanıp sönen ve hafifçe inip çıkan ok.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public class BlinkingArrow : MonoBehaviour
{
    [Tooltip("Saniyede kaç kez yanıp sönsün")] [SerializeField] float blinksPerSecond = 1.2f;
    [Tooltip("İnip çıkma mesafesi, piksel")] [SerializeField] float bobDistance = 14f;

    CanvasRenderer visual;
    Vector2 restPosition;

    void Awake()
    {
        visual = GetComponent<CanvasRenderer>();
        restPosition = ((RectTransform)transform).anchoredPosition;
    }

    void Update()
    {
        float wave = 0.5f + 0.5f * Mathf.Cos(Time.unscaledTime * blinksPerSecond * 2f * Mathf.PI);
        visual.SetAlpha(wave);
        ((RectTransform)transform).anchoredPosition = restPosition + new Vector2(0f, bobDistance * wave);
    }
}
