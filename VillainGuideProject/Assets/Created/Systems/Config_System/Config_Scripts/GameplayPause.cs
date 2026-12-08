using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class GameplayPause
{
    private static readonly List<(Animator animator, float speed)> Animators = new();
    private static readonly HashSet<object> ClockOwners = new();
    private static readonly object ScenePauseOwner = new();
    private static List<Tween> playingTweens;
    private static double pausedAt;
    private static double realtimePausedAt;
    private static double pausedDuration;
    private static double realtimePausedDuration;
    private static double advancedGameTime;

    internal static bool IsPaused => ClockOwners.Count > 0;
    internal static bool IsScenePaused => ClockOwners.Contains(ScenePauseOwner);
    internal static double TimeAsDouble => (IsPaused ? pausedAt : Time.timeAsDouble) - pausedDuration
        + advancedGameTime;
    internal static float TimeSeconds => (float)TimeAsDouble;
    internal static double Realtime => (IsPaused ? realtimePausedAt : Time.realtimeSinceStartupAsDouble)
        - realtimePausedDuration;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        ClockOwners.Clear();
        pausedDuration = 0;
        realtimePausedDuration = 0;
        advancedGameTime = 0;
        Animators.Clear();
        playingTweens = null;
    }

    internal static void AdvanceGameTime(double seconds)
    {
        if (seconds > 0 && !double.IsNaN(seconds) && !double.IsInfinity(seconds))
            advancedGameTime += seconds;
    }

    internal static void Pause(Scene scene)
    {
        if (IsScenePaused)
            return;

        PauseClock(ScenePauseOwner);

        playingTweens = DOTween.PlayingTweens();
        if (playingTweens != null)
        {
            foreach (Tween tween in playingTweens)
                tween.Pause();
        }

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Animator animator in root.GetComponentsInChildren<Animator>())
            {
                Animators.Add((animator, animator.speed));
                animator.speed = 0f;
            }
        }
    }

    internal static void Resume()
    {
        if (!IsScenePaused)
            return;

        ResumeClock(ScenePauseOwner);

        foreach (var entry in Animators)
        {
            if (entry.animator != null)
                entry.animator.speed = entry.speed;
        }
        Animators.Clear();

        if (playingTweens == null)
            return;

        foreach (Tween tween in playingTweens)
        {
            if (tween.IsActive())
                tween.Play();
        }
        playingTweens = null;
    }

    internal static void PauseClock(object owner)
    {
        if (!ClockOwners.Add(owner) || ClockOwners.Count != 1)
            return;

        pausedAt = Time.timeAsDouble;
        realtimePausedAt = Time.realtimeSinceStartupAsDouble;
    }

    internal static void ResumeClock(object owner)
    {
        if (!ClockOwners.Remove(owner) || ClockOwners.Count != 0)
            return;

        pausedDuration += Time.timeAsDouble - pausedAt;
        realtimePausedDuration += Time.realtimeSinceStartupAsDouble - realtimePausedAt;
    }
}
