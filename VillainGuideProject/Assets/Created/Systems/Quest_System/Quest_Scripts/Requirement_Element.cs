using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class Requirement_Element : MonoBehaviour
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text requirementText;
    [SerializeField] private GameObject timeToDoneIconPrefab;

    public enum RequirementType
    {
        TimeToDone
    }

    public void SetRequirement(RequirementType type, string text)
    {
        switch (type)
        {
            case RequirementType.TimeToDone:
            {
                iconImage.gameObject.SetActive(false);
                RectTransform sourceRect = iconImage.rectTransform;
                RectTransform iconRect = Instantiate(timeToDoneIconPrefab, sourceRect.parent).GetComponent<RectTransform>();
                iconRect.anchorMin = sourceRect.anchorMin;
                iconRect.anchorMax = sourceRect.anchorMax;
                iconRect.pivot = sourceRect.pivot;
                iconRect.sizeDelta = sourceRect.sizeDelta;
                iconRect.anchoredPosition = sourceRect.anchoredPosition;
                iconRect.localRotation = sourceRect.localRotation;
                iconRect.localScale = sourceRect.localScale;
                iconRect.SetSiblingIndex(sourceRect.GetSiblingIndex());
                break;
            }
        }

        requirementText.text = text;
    }
}
