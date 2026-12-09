using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using UnityEngine.UI;

public class TransitionManager : MonoBehaviour
{
    public static TransitionManager Instance { get; private set; }
    public bool IsTransitioning { get; private set; }

    [SerializeField] GameObject transitionPrefab;
    [SerializeField] string inTrigger = "InTransition";
    [SerializeField] string outTrigger = "OutTransition";

    void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void LoadSceneAsync(string sceneName, LoadSceneMode mode = LoadSceneMode.Additive)
    {
        if (IsTransitioning)
            return;

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"Cannot load scene '{sceneName}'.", this);
            return;
        }

        StartCoroutine(TransitionRoutine(sceneName, mode));
    }

    IEnumerator TransitionRoutine(string sceneName, LoadSceneMode mode)
    {
        IsTransitioning = true;

        Scene oldScene = SceneManager.GetActiveScene();

        GameObject transition = null;
        try
        {
            transition = Instantiate(transitionPrefab);
            DontDestroyOnLoad(transition);
            transition.GetComponent<Canvas>().sortingOrder = short.MaxValue;
            Animator animator = transition.GetComponentInChildren<Animator>();
            Image overlay = animator.GetComponent<Image>();
            bool additive = mode == LoadSceneMode.Additive;
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            animator.speed = additive ? 1f : 2f;
            SetAlpha(overlay, 0f);

            yield return PlayFade(animator, overlay, inTrigger, 1f);
            yield return null;

            if (!additive)
                Time.timeScale = 1f;
            yield return SceneManager.LoadSceneAsync(sceneName, mode);
            if (additive)
            {
                SceneManager.SetActiveScene(SceneManager.GetSceneByName(sceneName));
                yield return SceneManager.UnloadSceneAsync(oldScene);
            }

            // Let the new scene render behind the opaque overlay before revealing it.
            yield return null;
            yield return PlayFade(animator, overlay, outTrigger, 0f);
        }
        finally
        {
            if (transition != null)
                Destroy(transition);
            IsTransitioning = false;
        }
    }

    private static IEnumerator PlayFade(Animator animator, Image overlay, string trigger, float targetAlpha)
    {
        animator.SetTrigger(trigger);
        double timeout = Time.realtimeSinceStartupAsDouble + 2.0;
        while (!Mathf.Approximately(overlay.color.a, targetAlpha) && Time.realtimeSinceStartupAsDouble < timeout)
            yield return null;
        SetAlpha(overlay, targetAlpha);
    }

    private static void SetAlpha(Image overlay, float alpha)
    {
        Color color = overlay.color;
        color.a = alpha;
        overlay.color = color;
    }
}
