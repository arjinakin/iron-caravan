using UnityEngine;
using UnityEngine.UI;

/// <summary>Ayarlar ekranındaki müzik ve ses çubukları.</summary>
public class VolumeSettings : MonoBehaviour
{
    [Tooltip("0 ile 10 arası, tam sayı")] [SerializeField] Slider musicSlider, soundSlider;
    [SerializeField] Text musicText, soundText;

    void Awake()
    {
        musicSlider.SetValueWithoutNotify(GameAudio.MusicVolume * musicSlider.maxValue);
        soundSlider.SetValueWithoutNotify(GameAudio.SoundVolume * soundSlider.maxValue);
        musicSlider.onValueChanged.AddListener(ChangeMusic);
        soundSlider.onValueChanged.AddListener(ChangeSound);
        RefreshTexts();
    }

    void ChangeMusic(float value)
    {
        GameAudio.MusicVolume = value / musicSlider.maxValue;
        RefreshTexts();
    }

    void ChangeSound(float value)
    {
        GameAudio.SoundVolume = value / soundSlider.maxValue;
        GameAudio.Play(GameSound.Tik); // oyuncu yeni yüksekliği duysun
        RefreshTexts();
    }

    void RefreshTexts()
    {
        musicText.text = Percent(musicSlider);
        soundText.text = Percent(soundSlider);
    }

    static string Percent(Slider slider) => "%" + Mathf.RoundToInt(slider.normalizedValue * 100f);
}
