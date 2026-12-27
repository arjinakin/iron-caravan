using UnityEngine;

/// <summary>Açık kaldığı sürece dönen ses (tren, nal, rüzgâr...). Yumuşakça açılıp kapanır.</summary>
public sealed class LoopSound
{
    const float FadeTime = 0.35f;

    readonly AudioSource source;
    readonly float volume;
    float fade; // 0 sessiz, 1 tam açık

    public bool On { get; set; }

    /// <summary>Sesin o anki gücü, 0-1 (tren yavaşken kısıktır).</summary>
    public float Level { get; set; } = 1f;

    /// <summary>Çalma hızı: 1 olağan, küçükse ağır ve kalın.</summary>
    public float Pitch { get; set; } = 1f;

    public LoopSound(AudioSource source, AudioClip clip, float volume)
    {
        this.source = source;
        this.volume = volume;
        source.clip = clip;
        source.loop = true;
        source.volume = 0f;
    }

    /// <param name="silenced">Menü açık: ses geçici olarak kısılır</param>
    /// <param name="playerVolume">Oyuncunun ayarladığı ses, 0-1</param>
    public void Tick(float deltaTime, bool silenced, float playerVolume)
    {
        float goal = On && !silenced ? 1f : 0f;
        if (fade == 0f && goal == 0f) return;
        fade = Mathf.MoveTowards(fade, goal, deltaTime / FadeTime);
        source.volume = fade * volume * Level * playerVolume;
        source.pitch = Pitch;
        if (fade == 0f) source.Stop();
        else if (!source.isPlaying) source.Play();
    }
}
