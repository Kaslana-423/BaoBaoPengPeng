using System.Collections;
using UnityEngine;

namespace TuanziArena
{
    // A clock for battle presentations: ordinary hit-stop still animates, the exit menu freezes it.
    public static class BattlePause
    {
        public static bool IsOpen { get; private set; }
        public static bool InputBlocked => IsOpen || Time.frameCount == closedFrame;
        public static float DeltaTime => IsOpen ? 0f : Time.unscaledDeltaTime;
        public static double Now => (IsOpen ? openedAt : Time.realtimeSinceStartupAsDouble) - pausedSeconds;
        private static double openedAt, pausedSeconds;
        private static float resumeScale;
        private static bool resumeAudioPause;
        private static int closedFrame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            IsOpen = false; openedAt = pausedSeconds = 0; closedFrame = -1;
            AudioListener.pause = false;
        }

        internal static void Begin()
        {
            if (IsOpen) return;
            openedAt = Time.realtimeSinceStartupAsDouble;
            resumeScale = Time.timeScale; resumeAudioPause = AudioListener.pause;
            IsOpen = true; Time.timeScale = 0f; AudioListener.pause = true;
        }

        internal static void End()
        {
            if (!IsOpen) return;
            pausedSeconds += Time.realtimeSinceStartupAsDouble - openedAt;
            IsOpen = false; closedFrame = Time.frameCount;
            Time.timeScale = resumeScale; AudioListener.pause = resumeAudioPause;
        }

        // If an underlying pause owner is cancelled by loss of focus, release it beneath the menu.
        public static void RestoreTimeScale(float value)
        {
            if (IsOpen) resumeScale = value;
            else if (Time.timeScale == 0f) Time.timeScale = value;
        }

        public static IEnumerator NextFrame()
        {
            yield return null;
            while (IsOpen) yield return null;
        }

        public static IEnumerator Delay(float seconds)
        {
            double until = Now + Mathf.Max(0f, seconds);
            do { yield return NextFrame(); } while (Now < until);
        }
    }
}
