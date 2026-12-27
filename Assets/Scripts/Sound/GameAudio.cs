using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Oyunun bütün sesleri. Oyun açılınca kendini kurar ve sahneler arasında yaşar: müzik hiç kesilmez.
/// Kullanımı: GameAudio.Play(GameSound.Para) veya GameAudio.Loop(GameSound.Ruzgar, true).
/// </summary>
public class GameAudio : MonoBehaviour
{
    const string BankName = "SesBankasi"; // Assets/Resources içinde
    const int VoiceCount = 16;
    const float SameSoundGap = 0.05f;     // aynı ses aynı anda iki kez çalmaz
    const float MusicFadeTime = 1.5f;

    const string MusicKey = "MuzikSesi", SoundKey = "OyunSesi"; // oyuncunun ayarı, oyun kapanınca da kalır
    const float DefaultVolume = 0.5f;

    static GameAudio instance;
    static float musicVolume, soundVolume;

    /// <summary>Oyuncunun müzik ayarı, 0-1.</summary>
    public static float MusicVolume
    {
        get => musicVolume;
        set => PlayerPrefs.SetFloat(MusicKey, musicVolume = Mathf.Clamp01(value));
    }

    /// <summary>Oyuncunun müzik dışındaki bütün sesler için ayarı, 0-1.</summary>
    public static float SoundVolume
    {
        get => soundVolume;
        set => PlayerPrefs.SetFloat(SoundKey, soundVolume = Mathf.Clamp01(value));
    }

    SoundBank bank;
    SoundBank.Entry[] entries; // GameSound sırasıyla
    float[] lastPlayed;
    LoopSound[] loops;         // GameSound sırasıyla, kullanılmayanlar null
    AudioSource[] voices;
    AudioSource music;
    float musicFade; // sahne ve fırtınaya göre, oyuncunun ayarından bağımsız

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        musicVolume = PlayerPrefs.GetFloat(MusicKey, DefaultVolume);
        soundVolume = PlayerPrefs.GetFloat(SoundKey, DefaultVolume);
        instance = new GameObject("Ses").AddComponent<GameAudio>();
        DontDestroyOnLoad(instance.gameObject);
    }

    /// <summary>Kısa bir sesi bir kez çalar.</summary>
    public static void Play(GameSound sound, float volume = 1f, float pitch = 1f)
    {
        if (instance != null) instance.PlayOnce(sound, volume, pitch);
    }

    /// <summary>Dönen bir sesi açar veya kapatır. Her karede çağrılabilir.</summary>
    public static void Loop(GameSound sound, bool on, float level = 1f, float pitch = 1f)
    {
        if (instance != null) instance.SetLoop(sound, on, level, pitch);
    }

    void Awake()
    {
        bank = Resources.Load<SoundBank>(BankName);
        int count = System.Enum.GetValues(typeof(GameSound)).Length;
        entries = new SoundBank.Entry[count];
        lastPlayed = new float[count];
        loops = new LoopSound[count];
        foreach (SoundBank.Entry entry in bank.sounds) entries[(int)entry.sound] = entry;
        for (int i = 0; i < count; i++) lastPlayed[i] = -SameSoundGap;

        voices = new AudioSource[VoiceCount];
        for (int i = 0; i < voices.Length; i++) voices[i] = NewSource();

        music = NewSource();
        music.clip = bank.music;
        music.loop = true;
        music.volume = 0f;
        music.Play();
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.activeSceneChanged += OnSceneChanged;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.activeSceneChanged -= OnSceneChanged;
    }

    AudioSource NewSource()
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        return source;
    }

    /// <summary>Sahnedeki bütün düğmelere tıklama sesi verir.</summary>
    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Button button in root.GetComponentsInChildren<Button>(true)) button.onClick.AddListener(PlayClick);
    }

    void OnSceneChanged(Scene from, Scene to)
    {
        foreach (LoopSound loop in loops)
            if (loop != null) loop.On = false;
    }

    static void PlayClick() => Play(GameSound.Tik);

    void PlayOnce(GameSound sound, float volume, float pitch)
    {
        if (soundVolume == 0f) return;
        SoundBank.Entry entry = entries[(int)sound];
        float now = Time.unscaledTime;
        if (now - lastPlayed[(int)sound] < SameSoundGap) return;
        lastPlayed[(int)sound] = now;

        AudioSource voice = FreeVoice();
        voice.clip = entry.clip;
        voice.volume = entry.volume * volume * soundVolume;
        voice.pitch = pitch;
        voice.Play();
    }

    /// <summary>Boş kanal; hepsi doluysa bitmeye en yakın olan. O(kanal).</summary>
    AudioSource FreeVoice()
    {
        AudioSource best = voices[0];
        float shortest = float.MaxValue;
        foreach (AudioSource voice in voices)
        {
            if (!voice.isPlaying) return voice;
            float left = voice.clip.length - voice.time;
            if (left >= shortest) continue;
            shortest = left;
            best = voice;
        }
        return best;
    }

    void SetLoop(GameSound sound, bool on, float level, float pitch)
    {
        LoopSound loop = loops[(int)sound];
        if (loop == null)
        {
            if (!on) return;
            SoundBank.Entry entry = entries[(int)sound];
            loop = loops[(int)sound] = new LoopSound(NewSource(), entry.clip, entry.volume);
        }
        loop.On = on;
        if (!on) return; // kapanırken son gücüyle sönsün
        loop.Level = level;
        loop.Pitch = pitch;
    }

    void Update()
    {
        float deltaTime = Time.unscaledDeltaTime;
        bool paused = Time.timeScale == 0f;
        foreach (LoopSound loop in loops) loop?.Tick(deltaTime, paused, soundVolume);

        LoopSound wind = loops[(int)GameSound.Ruzgar];
        float goal = wind != null && wind.On ? bank.musicInStorm : 1f;
        musicFade = Mathf.MoveTowards(musicFade, goal, deltaTime / MusicFadeTime);
        music.volume = musicFade * bank.musicVolume * musicVolume;
    }
}
