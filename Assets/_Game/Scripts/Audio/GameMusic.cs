using UnityEngine;
using UnityEngine.SceneManagement;

namespace TuanziArena
{
    // Lives across scenes so the previous music can finish fading after its scene unloads.
    public sealed class GameMusic : MonoBehaviour
    {
        private static GameMusic instance;
        [SerializeField] private GameMusicSettings settings;
        private readonly AudioSource[] sources = new AudioSource[2];
        private readonly float[] gain = new float[2];
        private readonly float[] from = new float[2];
        private readonly float[] target = new float[2];
        private float elapsed, duration;
        private string scenePath;
        private AudioClip requestedClip;
        private float requestedVolume;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            if (instance == null) instance = FindObjectOfType<GameMusic>();
            if (instance == null) new GameObject("GameMusic").AddComponent<GameMusic>();
        }

        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);
            if (settings == null) settings = Resources.Load<GameMusicSettings>("GameMusicSettings");
            for (int i = 0; i < sources.Length; i++)
            {
                var host = new GameObject("BGM_" + i);
                host.transform.SetParent(transform, false);
                var source = host.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = 0f;
                source.dopplerLevel = 0f;
                source.volume = 0f;
                sources[i] = source;
            }
            SceneManager.sceneLoaded += SceneLoaded;
            SceneManager.activeSceneChanged += ActiveSceneChanged;
        }

        private void Start() => RefreshScene(SceneManager.GetActiveScene());
        private void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene == SceneManager.GetActiveScene()) RefreshScene(scene);
        }
        private void ActiveSceneChanged(Scene previous, Scene next) => RefreshScene(next);

        private void RefreshScene(Scene scene)
        {
            if (!scene.IsValid() || settings == null) return;
            var entry = settings.FindScene(scene.path);
            AudioClip clip = entry?.clip;
            float volume = entry == null ? 0f : Mathf.Clamp01(entry.volume);
            if (scenePath == scene.path && requestedClip == clip && Mathf.Approximately(requestedVolume, volume)) return;
            scenePath = scene.path;
            requestedClip = clip;
            requestedVolume = volume;

            int incoming = -1;
            if (clip != null)
            {
                // Sharing a track between scenes keeps its playback position.
                for (int i = 0; i < sources.Length; i++)
                    if (sources[i].clip == clip && sources[i].isPlaying) { incoming = i; break; }
                if (incoming < 0)
                {
                    incoming = gain[0] <= gain[1] ? 0 : 1;
                    sources[incoming].Stop();
                    gain[incoming] = 0f;
                    sources[incoming].volume = 0f;
                    sources[incoming].clip = clip;
                    sources[incoming].mute = settings.mute;
                    sources[incoming].Play();
                }
            }
            for (int i = 0; i < sources.Length; i++)
            {
                from[i] = gain[i];
                target[i] = i == incoming ? volume : 0f;
            }
            elapsed = 0f;
            duration = Mathf.Max(0f, settings.crossfadeSeconds);
        }

        private void Update()
        {
            if (settings == null) return;
            elapsed += Time.unscaledDeltaTime;
            float t = duration <= 0f ? 1f : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            for (int i = 0; i < sources.Length; i++)
            {
                gain[i] = Mathf.Lerp(from[i], target[i], t);
                sources[i].volume = gain[i] * Mathf.Clamp01(settings.masterVolume);
                sources[i].mute = settings.mute;
                if (t >= 1f && target[i] == 0f && sources[i].clip != null)
                {
                    sources[i].Stop();
                    sources[i].clip = null;
                }
            }
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= SceneLoaded;
            SceneManager.activeSceneChanged -= ActiveSceneChanged;
            if (instance == this) instance = null;
        }
    }
}
