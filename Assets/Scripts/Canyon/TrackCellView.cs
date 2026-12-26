using System;
using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Izgaradaki tek kare: dokunmayı bildirir ve üstündeki rayı gösterir.</summary>
public class TrackCellView : MonoBehaviour, IPointerClickHandler
{
    [Tooltip("Doğu-batı yönünde düz ray")] [SerializeField] Transform straight;
    [Tooltip("Kuzey-doğu virajı")] [SerializeField] Transform curve;
    [Tooltip("Yol burada koptuğunda görünür")] [SerializeField] GameObject breakMark;

    public event Action<TrackCellView> Tapped;

    public void OnPointerClick(PointerEventData eventData) => Tapped?.Invoke(this);

    public void Show(TrackPiece piece)
    {
        straight.gameObject.SetActive(piece.Type == TrackPieceType.Straight);
        curve.gameObject.SetActive(piece.Type == TrackPieceType.Curve);
        Quaternion rotation = Quaternion.Euler(0f, 90f * piece.Rotation, 0f);
        straight.localRotation = rotation;
        curve.localRotation = rotation;
    }

    public void ShowBreak(bool visible) => breakMark.SetActive(visible);
}
