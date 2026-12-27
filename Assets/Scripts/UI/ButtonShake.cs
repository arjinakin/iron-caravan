using UnityEngine;

/// <summary>Para yetmediğinde düğmeyi sağa sola hafifçe titretir.</summary>
public class ButtonShake : MonoBehaviour
{
    [Tooltip("Titreme süresi, saniye")] [SerializeField] float duration = 0.3f;
    [Tooltip("Titreme genişliği, piksel")] [SerializeField] float distance = 6f;

    const float Cycles = 4f;

    float timeLeft;
    float restX;

    public void Shake()
    {
        if (timeLeft <= 0f) restX = transform.localPosition.x;
        timeLeft = duration;
        GameAudio.Play(GameSound.ParaYok);
    }

    void Update()
    {
        if (timeLeft <= 0f) return;
        timeLeft = Mathf.Max(0f, timeLeft - Time.unscaledDeltaTime);
        float remaining = timeLeft / duration;
        SetX(restX + Mathf.Sin((1f - remaining) * Cycles * 2f * Mathf.PI) * distance * remaining);
    }

    void OnDisable()
    {
        if (timeLeft <= 0f) return;
        timeLeft = 0f;
        SetX(restX);
    }

    void SetX(float x)
    {
        Vector3 position = transform.localPosition;
        position.x = x;
        transform.localPosition = position;
    }
}
