using UnityEngine;
using UnityEngine.UI;

/// <summary>Ekranın üstündeki yönlendirme yazısı.</summary>
public class HintBox : MonoBehaviour
{
    [SerializeField] Text label;

    public void Show(string message)
    {
        label.text = message;
        gameObject.SetActive(true);
    }

    public void Hide() => gameObject.SetActive(false);
}
