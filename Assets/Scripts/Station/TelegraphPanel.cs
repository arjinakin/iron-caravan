using System;
using IronCaravan.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Telgraf: mesajlar geliş sırasıyla, birer birer gösterilir.</summary>
public class TelegraphPanel : MonoBehaviour
{
    [SerializeField] Text messageText;
    [SerializeField] Button nextButton;

    readonly RingQueue<string> messages = new RingQueue<string>();

    /// <summary>Bütün mesajlar okundu.</summary>
    public event Action Emptied;

    void Awake() => nextButton.onClick.AddListener(ShowNext);

    public void Receive(string[] incoming)
    {
        foreach (string message in incoming) messages.Enqueue(message);
        gameObject.SetActive(true);
        ShowNext();
    }

    void ShowNext()
    {
        if (messages.Count > 0)
        {
            messageText.text = messages.Dequeue();
            GameAudio.Play(GameSound.Telgraf);
            return;
        }
        gameObject.SetActive(false);
        Emptied?.Invoke();
    }
}
