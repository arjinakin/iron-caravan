using UnityEngine;

/// <summary>
/// Yükleme ekranı olmadan geçişte eski sahneden yeniye taşınan görüntü:
/// tren aynı hızda, kamera trene göre aynı yerde devam eder.
/// </summary>
public struct SceneHandoff
{
    public float TrainSpeed;
    public CameraPose Camera;
}

/// <summary>Takip kamerasının hedefine göre hali.</summary>
public struct CameraPose
{
    public Vector3 FromTarget, Offset, Velocity;
    public Quaternion Rotation;
}
