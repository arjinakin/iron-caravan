using UnityEngine;

/// <summary>Trenin sesi hıza uyar: yavaşken kısık ve ağır, hızlanınca güçlü ve sık; durunca susar.</summary>
public class TrainAudio : MonoBehaviour
{
    [SerializeField] PrototypeTrain train;
    [Tooltip("Bundan yavaşken tren durmuş sayılır, m/s")] [SerializeField] float movingSpeed = 0.3f;
    [Tooltip("Sesin en güçlü ve en sık olduğu hız, m/s")] [SerializeField] float fullSpeed = 14f;
    [Tooltip("En yavaştaki ses gücü")] [Range(0f, 1f)] [SerializeField] float slowLevel = 0.35f;
    [Tooltip("En yavaştaki ve en hızlıdaki çalma hızı")] [SerializeField] float slowPitch = 0.55f, fastPitch = 1.15f;

    void Update()
    {
        float speed = Mathf.Abs(train.Speed);
        float rate = Mathf.Clamp01(speed / fullSpeed);
        GameAudio.Loop(GameSound.TrenGitme, speed > movingSpeed,
            Mathf.Lerp(slowLevel, 1f, rate), Mathf.Lerp(slowPitch, fastPitch, rate));
    }

    void OnDisable() => GameAudio.Loop(GameSound.TrenGitme, false);
}
