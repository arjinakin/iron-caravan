using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Vagonu fare veya dokunmayla tutup sürükler. Kararı YardController verir.</summary>
[RequireComponent(typeof(WagonView), typeof(WagonSlider))]
public class WagonDragger : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Tooltip("Tutulan vagonun yerden yüksekliği, metre")] [SerializeField] float holdHeight = 2f;

    Plane ground;
    Vector3 grip; // tutulan nokta ile vagonun ortası arası
    int pointer;

    WagonView view;
    WagonSlider slider;

    // Kapalı vagonda Awake çalışmadığı için ilk soruşta bulunur.
    public WagonView View => view != null ? view : view = GetComponent<WagonView>();
    public WagonSlider Slider => slider != null ? slider : slider = GetComponent<WagonSlider>();
    public bool CanDrag { get; set; }
    public bool IsHeld { get; private set; }

    public event Action<WagonDragger> Dragged;
    public event Action<WagonDragger> Dropped;

    public void OnBeginDrag(PointerEventData data)
    {
        if (!CanDrag || IsHeld) return;
        ground = new Plane(Vector3.up, transform.position);
        if (!TryPoint(data.pressEventCamera, data.pressPosition, out Vector3 point)) return;
        IsHeld = true;
        pointer = data.pointerId;
        grip = transform.position - point;
        Slider.Cancel();
        OnDrag(data);
    }

    public void OnDrag(PointerEventData data)
    {
        if (!IsHeld || data.pointerId != pointer) return;
        if (!TryPoint(data.pressEventCamera, data.position, out Vector3 point)) return;
        transform.position = point + grip + Vector3.up * holdHeight;
        Dragged?.Invoke(this);
    }

    public void OnEndDrag(PointerEventData data)
    {
        if (!IsHeld || data.pointerId != pointer) return;
        IsHeld = false;
        Dropped?.Invoke(this);
    }

    bool TryPoint(Camera view, Vector2 screen, out Vector3 point)
    {
        Ray ray = view.ScreenPointToRay(screen);
        bool hit = ground.Raycast(ray, out float distance);
        point = ray.GetPoint(distance);
        return hit;
    }
}
