using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Plays a soft tick when the mouse moves over a button or slider.
public class UIButtonSounds : MonoBehaviour, IPointerEnterHandler
{
    private Selectable selectable;

    private void Awake()
    {
        selectable = GetComponent<Selectable>();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (selectable == null || selectable.interactable)
            AudioManager.Play(Sfx.UIHover, 1f, 0.05f);
    }
}
