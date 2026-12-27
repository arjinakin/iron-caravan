using UnityEngine;

/// <summary>Açık kaldığı sürece dönen ses (nal, rüzgâr...). Yumuşakça açılıp kapanır.</summary>
public sealed class LoopSound
{
    const float FadeTime = 0.35f;

    readonly AudioSource source;
    readonly float volume;

    public bool On { get; set; }

    public LoopSound(AudioSource source, AudioClip clip, float volume)
    {
        this.source = source;
        this.volume = volume;
        source.clip = clip;
        source.loop = true;
        source.volume = 0f;
    }

    /// <param name="silenced">Menü açık: ses geçici olarak kısılır</param>
    public void Tick(float deltaTime, bool silenced)
    {
        float goal = On && !silenced ? volume : 0f;
        if (source.volume == goal) return;
        source.volume = Mathf.MoveTowards(source.volume, goal, volume * deltaTime / FadeTime);
        if (source.volume > 0f && !source.isPlaying) source.Play();
        else if (source.volume == 0f) source.Stop();
    }
}
