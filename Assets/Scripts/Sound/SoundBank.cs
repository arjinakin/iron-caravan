using System;
using UnityEngine;

/// <summary>Oyundaki sesler. Adlar Assets/Audio'daki dosyalarla aynıdır. Yeni ses sona eklenir.</summary>
public enum GameSound
{
    TrenGitme, Duduk, VagonBaglan, VagonKop,
    Nal, TaretAtis, Ruzgar, GokGurultusu, KayaDusus, KayaCarpma, Kaza, GeriSarma, Platform, MakasKolu, RayKoy,
    Tik, Para, ParaYok, Yildiz, Telgraf
}

/// <summary>Her sesin dosyası ve yüksekliği. Bir sesi değiştirmek için buradaki dosyayı değiştir.</summary>
[CreateAssetMenu(menuName = "Iron Caravan/Ses Bankası")]
public class SoundBank : ScriptableObject
{
    [Serializable]
    public struct Entry
    {
        public GameSound sound;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume;
    }

    public Entry[] sounds;

    [Header("Müzik")]
    public AudioClip music;
    [Range(0f, 1f)] public float musicVolume = 0.25f;
    [Tooltip("Fırtınada müzik bu katına iner")] [Range(0f, 1f)] public float musicInStorm = 0.5f;
}
