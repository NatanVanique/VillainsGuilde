using System;
using DG.Tweening;
using UnityEngine;

public sealed class RoomManager : MonoBehaviour
{
    [Header("Screen Animation")]
    [SerializeField, Min(0f)] private float screenTransitionDuration = 0.45f;
    [SerializeField] private Ease screenTransitionEase = Ease.InOutCubic;
    
    private VisualReferencer visual;
    private RectTransform backgroundContent;
    private Transform tutorialAtlas;
    private float initialContentPositionX;
    private int currentScreen;
    private Transform navigationContent;
    private bool navigationHidden;
    private bool tutorialNavigationLocked;

    internal int CurrentScreen => currentScreen;
    internal bool NavigationHidden => navigationHidden;

    internal void RestoreScreen(int position, bool hideNavigation)
    {
        if (backgroundContent == null || !TryGetRoomScreen(position, out RectTransform screen))
            return;

        currentScreen = position;
        backgroundContent.DOKill();
        Vector2 offset = backgroundContent.anchoredPosition;
        offset.x = initialContentPositionX - screen.anchoredPosition.x;
        backgroundContent.anchoredPosition = offset;
        SetNavigationContent(!hideNavigation);
    }
    
    private void Start()
    {
        visual = Main_Referencer.Instance.visual;
        if (!TryGetRoomScreen(0, out RectTransform initialScreen))
        {
            return;
        }

        backgroundContent = initialScreen.parent.GetComponent<RectTransform>();
        initialContentPositionX = backgroundContent.anchoredPosition.x;
        GameObject atlas = Main_Referencer.Instance.tutorial.atlas_Scene;
        tutorialAtlas = atlas != null ? atlas.transform : null;
        navigationContent = visual.previousScreenButton_Room.transform.parent;
        visual.previousScreenButton_Room.onClick.AddListener(PreviousScreen);
        visual.nextScreenButton_Room.onClick.AddListener(NextScreen);
        UpdateNavigationButtons();
    }

    public void PreviousScreen()
    {
        if (!tutorialNavigationLocked)
            GoToScreen(PreviousScreenPosition(), false);
    }

    public void NextScreen()
    {
        if (!tutorialNavigationLocked)
            GoToScreen(NextScreenPosition(), false);
    }

    internal void SetTutorialNavigationLocked(bool locked)
    {
        tutorialNavigationLocked = locked;
        if (visual != null)
            UpdateNavigationButtons();
    }

    public void GoToScreen(int position)
    {
        GoToScreen(position, true);
    }

    public void GoToScreen(int position, bool hideNavigation)
    {
        GoToScreen(position, hideNavigation, null);
    }

    public void GoToScreen(int position, bool hideNavigation, Action onComplete)
    {
        if (!TryGetRoomScreen(position, out RectTransform screen))
        {
            onComplete?.Invoke();
            return;
        }

        currentScreen = position;
        Vector3 lastContentPosition = backgroundContent.position;
        DoTweenEffects_Commands.DoTweenAnchorPosX(
            backgroundContent,
            initialContentPositionX - screen.anchoredPosition.x,
            screenTransitionDuration, screenTransitionEase)
            .SetUpdate(true)
            .OnUpdate(() =>
            {
                Vector3 contentMovement = backgroundContent.position - lastContentPosition;
                lastContentPosition = backgroundContent.position;
                if (tutorialAtlas != null)
                    tutorialAtlas.position += contentMovement;
            })
            .OnComplete(() => onComplete?.Invoke());
        UpdateNavigationButtons();
        if (hideNavigation)
        {
            SetNavigationContent(false);
        }
    }

    public void ReactivateNavigationButtons()
    {
        SetNavigationContent(true);
    }

    private void SetNavigationContent(bool active)
    {
        navigationHidden = !active;
        UpdateNavigationButtons();

        if (navigationContent == null ||
            navigationContent != visual.nextScreenButton_Room.transform.parent ||
            backgroundContent.IsChildOf(navigationContent))
        {
            return;
        }

        foreach (VisualReferencer.RoomScreenReference roomScreen in visual.screensRoom)
        {
            if (roomScreen.screen != null && roomScreen.screen.IsChildOf(navigationContent))
            {
                return;
            }
        }

        navigationContent.gameObject.SetActive(active);
    }

    public bool TryGetRoomScreen(int position, out RectTransform screen)
    {
        foreach (VisualReferencer.RoomScreenReference roomScreen in visual.screensRoom)
        {
            if (roomScreen.position != position)
                continue;

            screen = roomScreen.screen;
            return screen != null;
        }

        screen = null;
        return false;
    }

    private int PreviousScreenPosition()
    {
        int previousPosition = int.MinValue;

        foreach (VisualReferencer.RoomScreenReference screen in visual.screensRoom)
            if (screen.position < currentScreen && screen.position > previousPosition)
            {
                previousPosition = screen.position;
            }
        return previousPosition;
    }

    private int NextScreenPosition()
    {
        int nextPosition = int.MaxValue;

        foreach (VisualReferencer.RoomScreenReference screen in visual.screensRoom)
            if (screen.position > currentScreen && screen.position < nextPosition)
            {
                nextPosition = screen.position;
            }

        return nextPosition;
    }

    private void UpdateNavigationButtons()
    {
        bool showNavigation = !navigationHidden && !tutorialNavigationLocked;
        visual.previousScreenButton_Room.gameObject.SetActive(showNavigation && PreviousScreenPosition() != int.MinValue);
        visual.nextScreenButton_Room.gameObject.SetActive(showNavigation && NextScreenPosition() != int.MaxValue);
    }
}
