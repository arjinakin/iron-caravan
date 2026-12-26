using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Sağ alttaki hız kolu: yukarı ileri, aşağı geri. Bırakınca ortaya döner ve tren fren yapar.</summary>
public class ThrottleLever : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [SerializeField] PrototypeTrain train;
    [SerializeField] RectTransform handle;
    [Tooltip("Kolun ortadan gidebileceği en uzak yer, piksel")] [SerializeField] float range = 130f;

    public void OnPointerDown(PointerEventData eventData) => OnDrag(eventData);

    public void OnDrag(PointerEventData eventData)
    {
        var area = (RectTransform)transform;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            area, eventData.position, eventData.pressEventCamera, out Vector2 point);
        float y = Mathf.Clamp(point.y - area.rect.center.y, -range, range);
        handle.anchoredPosition = new Vector2(0f, y);
        train.HoldLever(y / range);
    }

    public void OnPointerUp(PointerEventData eventData) => Release();

    void OnDisable() => Release();

    void Release()
    {
        handle.anchoredPosition = Vector2.zero;
        if (train != null) train.ReleaseLever();
    }
}
