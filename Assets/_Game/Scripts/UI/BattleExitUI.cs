using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TuanziArena
{
    [DisallowMultipleComponent, DefaultExecutionOrder(-10000)]
    public sealed class BattleExitUI : MonoBehaviour
    {
        [SerializeField] private GameObject overlay;
        [SerializeField] private RectTransform card;
        [SerializeField] private CanvasGroup fade;
        [SerializeField] private Button cancelButton, exitButton;
        [SerializeField, Min(0f)] private float enterSeconds = .18f;
        private bool ownsPause, quitting;
        private GameObject previousSelection;
        public bool IsVisible => ownsPause;
        public Button CancelButton => cancelButton;
        public Button ExitButton => exitButton;

        public void Configure(GameObject root, RectTransform panel, CanvasGroup group, Button cancel, Button exit)
        {
            overlay = root; card = panel; fade = group; cancelButton = cancel; exitButton = exit;
        }

        private void Awake()
        {
            overlay.SetActive(false);
            cancelButton.onClick.AddListener(Cancel);
            exitButton.onClick.AddListener(ConfirmExit);
        }

        private void Update()
        {
            if (quitting || !Input.GetKeyDown(KeyCode.Escape)) return;
            if (ownsPause) Cancel(); else Open();
        }

        public void Open()
        {
            if (ownsPause || quitting || BattlePause.IsOpen) return;
            ownsPause = true; BattlePause.Begin();
            previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            foreach (PlayerInputController input in FindObjectsOfType<PlayerInputController>()) input.CancelAim();
            overlay.SetActive(true);
            cancelButton.interactable = exitButton.interactable = true;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(cancelButton.gameObject);
            GameAudio.Play(GameSound.Button);
            StopAllCoroutines(); StartCoroutine(AnimateIn());
        }

        public void Cancel()
        {
            if (!ownsPause || quitting) return;
            GameAudio.Play(GameSound.Button);
            Close();
        }

        private void Close()
        {
            StopAllCoroutines(); overlay.SetActive(false);
            if (!ownsPause) return;
            ownsPause = false; BattlePause.End();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(
                previousSelection != null && previousSelection.activeInHierarchy ? previousSelection : null);
        }

        public void ConfirmExit()
        {
            if (!ownsPause || quitting) return;
            quitting = true; cancelButton.interactable = exitButton.interactable = false;
            GameAudio.Play(GameSound.Button);
            StartCoroutine(Quit());
        }

        private IEnumerator Quit()
        {
            yield return new WaitForSecondsRealtime(.12f);
            GameAudio.StopBattleSounds();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private IEnumerator AnimateIn()
        {
            for (float t = 0f; t < enterSeconds; t += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(t / enterSeconds);
                card.localScale = Vector3.one * Mathf.Lerp(.94f, 1f, Mathf.SmoothStep(0f, 1f, p));
                fade.alpha = Mathf.Clamp01(p * 2f);
                yield return null;
            }
            card.localScale = Vector3.one; fade.alpha = 1f;
        }

        private void OnDisable() { if (overlay != null) Close(); }
    }
}
