using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class TransitionManager : MonoBehaviour
{
    public static TransitionManager Instance { get; private set; }
    public bool IsTransitioning { get; private set; }

    [SerializeField] GameObject transitionPrefab;
    [SerializeField] string inTrigger = "InTransition";
    [SerializeField] string outTrigger = "OutTransition";
    float transitionDuration = 2f;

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
        if (!IsTransitioning)
            StartCoroutine(TransitionRoutine(sceneName, mode));
    }

    IEnumerator TransitionRoutine(string sceneName, LoadSceneMode mode)
    {
        IsTransitioning = true;

        Scene oldScene = SceneManager.GetActiveScene();

        GameObject transition = Instantiate(transitionPrefab);
        DontDestroyOnLoad(transition);
        transition.GetComponent<Canvas>().sortingOrder = short.MaxValue;
        Animator animator = transition.GetComponentInChildren<Animator>();
        bool additive = mode == LoadSceneMode.Additive;
        float duration = additive ? transitionDuration : 0.55f;
        animator.speed = additive ? 1f : 2f;
        yield return null;
        animator.SetTrigger(inTrigger);
        yield return new WaitForSecondsRealtime(duration);

        if (!additive)
            Time.timeScale = 1f;
        yield return SceneManager.LoadSceneAsync(sceneName, mode);
        if (additive)
        {
            SceneManager.SetActiveScene(SceneManager.GetSceneByName(sceneName));
            yield return SceneManager.UnloadSceneAsync(oldScene);
        }

        yield return null;
        animator.SetTrigger(outTrigger);
        yield return new WaitForSecondsRealtime(duration);

        Destroy(transition);
        IsTransitioning = false;
    }
}
