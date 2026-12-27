using System;
using UnityEngine;

/// <summary>Döner platform: üstündeki vagonlarla birlikte yarım tur döner.</summary>
public class Turntable : MonoBehaviour
{
    [Tooltip("Dönen kısım; ortası platformun ortası olmalı")] [SerializeField] Transform disk;
    [Tooltip("Yarım turun süresi, saniye")] [SerializeField] float turnTime = 4f;

    Transform[] cars;
    Transform carParent;
    Quaternion start;
    float age;

    public event Action Turned;

    void Awake() => enabled = false;

    /// <param name="riders">Platformun üstünde duran araçlar</param>
    public void Turn(Transform[] riders)
    {
        cars = riders;
        carParent = riders[0].parent;
        foreach (Transform car in cars) car.SetParent(disk, true);
        start = disk.rotation;
        age = 0f;
        enabled = true;
        GameAudio.Loop(GameSound.Platform, true);
    }

    void Update()
    {
        age += Time.deltaTime;
        disk.rotation = start * Quaternion.Euler(0f, 180f * Mathf.SmoothStep(0f, 1f, age / turnTime), 0f);
        if (age < turnTime) return;
        enabled = false;
        GameAudio.Loop(GameSound.Platform, false);
        foreach (Transform car in cars) car.SetParent(carParent, true);
        Turned?.Invoke();
    }
}
