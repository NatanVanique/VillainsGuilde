
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using System.Collections.Generic;

public sealed class MenuManager : MonoBehaviour
{
    [Header("Main Menu")]
    [SerializeField] private RectTransform menuPointer;

    [Header("Hover Animation")]
    [SerializeField] private float ButtonBigXScale = 1.2f;
    [SerializeField] private float AnimationDuration = 0.2f;

    [Header("Hover Colors")]
    [SerializeField] private Color HoverColor = Color.blue;
    [SerializeField] private Color HoverOutlineColor = Color.black;

    private Dictionary<GameObject, Color> OriginalButtonColors = new();
    private Dictionary<GameObject, Color> OriginalOutlineColors = new();
    private Dictionary<GameObject, Vector3> OriginalScales = new();
    private Dictionary<GameObject, Vector2> OriginalAnchoredPositions = new();
    private RectTransform hoveredPointerTarget;
    private Transform mainButtons;
    private Button continueButton;

    private void Start()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        mainButtons = transform.Find("Menu_Canvas/Buttons_Conteiner");
        continueButton = mainButtons.Find("ContinueGame_Button").GetComponent<Button>();
        SetContinueAvailability(GameSaveSystem.HasSave);
    }

    private void LateUpdate()
    {
        RectTransform target = hoveredPointerTarget;
        bool showPointer = target != null && target.gameObject.activeInHierarchy;
        menuPointer.gameObject.SetActive(showPointer);
        if (!showPointer)
            return;

        Vector2 leftCenter = new(target.rect.xMin, target.rect.center.y);
        Vector3 position = menuPointer.parent.InverseTransformPoint(target.TransformPoint(leftCenter));
        position.x -= menuPointer.rect.height * 0.5f + 18f;
        position.z = menuPointer.localPosition.z;
        menuPointer.localPosition = position;
    }

    private void SetContinueAvailability(bool hasSave)
    {
        continueButton.interactable = hasSave;
        continueButton.enabled = hasSave;
        if (continueButton.TryGetComponent(out EventTrigger hover))
            hover.enabled = hasSave;
        if (!hasSave)
        {
            continueButton.targetGraphic.color = new Color32(75, 75, 75, 255);
            continueButton.GetComponentInChildren<TMP_Text>().color = new Color32(190, 190, 190, 255);
        }
    }

    public void SaveOriginalValues(GameObject button)
    {
        Image image = button.GetComponentInChildren<Image>();
        Outline outline = button.GetComponentInChildren<Outline>();

        if (!OriginalScales.ContainsKey(button))
            OriginalScales.Add(button, button.transform.localScale);

        RectTransform rectTransform = button.GetComponent<RectTransform>();
        if (rectTransform != null && !OriginalAnchoredPositions.ContainsKey(button))
            OriginalAnchoredPositions.Add(button, rectTransform.anchoredPosition);

        if (!OriginalButtonColors.ContainsKey(button))
            OriginalButtonColors.Add(button, image.color);

        if (!OriginalOutlineColors.ContainsKey(button))
            OriginalOutlineColors.Add(button, outline.effectColor);

    }

    public void ChangeScale(GameObject button)
    {
        SaveOriginalValues(button);

        button.transform.DOKill();

        float targetScaleX = OriginalScales[button].x * ButtonBigXScale;
        button.transform.DOScaleX(targetScaleX, AnimationDuration).SetEase(Ease.OutBack);

        if (button.transform.parent != null && !button.transform.parent.TryGetComponent<RequestConfirm>(out _))
            AnimateTowardsSibling(button, targetScaleX);
    }

    public void RestoreScale(GameObject button)
    {
        SaveOriginalValues(button);

        button.transform.DOKill();

        if (button.TryGetComponent(out RectTransform rectTransform))
        {
            rectTransform.DOAnchorPos(OriginalAnchoredPositions[button], AnimationDuration)
                .SetEase(Ease.OutCubic);
        }

        button.transform.DOScaleX(OriginalScales[button].x, AnimationDuration).SetEase(Ease.OutBack);
    }

    private void AnimateTowardsSibling(GameObject button, float targetScaleX)
    {
        if (!button.TryGetComponent(out RectTransform rectTransform) || rectTransform.parent == null)
            return;

        RectTransform sibling = null;
        int buttonCount = 0;
        foreach (Transform child in rectTransform.parent)
        {
            if (!child.TryGetComponent<Button>(out _) || !child.TryGetComponent(out RectTransform childRect))
                continue;

            buttonCount++;
            if (child != rectTransform)
            {
                sibling = childRect;
            }
        }

        if (buttonCount != 2 || sibling == null)
            return;

        bool isLeftHalf = rectTransform.anchorMin.x < sibling.anchorMin.x;
        float scaleIncrease = targetScaleX / OriginalScales[button].x - 1f;
        float offset = rectTransform.rect.width * scaleIncrease * 0.5f;
        Vector2 targetPosition = OriginalAnchoredPositions[button] + Vector2.right * (isLeftHalf ? offset : -offset);

        rectTransform.DOAnchorPos(targetPosition, AnimationDuration).SetEase(Ease.OutBack);
    }

    public void ChangeColor(GameObject button)
    {
        if (button.transform.parent == mainButtons)
        {
            if (button.TryGetComponent(out Button menuButton) && menuButton.IsInteractable())
                hoveredPointerTarget = (RectTransform)button.transform;
            return;
        }

        SaveOriginalValues(button);

        Image image = button.GetComponentInChildren<Image>();
        Outline outline = button.GetComponentInChildren<Outline>();

        image.DOKill();
        image.DOColor(HoverColor, AnimationDuration);

        outline.effectColor = HoverOutlineColor;

    }

    public void RestoreColor(GameObject button)
    {
        if (button.transform.parent == mainButtons)
        {
            if (hoveredPointerTarget == button.transform)
                hoveredPointerTarget = null;
            return;
        }

        SaveOriginalValues(button);
        Image image = button.GetComponentInChildren<Image>();
        Outline outline = button.GetComponentInChildren<Outline>();

        image.DOKill();
        image.DOColor(OriginalButtonColors[button], AnimationDuration);

        outline.effectColor = OriginalOutlineColors[button];

    }

    public void NewGame()
    {
        GameSaveSystem.StartNewGame();
    }

    public void ContinueGame()
    {
        if (continueButton != null && continueButton.isActiveAndEnabled && continueButton.IsInteractable())
            GameSaveSystem.ContinueGame();
    }

    public void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
