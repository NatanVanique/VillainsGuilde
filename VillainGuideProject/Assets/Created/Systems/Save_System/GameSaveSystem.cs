using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Scene managers initialize their views and event listeners in Start.
[DefaultExecutionOrder(10000)]
[DisallowMultipleComponent]
public sealed class GameSaveSystem : MonoBehaviour
{
    private const string GameScene = "02_GameScene";
    private const string MenuScene = "01_MenuScene";
    private const float AutosaveSeconds = 60f;

    private static GameSaveSystem active;
    private static GameProgress pendingLoad;
    private static bool newGame;
    private static bool recoveredBackup;

    private Main_Referencer references;
    private bool ready;
    private bool requested;
    private double nextSave;

    public static bool HasSave => LocalSaveFile.TryLoad(out _, out _);
    public static bool HasExistingSave => LocalSaveFile.Exists;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        active = null;
        pendingLoad = null;
        newGame = false;
        recoveredBackup = false;
    }

    public static void StartNewGame() => StartNewGame(false);

    internal static void StartNewGameFromMenu()
    {
        if (!TransitionManager.Instance.IsTransitioning)
            StartNewGame(true);
    }

    private static void StartNewGame(bool useTransition)
    {
        pendingLoad = null;
        newGame = true;
        recoveredBackup = false;
        OpenGameScene(useTransition);
    }

    internal static void ContinueGame()
    {
        if (TransitionManager.Instance.IsTransitioning)
            return;

        if (!LocalSaveFile.TryLoad(out pendingLoad, out recoveredBackup))
            return;

        newGame = false;
        OpenGameScene(true);
    }

    private static void OpenGameScene(bool useTransition)
    {
        if (active != null)
            active.ready = false;

        if (useTransition)
            TransitionManager.Instance.LoadSceneAsync(GameScene, LoadSceneMode.Single);
        else
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(GameScene);
        }
    }

    private IEnumerator Start()
    {
        // Opening the gameplay scene directly in the Editor is for testing scene defaults.
        if (!newGame && pendingLoad == null)
        {
            references = GetComponent<Main_Referencer>();
            if (references != null && references.value != null &&
                references.value.curState_GameValues != ValuesReferencer.GameStates.History &&
                references.value.curState_GameValues != ValuesReferencer.GameStates.Tutorial)
                Time.timeScale = 1f;
            yield break;
        }

        references = GetComponent<Main_Referencer>();
        active = this;

        if (pendingLoad != null)
        {
            yield return null;
            try
            {
                pendingLoad.gameplay.Restore(references);
                pendingLoad.quests.Restore(references);
                references.manager.billManager.RestoreState(pendingLoad.gameplay);
                UnityEngine.Random.state = pendingLoad.randomState;
            }
            catch (Exception exception)
            {
                pendingLoad = null;
                ReturnToMenu("The saved game could not be restored. " + exception);
                yield break;
            }
            pendingLoad = null;
        }

        ready = true;
        if (newGame || recoveredBackup)
            SaveNow();
        else
            ScheduleNextSave();
    }

    private static void ReturnToMenu(string reason)
    {
        Debug.LogError(reason);
        OpenMenuScene();
    }

    internal static void SaveAndReturnToMenu()
    {
        if (!TransitionManager.Instance.IsTransitioning && SaveBeforeLeaving())
            TransitionManager.Instance.LoadSceneAsync(MenuScene, LoadSceneMode.Single);
    }

    internal static bool SaveBeforeLeaving()
    {
        if (active == null || !active.ready)
            return true;

        if (!active.SaveNow())
            return false;

        active.ready = false;
        return true;
    }

    private static void OpenMenuScene()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(MenuScene);
    }

    public static void RequestAutosave()
    {
        if (active != null && active.ready)
            active.requested = true;
    }

    private void LateUpdate()
    {
        if (ready && (requested || Time.realtimeSinceStartupAsDouble >= nextSave))
            SaveNow();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) SaveNow();
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) SaveNow();
    }

    private void OnApplicationQuit() => SaveNow();

    private void OnDestroy()
    {
        if (active == this) active = null;
    }

    private void ScheduleNextSave()
    {
        requested = false;
        nextSave = Time.realtimeSinceStartupAsDouble + AutosaveSeconds;
    }

    private bool SaveNow()
    {
        if (!ready) return false;
        ScheduleNextSave();

        try
        {
            var progress = new GameProgress
            {
                gameplay = GameplaySaveData.Capture(references),
                quests = QuestSaveData.Capture(references),
                randomState = UnityEngine.Random.state
            };
            LocalSaveFile.Write(progress, newGame, recoveredBackup);
            newGame = false;
            recoveredBackup = false;
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError("Could not save the game. " + exception);
            return false;
        }
    }
}

[Serializable]
internal sealed class GameProgress
{
    public GameplaySaveData gameplay;
    public QuestSaveData quests;
    public UnityEngine.Random.State randomState;
}
