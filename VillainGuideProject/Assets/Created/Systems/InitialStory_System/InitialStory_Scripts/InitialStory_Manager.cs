using System;
using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class InitialStoryManager : MonoBehaviour
{
    [Serializable]
    private class StoryQuad
    {
        public GameObject image;
        public GameObject chat;
        public GameObject popup;
        public GameObject[] elements;
    }

    [Header("Quads")]
    [SerializeField] private StoryQuad[] storyQuads;
    [SerializeField] private Canvas InitialStory_Canvas;
    [SerializeField] private TMP_Text Continue_Text;

    private int curQuad;
    private bool storyReady;
    private bool isInstantiating;

    private IEnumerator Start()
    {
        SetAllQuadsActive(false);
        SetContinueAvailable(false);
        if (InitialStory_Canvas != null)
            InitialStory_Canvas.gameObject.SetActive(false);

        yield return new WaitForEndOfFrame();

        Main_Referencer references = Main_Referencer.Instance;
        if (references == null || references.value.curState_GameValues != ValuesReferencer.GameStates.History)
        {
            enabled = false;
            yield break;
        }

        if (InitialStory_Canvas != null)
            InitialStory_Canvas.gameObject.SetActive(true);

        yield return new WaitForEndOfFrame();
        if (references.value.curState_GameValues != ValuesReferencer.GameStates.History)
        {
            if (InitialStory_Canvas != null)
                InitialStory_Canvas.gameObject.SetActive(false);
            enabled = false;
            yield break;
        }

        if (storyQuads == null || storyQuads.Length == 0)
        {
            FinishStory();
            yield break;
        }

        curQuad = 0;
        storyReady = true;
        yield return ShowQuadRoutine(curQuad);
    }

    private void Update()
    {
        if (GameplayPause.IsPaused)
            return;

        if (storyReady && !isInstantiating && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            NextQuad();
    }

    public void NextQuad()
    {
        if (!storyReady || isInstantiating)
            return;

        if (curQuad >= storyQuads.Length - 1)
        {
            FinishStory();
            return;
        }

        curQuad++;
        StartCoroutine(ShowQuadRoutine(curQuad));
    }

    public void ShowQuad(int quadIndex)
    {
        if (!storyReady || isInstantiating || storyQuads == null || quadIndex < 0 || quadIndex >= storyQuads.Length)
            return;

        curQuad = quadIndex;
        StartCoroutine(ShowQuadRoutine(quadIndex));
    }

    private IEnumerator ShowQuadRoutine(int quadIndex)
    {
        if (storyQuads == null || quadIndex < 0 || quadIndex >= storyQuads.Length)
            yield break;

        isInstantiating = true;
        SetContinueAvailable(false);

        StoryQuad quad = storyQuads[quadIndex];
        if (quad == null)
        {
            isInstantiating = false;
            SetContinueAvailable(true);
            yield break;
        }

        yield return ActivateAndAnimate(quad.image);
        yield return ActivateAndAnimate(quad.chat);
        yield return ActivateAndAnimate(quad.popup);

        if (quad.elements != null)
        {
            foreach (GameObject element in quad.elements)
                yield return ActivateAndAnimate(element);
        }

        isInstantiating = false;
        SetContinueAvailable(true);
    }

    private static IEnumerator ActivateAndAnimate(GameObject item)
    {
        if (item == null)
            yield break;

        item.SetActive(true);
        Transform itemTransform = item.transform;
        Vector3 originalScale = itemTransform.localScale;
        itemTransform.localScale = Vector3.zero;
        Tween tween = itemTransform.DOScale(originalScale, 0.5f).SetEase(Ease.OutBack, 0.6f);
        yield return tween.WaitForCompletion();
    }

    private void FinishStory()
    {
        storyReady = false;
        isInstantiating = false;
        SetContinueAvailable(false);

        Main_Referencer references = Main_Referencer.Instance;
        if (references != null)
            references.value.curState_GameValues = GameSaveSystem.SkipTutorialAfterStory
                ? ValuesReferencer.GameStates.Normal
                : ValuesReferencer.GameStates.Tutorial;

        SetAllQuadsActive(false);
        if (InitialStory_Canvas != null)
            InitialStory_Canvas.gameObject.SetActive(false);
        GameSaveSystem.RequestAutosave();
    }

    private void SetAllQuadsActive(bool active)
    {
        if (storyQuads == null)
            return;

        foreach (StoryQuad quad in storyQuads)
        {
            if (quad == null)
                continue;

            SetActive(quad.image, active);
            SetActive(quad.chat, active);
            SetActive(quad.popup, active);

            if (quad.elements == null)
                continue;

            foreach (GameObject element in quad.elements)
                SetActive(element, active);
        }
    }

    private static void SetActive(GameObject item, bool active)
    {
        if (item != null)
            item.SetActive(active);
    }

    private void SetContinueAvailable(bool available)
    {
        if (Continue_Text != null)
            Continue_Text.gameObject.SetActive(available);
    }
}
