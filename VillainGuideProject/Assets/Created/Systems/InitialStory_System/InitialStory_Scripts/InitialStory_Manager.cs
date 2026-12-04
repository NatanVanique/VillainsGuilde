using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class InitialStoryManager : MonoBehaviour
{
    [Header("Quads")]
    [SerializeField] private GameObject[] storyQuads;
    [SerializeField] private Canvas InitialStory_Canvas;
    private int curQuad;
    private bool storyReady;

    private IEnumerator Start()
    {
        SetAllQuadsActive(false);
        InitialStory_Canvas.gameObject.SetActive(false);

        yield return new WaitForEndOfFrame();

        Main_Referencer references = Main_Referencer.Instance;
        if (references == null || references.value.curState_GameValues != ValuesReferencer.GameStates.History)
        {
            enabled = false;
            yield break;
        }

        InitialStory_Canvas.gameObject.SetActive(true);

        yield return new WaitForEndOfFrame();
        if (references.value.curState_GameValues != ValuesReferencer.GameStates.History)
        {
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
        ShowQuad(curQuad);
    }

    private void Update()
    {
        if (GameplayPause.IsPaused)
            return;

        if (storyReady && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            NextQuad();
    }

    public void NextQuad()
    {
        if (!storyReady)
            return;

        if (curQuad >= storyQuads.Length - 1)
        {
            FinishStory();
            return;
        }

        curQuad++;
        ShowQuad(curQuad);
    }

    public void ShowQuad(int quadIndex)
    {
        if (storyQuads == null || quadIndex < 0 || quadIndex >= storyQuads.Length)
            return;

        storyQuads[quadIndex].SetActive(true);
        DoTweenEffects_Commands.DoTweenPop(storyQuads[quadIndex].transform, 0.5f, 0.6f);
    }

    private void FinishStory()
    {
        storyReady = false;
        Main_Referencer references = Main_Referencer.Instance;
        if (references != null)
            references.value.curState_GameValues = ValuesReferencer.GameStates.Tutorial;

        SetAllQuadsActive(false);
        InitialStory_Canvas.gameObject.SetActive(false);
        GameSaveSystem.RequestAutosave();
    }

    private void SetAllQuadsActive(bool active)
    {
        if (storyQuads == null)
            return;

        foreach (GameObject quad in storyQuads)
            if (quad != null)
                quad.SetActive(active);
    }
}
