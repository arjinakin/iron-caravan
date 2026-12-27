using UnityEngine;

/// <summary>Yeni bir yere gelince ekranda belirip kaybolan büyük yazı.</summary>
[RequireComponent(typeof(CanvasGroup))]
public class PlaceBanner : MonoBehaviour
{
    [SerializeField] float fadeTime = 0.5f;
    [SerializeField] float holdTime = 2.5f;

    CanvasGroup group;
    float age;

    public void Show()
    {
        age = 0f;
        gameObject.SetActive(true);
        GameAudio.Play(GameSound.Duduk);
    }

    void Awake()
    {
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;
    }

    void Update()
    {
        age += Time.deltaTime;
        float leaving = age - fadeTime - holdTime;
        group.alpha = Mathf.Clamp01(leaving > 0f ? 1f - leaving / fadeTime : age / fadeTime);
        if (leaving >= fadeTime) gameObject.SetActive(false);
    }
}
