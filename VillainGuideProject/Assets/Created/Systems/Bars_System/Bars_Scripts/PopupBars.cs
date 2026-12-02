using UnityEngine;

[DisallowMultipleComponent]
public sealed class PopupBars : MonoBehaviour
{
    private void OnEnable()
    {
        SetPopupOpen(true);
    }

    private void Start()
    {
        // An initially active popup can enable before Main_Referencer finishes Awake.
        SetPopupOpen(true);
    }

    private void OnDisable()
    {
        SetPopupOpen(false);
    }

    private void SetPopupOpen(bool isOpen)
    {
        Main_Referencer references = Main_Referencer.Instance;
        if (references != null && references.value != null)
        {
            references.value.SetPopupOpen(gameObject, isOpen);
        }
    }
}
