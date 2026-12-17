using System;
using UnityEngine;
using UnityEngine.EventSystems;

// Lets puzzles react to clicks and drags on a UI element with plain callbacks.
public class UIPointer : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public Action<PointerEventData> Down;
    public Action<PointerEventData> BeginDrag;
    public Action<PointerEventData> Drag;
    public Action<PointerEventData> EndDrag;

    public static UIPointer On(Component target)
    {
        var pointer = target.GetComponent<UIPointer>();
        return pointer != null ? pointer : target.gameObject.AddComponent<UIPointer>();
    }

    public void OnPointerDown(PointerEventData eventData) => Down?.Invoke(eventData);
    public void OnBeginDrag(PointerEventData eventData) => BeginDrag?.Invoke(eventData);
    public void OnDrag(PointerEventData eventData) => Drag?.Invoke(eventData);
    public void OnEndDrag(PointerEventData eventData) => EndDrag?.Invoke(eventData);
}
