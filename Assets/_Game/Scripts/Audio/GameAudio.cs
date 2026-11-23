using UnityEngine;
using UnityEngine.SceneManagement;

namespace TuanziArena
{
    // One persistent 2D audio service. Scene listeners stay on the existing cameras.
    // UI survives scene loading; battle sounds and charge loops are cleared at scene changes.
    public sealed class GameAudio : MonoBehaviour
    {
        private static GameAudio instance;
        private static bool quitting;
        [SerializeField] private GameAudioSettings settings;
        private AudioSource button, charge, relay, result, death;
        private readonly AudioSource[] impacts = new AudioSource[6];
        private readonly GameSound[] impactCues = new GameSound[6];
        private readonly float[] impactStrength = new float[6];
        private readonly double[] nextImpact = new double[2];
        private int nextVoice;
        private Object chargeOwner;
        private GameSound resultCue;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { instance = null; quitting = false; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize() => GetInstance();
        private static GameAudio GetInstance()
        {
            if (!Application.isPlaying || quitting) return null;
            if (instance == null)
            {
                instance = FindObjectOfType<GameAudio>();
                if (instance == null) new GameObject("GameAudio").AddComponent<GameAudio>();
            }
            return instance;
        }

        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this; DontDestroyOnLoad(gameObject);
            if (settings == null) settings = Resources.Load<GameAudioSettings>("GameAudioSettings");
            button = Source("Button"); charge = Source("Charge"); relay = Source("Relay"); result = Source("Result");
            death = Source("Death");
            button.ignoreListenerPause = true;
            charge.loop = true;
            for (int i = 0; i < impacts.Length; i++) impacts[i] = Source("Impact_" + i);
            SceneManager.sceneLoaded += SceneLoaded;
        }

        private AudioSource Source(string name)
        {
            var host = new GameObject(name); host.transform.SetParent(transform, false);
            var source = host.AddComponent<AudioSource>();
            source.playOnAwake = false; source.spatialBlend = 0f; source.dopplerLevel = 0f;
            return source;
        }

        public static void Play(GameSound cue)
        {
            var audio = GetInstance();
            if (audio == null || audio.settings == null) return;
            if (cue == GameSound.Button) audio.PlayOn(audio.button, cue);
            else if (cue == GameSound.Relay) audio.PlayOn(audio.relay, cue);
            else if (cue == GameSound.Death)
            {
                AudioClip clip = audio.settings.death?.clip;
                if (clip == null) return;
                audio.Volume(audio.death, cue);
                // Deaths are presented in order; allow the previous voice's tail to finish.
                audio.death.PlayOneShot(clip);
            }
            else if (cue == GameSound.Victory || cue == GameSound.Defeat)
            {
                audio.ClearBattle(); audio.resultCue = cue; audio.PlayOn(audio.result, cue);
            }
        }

        public static void PlayImpact(bool wall, float speed)
        {
            var audio = GetInstance();
            if (audio == null || audio.settings == null || speed < audio.settings.minimumCollisionSpeed) return;
            int kind = wall ? 1 : 0;
            double now = Time.realtimeSinceStartupAsDouble;
            if (now < audio.nextImpact[kind]) return;
            GameSound cue = wall ? GameSound.WallCollision : GameSound.UnitCollision;
            if (audio.settings.Get(cue)?.clip == null) return;
            audio.nextImpact[kind] = now + Mathf.Max(0f, audio.settings.collisionCooldown);
            int voice = audio.nextVoice;
            for (int i = 0; i < audio.impacts.Length; i++)
                if (!audio.impacts[i].isPlaying) { voice = i; break; }
            audio.nextVoice = (voice + 1) % audio.impacts.Length;
            float strength = Mathf.Lerp(.35f, 1f, Mathf.InverseLerp(audio.settings.minimumCollisionSpeed,
                Mathf.Max(audio.settings.minimumCollisionSpeed + .01f, audio.settings.fullCollisionSpeed), speed));
            audio.impactCues[voice] = cue; audio.impactStrength[voice] = strength;
            audio.PlayOn(audio.impacts[voice], cue, strength);
        }

        public static void SetCharging(Object owner, bool active, float power)
        {
            if (!active) { StopCharge(owner); return; }
            var audio = GetInstance();
            if (audio == null || audio.settings == null || owner == null) return;
            AudioClip clip = audio.settings.charge?.clip;
            if (clip == null) { StopCharge(owner); return; }
            if (audio.chargeOwner != owner || audio.charge.clip != clip || !audio.charge.isPlaying)
            {
                audio.chargeOwner = owner;
                audio.PlayOn(audio.charge, GameSound.Charge);
            }
            audio.charge.pitch = Mathf.Lerp(audio.settings.chargeMinPitch, audio.settings.chargeMaxPitch, Mathf.Clamp01(power));
        }

        public static void StopCharge(Object owner)
        {
            if (instance == null || instance.chargeOwner != owner) return;
            instance.charge.Stop(); instance.chargeOwner = null;
        }
        public static void StopRelay() { if (instance != null) instance.relay.Stop(); }
        public static void StopBattleSounds() { if (instance != null) instance.ClearBattle(); }

        private void PlayOn(AudioSource source, GameSound cue, float strength = 1f)
        {
            var slot = settings.Get(cue);
            if (slot?.clip == null) return;
            source.clip = slot.clip; source.pitch = 1f;
            Volume(source, cue, strength); source.Play();
        }
        private void Volume(AudioSource source, GameSound cue, float strength = 1f)
        {
            source.mute = settings.mute;
            source.volume = Mathf.Clamp01(settings.masterVolume) * Mathf.Clamp01(settings.Get(cue)?.volume ?? 0f) * strength;
        }
        private void Update()
        {
            if (settings == null) return;
            if (chargeOwner == null && charge.isPlaying) charge.Stop();
            Volume(button, GameSound.Button); Volume(charge, GameSound.Charge); Volume(relay, GameSound.Relay); Volume(result, resultCue);
            Volume(death, GameSound.Death);
            for (int i = 0; i < impacts.Length; i++) Volume(impacts[i], impactCues[i], impactStrength[i]);
        }
        private void ClearBattle()
        {
            charge.Stop(); chargeOwner = null; relay.Stop(); result.Stop(); death.Stop();
            foreach (var source in impacts) source.Stop();
            nextImpact[0] = nextImpact[1] = 0;
        }
        private void SceneLoaded(Scene scene, LoadSceneMode mode) => ClearBattle();
        private void OnApplicationFocus(bool focused) { if (!focused) { charge.Stop(); chargeOwner = null; } }
        private void OnApplicationQuit() => quitting = true;
        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= SceneLoaded;
            if (instance == this) instance = null;
        }
    }
}
