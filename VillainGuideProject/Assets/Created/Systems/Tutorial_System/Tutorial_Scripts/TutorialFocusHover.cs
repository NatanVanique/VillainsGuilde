using System;
using UnityEngine;
using UnityEngine.EventSystems;

public sealed class TutorialFocusHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    internal Action<bool> HoverChanged;
    internal Action FocusClicked;

    public void OnPointerEnter(PointerEventData eventData)
    {
        HoverChanged?.Invoke(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        HoverChanged?.Invoke(false);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            FocusClicked?.Invoke();
    }
}
