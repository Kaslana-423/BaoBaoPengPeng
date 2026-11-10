using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TuanziArena
{
    public sealed class StartMenuUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup menuGroup;
        [SerializeField] private Button startButton;
        [SerializeField] private Button quitButton;
        [Tooltip("从此配置的 Battles 中随机选择已加入 Build Settings 的场景。")]
        [SerializeField] private GameMusicSettings musicSettings;
        [SerializeField, Min(0f)] private float fadeSeconds = .25f;
        [Tooltip("开始按钮被隐藏时，支持当前场景的「点击任意键进入」提示。显示按钮时仍按按钮操作。")]
        [SerializeField] private bool anyKeyWhenStartButtonHidden = true;
        private bool busy;

        private void OnEnable()
        {
            Time.timeScale = 1f;
            busy = false;
            if (musicSettings == null) musicSettings = Resources.Load<GameMusicSettings>("GameMusicSettings");
            menuGroup.alpha = 1f;
            SetInteractable(true);
        }

        private void Update()
        {
            if (!busy && anyKeyWhenStartButtonHidden && startButton != null
                && !startButton.gameObject.activeInHierarchy && UnityEngine.Input.anyKeyDown)
                StartGame();
        }

        // Wired as persistent Button.onClick callbacks in PF_StartMenu.
        public void StartGame()
        {
            if (busy) return;
            GameAudio.Play(GameSound.Button);
            if (musicSettings == null || !musicSettings.TryPickBattle(out string battleScenePath))
            {
                Debug.LogError("没有可进入的战斗场景，请检查 GameMusicSettings 的 Battles 和 Build Settings。", this);
                return;
            }
            busy = true;
            SetInteractable(false);
            StartCoroutine(EnterBattle(battleScenePath));
        }

        private IEnumerator EnterBattle(string battleScenePath)
        {
            Time.timeScale = 1f;
            float duration = Mathf.Max(0f, fadeSeconds);
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                menuGroup.alpha = 1f - Mathf.SmoothStep(0f, 1f, elapsed / duration);
                yield return null;
            }
            menuGroup.alpha = 0f;
            AsyncOperation loading = SceneManager.LoadSceneAsync(battleScenePath, LoadSceneMode.Single);
            if (loading == null)
            {
                busy = false; menuGroup.alpha = 1f; SetInteractable(true);
                yield break;
            }
            while (!loading.isDone) yield return null;
        }

        public void EndAdventure()
        {
            if (busy) return;
            GameAudio.Play(GameSound.Button);
            busy = true;
            SetInteractable(false);
            StartCoroutine(QuitAfterFeedback());
        }

        private IEnumerator QuitAfterFeedback()
        {
            yield return new WaitForSecondsRealtime(.12f);
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void SetInteractable(bool value)
        {
            menuGroup.interactable = value;
            startButton.interactable = value;
            quitButton.interactable = value;
        }
    }
}
