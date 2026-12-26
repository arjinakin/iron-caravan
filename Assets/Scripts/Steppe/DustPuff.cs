using System;
using UnityEngine;

/// <summary>Atların kaldırdığı toz: büyür, küçülür, havuza döner.</summary>
public class DustPuff : MonoBehaviour
{
    [SerializeField] float duration = 0.7f;
    [SerializeField] float size = 1.1f;
    [SerializeField] float rise = 0.8f;

    float age;

    /// <summary>Toz dağıldı, yeniden kullanılabilir.</summary>
    public event Action<DustPuff> Finished;

    public void Play(Vector3 position)
    {
        age = 0f;
        transform.position = position;
        transform.localScale = Vector3.zero;
        gameObject.SetActive(true);
    }

    void Update()
    {
        age += Time.deltaTime;
        float t = age / duration;
        if (t >= 1f)
        {
            gameObject.SetActive(false);
            Finished?.Invoke(this);
            return;
        }
        transform.localScale = Vector3.one * (size * Mathf.Sin(t * Mathf.PI));
        transform.position += Vector3.up * (rise * Time.deltaTime);
    }
}
