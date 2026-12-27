using UnityEngine;

/// <summary>Fırtına görüntüsü: hava kararır, sis ve uçan kum gelir, arada şimşek çakar.</summary>
public class StormView : MonoBehaviour
{
    [SerializeField] Camera sceneCamera;
    [SerializeField] Light sun;
    [Tooltip("Kameraya bağlı uçan kum")] [SerializeField] ParticleSystem dust;
    [SerializeField] Color stormColor = new Color(0.50f, 0.38f, 0.26f);
    [SerializeField] float stormLight = 0.45f;
    [SerializeField] float fogStart = 25f, fogEnd = 110f;
    [Tooltip("Havanın kararma süresi, saniye")] [SerializeField] float fadeTime = 2.5f;
    [SerializeField] float flashTime = 0.35f;
    [SerializeField] float flashLight = 2.2f;

    float calmLight, calmFogStart, calmFogEnd;
    Color calmColor;
    float fade, fadeGoal, flash;
    bool active;

    public void Begin()
    {
        active = true;
        fadeGoal = 1f;
        calmLight = sun.intensity;
        calmFogStart = RenderSettings.fogStartDistance;
        calmFogEnd = RenderSettings.fogEndDistance;
        calmColor = RenderSettings.fogColor;
        sceneCamera.clearFlags = CameraClearFlags.SolidColor;
        dust.Play();
        GameAudio.Loop(GameSound.Ruzgar, true);
        Apply();
    }

    /// <summary>Fırtına diner: hava yavaşça eski haline döner.</summary>
    public void End()
    {
        fadeGoal = 0f;
        dust.Stop();
        GameAudio.Loop(GameSound.Ruzgar, false);
    }

    public void Flash()
    {
        flash = 1f;
        GameAudio.Play(GameSound.GokGurultusu);
    }

    void Update()
    {
        if (!active || (fade == fadeGoal && flash <= 0f)) return;
        fade = Mathf.MoveTowards(fade, fadeGoal, Time.deltaTime / fadeTime);
        Apply();
        flash = Mathf.Max(0f, flash - Time.deltaTime / flashTime);
        if (fade > 0f || fadeGoal > 0f || flash > 0f) return;
        active = false;
        sceneCamera.clearFlags = CameraClearFlags.Skybox;
    }

    void Apply()
    {
        Color color = Color.Lerp(calmColor, stormColor, fade);
        RenderSettings.fogColor = color;
        sceneCamera.backgroundColor = color;
        // Sakin havada sis çok uzakta durur; karesel geçiş yakınlaşmayı yumuşatır.
        float near = (1f - fade) * (1f - fade);
        RenderSettings.fogStartDistance = Mathf.Lerp(fogStart, calmFogStart, near);
        RenderSettings.fogEndDistance = Mathf.Lerp(fogEnd, calmFogEnd, near);
        sun.intensity = Mathf.Lerp(calmLight, stormLight, fade) + flash * flashLight;
    }
}
