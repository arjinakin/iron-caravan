using System;
using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Ana menü. En altta düğmelerin olduğu ekran durur, "Geri" her zaman bir önceki ekrana döner.</summary>
public class MainMenu : MonoBehaviour
{
    [Serializable]
    struct Page
    {
        public Button button;
        public UIScreen screen;
    }

    [SerializeField] UIScreen homeScreen;
    [SerializeField] Button playButton, quitButton;
    [Tooltip("Düğme ve açtığı ekran: Ayarlar, Nasıl Oynanır, Hakkında")] [SerializeField] Page[] pages;
    [SerializeField] Button[] backButtons;
    [SerializeField] string firstScene = "Atolye";

    readonly UIScreenStack screens = new UIScreenStack();

    void Awake()
    {
        playButton.onClick.AddListener(() => GameExit.ToScene(firstScene));
        quitButton.onClick.AddListener(GameExit.Quit);
        foreach (Page page in pages) page.button.onClick.AddListener(() => screens.Open(page.screen));
        foreach (Button button in backButtons) button.onClick.AddListener(Back);
        screens.Open(homeScreen);
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Back();
    }

    void Back()
    {
        if (screens.Count > 1) screens.Back();
    }
}
