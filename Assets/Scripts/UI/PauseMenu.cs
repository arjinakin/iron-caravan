using System;
using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Duraklat menüsü. "Geri" (telefonda geri tuşu) her zaman bir önceki ekrana döner.</summary>
public class PauseMenu : MonoBehaviour
{
    [SerializeField] Button openButton;
    [SerializeField] UIScreen pauseScreen;
    [SerializeField] UIScreen settingsScreen;
    [SerializeField] Button settingsButton;
    [SerializeField] Button[] backButtons;
    [SerializeField] Button soundButton;
    [SerializeField] Text soundText;

    readonly UIScreenStack screens = new UIScreenStack();

    /// <summary>Menü tamamen kapandı, oyuna dönüldü.</summary>
    public event Action Closed;

    void Awake()
    {
        openButton.onClick.AddListener(Open);
        settingsButton.onClick.AddListener(() => screens.Open(settingsScreen));
        soundButton.onClick.AddListener(ToggleSound);
        foreach (Button button in backButtons) button.onClick.AddListener(Back);
        RefreshSound();
    }

    void Update()
    {
        // Android'in geri tuşu Escape olarak gelir.
        if (screens.Count > 0 && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Back();
    }

    void OnDestroy()
    {
        if (screens.Count > 0) Time.timeScale = 1f;
    }

    void Open()
    {
        if (screens.Count > 0) return;
        Time.timeScale = 0f;
        screens.Open(pauseScreen);
    }

    void Back()
    {
        if (!screens.Back() || screens.Count > 0) return;
        Time.timeScale = 1f;
        Closed?.Invoke();
    }

    void ToggleSound()
    {
        AudioListener.pause = !AudioListener.pause;
        RefreshSound();
    }

    void RefreshSound() => soundText.text = AudioListener.pause ? "Ses: Kapalı" : "Ses: Açık";
}
