using System.Collections;
using UnityEngine;

/// <summary>
/// Yükleme ekranı: aşağıdan gelir, yukarı çıkarak kaybolur, sağ alt köşesinde tekerlek döner.
/// Fotoğrafı bu nesnenin Image'ına, tekerleğin resmini "Daire" nesnesinin Image'ına koy.
/// </summary>
public class LoadingScreen : MonoBehaviour
{
    [SerializeField] RectTransform spinner;
    [Tooltip("Dairenin dönüş hızı, derece/saniye")] [SerializeField] float spinSpeed = 240f;
    [Tooltip("Kayma süresi, saniye")] [SerializeField] float slideDuration = 0.7f;

    RectTransform Rect => (RectTransform)transform;

    void Update() => spinner.Rotate(0f, 0f, -spinSpeed * Time.unscaledDeltaTime);

    /// <summary>Aşağıdan gelip ekranı kaplar. Kamera verilirse görüntüsünü de aynı hızla yukarı iter.</summary>
    public IEnumerator SlideIn(Camera pushedCamera)
    {
        gameObject.SetActive(true);
        yield return Slide(-1f, 0f, pushedCamera);
    }

    /// <summary>Yukarı çıkıp kaybolur.</summary>
    public IEnumerator SlideOut()
    {
        yield return Slide(0f, 1f, null);
        gameObject.SetActive(false);
    }

    IEnumerator Slide(float from, float to, Camera pushedCamera)
    {
        Matrix4x4 projection = pushedCamera != null ? pushedCamera.projectionMatrix : Matrix4x4.identity;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / slideDuration)
        {
            float eased = Mathf.SmoothStep(0f, 1f, t);
            SetHeight(Mathf.Lerp(from, to, eased));
            if (pushedCamera != null)
            {
                // Görüntüyü ekran yüksekliğinin "eased" katı kadar yukarı kaydırır.
                Matrix4x4 shifted = projection;
                shifted.m12 -= 2f * eased;
                pushedCamera.projectionMatrix = shifted;
            }
            yield return null;
        }
        SetHeight(to);
        if (pushedCamera != null) pushedCamera.ResetProjectionMatrix();
    }

    void SetHeight(float screens)
    {
        float height = ((RectTransform)Rect.parent).rect.height;
        Rect.anchoredPosition = new Vector2(0f, screens * height);
    }
}
