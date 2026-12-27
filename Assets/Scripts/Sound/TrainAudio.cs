using UnityEngine;

/// <summary>Trenin sesi: tren giderken döner, durunca yumuşakça susar.</summary>
public class TrainAudio : MonoBehaviour
{
    [SerializeField] PrototypeTrain train;
    [Tooltip("Bundan yavaşken tren durmuş sayılır, m/s")] [SerializeField] float movingSpeed = 0.3f;

    void Update() => GameAudio.Loop(GameSound.TrenGitme, Mathf.Abs(train.Speed) > movingSpeed);

    void OnDisable() => GameAudio.Loop(GameSound.TrenGitme, false);
}
