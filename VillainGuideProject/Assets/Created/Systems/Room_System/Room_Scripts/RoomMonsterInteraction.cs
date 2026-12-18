using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class RoomMonsterInteraction : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private GameObject hoverOutline;
    [SerializeField] private CreateMonster_Data profile;
    [SerializeField] private UnityEngine.UI.Image portrait;
    [SerializeField] private Material previewMaterial;

    private Material originalMaterial;
    private bool originalRaycastTarget;
    private bool portraitStateCached;

    internal CreateMonster_Data Profile => profile;

    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(OpenProfile);
    }

    private void OpenProfile()
    {
        Main_Referencer.Instance.manager.monsterManager.OpenRoomProfile(profile);
    }

    internal void SetRosterState(bool available, bool showPreview)
    {
        if (portrait != null)
        {
            if (!portraitStateCached)
            {
                originalMaterial = portrait.material;
                originalRaycastTarget = portrait.raycastTarget;
                portraitStateCached = true;
            }

            portrait.material = showPreview ? previewMaterial : originalMaterial;
            portrait.raycastTarget = !showPreview && originalRaycastTarget;
        }

        gameObject.SetActive(available);
        transform.parent.gameObject.SetActive(available || (showPreview && portrait != null));
    }
    
    public void OnPointerEnter(PointerEventData eventData)
    {
        hoverOutline.SetActive(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hoverOutline.SetActive(false);
    }

    private void OnDisable()
    {
        hoverOutline.SetActive(false);
    }
}
