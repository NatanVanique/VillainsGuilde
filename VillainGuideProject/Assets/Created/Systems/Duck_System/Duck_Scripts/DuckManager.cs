using UnityEngine;
using UnityEngine.UI;

public sealed class DuckManager : MonoBehaviour
{
    [Header("Animation")]
    [Min(0f)] public float intensity = 0.5f;
    [Min(0f)] public float duration = 0.2f;
    
    private Transform duckTransform;
    private Button duckButton;
    private bool duckButtonWasInteractable;

    private void Start()
    {
        VisualReferencer visual = Main_Referencer.Instance.visual;
        duckTransform = visual.duckObject.transform;
        duckButton = visual.duckButton;
        duckButtonWasInteractable = duckButton.interactable;
        duckButton.onClick.AddListener(OnDuckClicked);
        RefreshDuckAvailability();
    }

    private void Update()
    {
        RefreshDuckAvailability();
    }

    private void RefreshDuckAvailability()
    {
        if (duckButton == null)
            return;

        bool gameplayRunning = Time.timeScale > 0f && !GameplayPause.IsPaused;
        duckButton.interactable = duckButtonWasInteractable && gameplayRunning;
    }

    private void OnDuckClicked()
    {
        if (Time.timeScale <= 0f || GameplayPause.IsPaused)
            return;

        PlayDuckFeedback();
    }

    private void OnDestroy()
    {
        if (duckButton != null)
            duckButton.onClick.RemoveListener(OnDuckClicked);
    }

    public void PlayDuckFeedback()
    {
        DoTweenEffects_Commands.DoTweenSquash(duckTransform, duration, intensity);
    }
    
}
