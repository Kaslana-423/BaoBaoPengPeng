using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace TuanziArena.Editor
{
    // Batch-only Play validation in a disposable project copy; exits the editor when complete.
    [InitializeOnLoad]
    public static class CharacterAppearanceChecks
    {
        private const string Pending = "TuanziCharacterAppearanceChecks";
        private static PrototypeSession session;
        private static UnitActor[] units;
        private static int stage;
        private static double started;
        static CharacterAppearanceChecks() { EditorApplication.playModeStateChanged += Changed; EditorApplication.update += Tick; }
        public static void RunBatch()
        {
            try
            {
                EditorSceneManager.OpenScene("Assets/Scenes/SC_Battle.unity");
                TurnAndAIChecks.Run(); CombatChecks.Run();
                SessionState.SetBool(Pending, true); EditorApplication.EnterPlaymode();
            }
            catch (Exception e) { Fail(e); }
        }
        private static void Changed(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Pending, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                session = UnityEngine.Object.FindObjectOfType<PrototypeSession>(); session.Flow.AI.enabled = false;
                units = new UnitActor[6]; int p = 0, e = 3;
                foreach (UnitActor unit in session.Flow.Turns.Units) units[unit.Team == UnitTeam.Player ? p++ : e++] = unit;
                started = EditorApplication.timeSinceStartup; stage = 0;
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(Pending, false); Debug.Log("TUANZI_CHARACTER_APPEARANCE_PASSED"); EditorApplication.Exit(0);
            }
        }
        private static void Tick()
        {
            if (!SessionState.GetBool(Pending, false) || !EditorApplication.isPlaying || session == null) return;
            try
            {
                if (stage == 0 && EditorApplication.timeSinceStartup - started > 0.3)
                {
                    foreach (UnitActor unit in units) CheckActor(unit);
                    // The actual launch entry clears the dragging expression immediately.
                    units[0].SetSelected(true);
                    Check(session.TryLaunch(units[0], Vector2.right), "Player launch.");
                    Check(units[0].VisualState == UnitVisualState.Dizzy && units[0].BodyVisual.sprite == units[0].DizzySprite, "Launch ends drag and shows moving art.");
                    foreach (UnitActor unit in units) unit.StopMotion();
                    session.RestartBattle();
                    Capture("CharacterNormalPreview.png");
                    units[0].SetSelected(true);
                    units[1].SetVelocity(Vector2.right);
                    units[4].SetVelocity(Vector2.left);
                    Time.timeScale = 0f; stage = 1; started = EditorApplication.timeSinceStartup;
                }
                else if (stage == 1 && EditorApplication.timeSinceStartup - started > 0.2)
                {
                    // No fixed step while paused: velocities should still retain dizzy expressions.
                    Check(units[1].BodyVisual.sprite == units[1].DizzySprite && units[4].BodyVisual.sprite == units[4].DizzySprite, "Pause preserves player/enemy movement expressions.");
                    // Player input cancels selection when play is paused. Apply explicit drag only
                    // for this rendered comparison, then test cancel and death in the same frame.
                    units[0].SetSelected(true); Capture("CharacterStatesPreview.png");
                    units[0].SetSelected(false);
                    Check(units[0].BodyVisual.sprite == units[0].HeadSprite, "Cancel returns to normal.");
                    UnitActor victim = units[4];
                    victim.TakeDamage(999, Vector2.up);
                    UnitDeathVisual death = victim.GetComponent<UnitDeathVisual>();
                    DeathPresentationSettings settings = Resources.Load<DeathPresentationSettings>("DeathPresentationSettings");
                    death.Animate(0.4f, Vector2.up, settings, 5f);
                    Vector3 deathPosition = victim.BodyVisual.transform.position, deathScale = victim.BodyVisual.transform.localScale;
                    victim.RefreshAppearance();
                    Check(victim.BodyVisual.transform.position == deathPosition && victim.BodyVisual.transform.localScale == deathScale, "Appearance never overrides death flight.");
                    session.RestartBattle(); Time.timeScale = 1f;
                    foreach (UnitActor unit in units) Check(unit.BodyVisual.sprite == unit.HeadSprite && unit.VisualState == UnitVisualState.Normal && unit.BodyVisual.gameObject.activeSelf, "Restart/respawn restores normal artwork.");
                    Debug.Log("TUANZI_CHARACTER_STATES_PASSED: all six assigned sprite sets; white tint; placeholder eyes hidden; collider-relative sizing; normal/drag/dizzy; velocity hysteresis; launch/cancel; passive enemy motion; pause; missing-sprite fallback; death flight protection; restart; unchanged collider/root/physics settings.");
                    session = null; EditorApplication.ExitPlaymode();
                }
            }
            catch (Exception e) { Fail(e); }
        }
        private static void CheckActor(UnitActor unit)
        {
            CircleCollider2D shape = unit.GetComponent<CircleCollider2D>();
            float radius = shape.radius, mass = unit.Body.mass;
            Vector2 offset = shape.offset; Vector3 rootScale = unit.transform.localScale, rootPosition = unit.transform.position;
            PhysicsMaterial2D material = shape.sharedMaterial;
            Check(unit.HeadSprite != null && unit.DragSprite != null && unit.DizzySprite != null, "Three source sprites assigned: " + unit.name);
            Check(unit.BodyVisual.sprite == unit.HeadSprite && unit.BodyVisual.color == Color.white, "Normal artwork without team tint.");
            foreach (SpriteRenderer image in unit.BodyVisual.GetComponentsInChildren<SpriteRenderer>(true))
                if (image.name.StartsWith("Eye_")) Check(!image.enabled, "Old eyes hidden.");
            foreach (UnitVisualState state in new[] { UnitVisualState.Normal, UnitVisualState.Dragging, UnitVisualState.Dizzy })
            {
                unit.StopMotion(); unit.SetSelected(state == UnitVisualState.Dragging);
                if (state == UnitVisualState.Dizzy) unit.SetVelocity(Vector2.right);
                Sprite expected = state == UnitVisualState.Normal ? unit.HeadSprite : state == UnitVisualState.Dragging ? unit.DragSprite : unit.DizzySprite;
                Check(unit.VisualState == state && unit.BodyVisual.sprite == expected, "Correct state sprite.");
                Vector3 size = unit.BodyVisual.bounds.size;
                float desired = radius * 2f * Mathf.Max(Mathf.Abs(unit.transform.lossyScale.x), Mathf.Abs(unit.transform.lossyScale.y)) * 1.15f;
                Check(Mathf.Abs(Mathf.Max(size.x, size.y) - desired) < 0.005f, "Sprite size follows collider diameter, regardless of imported PPU.");
                Check(Vector2.Distance(unit.BodyVisual.bounds.center, shape.transform.TransformPoint(offset)) < 0.005f, "Sprite centred on collider.");
            }
            unit.SetVelocity(Vector2.right * 0.15f); Check(unit.VisualState == UnitVisualState.Dizzy, "Moving hysteresis.");
            unit.SetVelocity(Vector2.right * 0.05f); Check(unit.VisualState == UnitVisualState.Normal, "Low speed returns to normal.");
            unit.SetVelocity(Vector2.right * 0.15f); Check(unit.VisualState == UnitVisualState.Normal, "Residual drift does not enter dizzy.");
            Sprite drag = unit.DragSprite, dizzy = unit.DizzySprite;
            unit.DragSprite = null; unit.DizzySprite = null; unit.SetSelected(true);
            Check(unit.BodyVisual.sprite == unit.HeadSprite, "Missing drag falls back to normal.");
            unit.SetSelected(false); unit.SetVelocity(Vector2.right);
            Check(unit.BodyVisual.sprite == unit.HeadSprite, "Missing dizzy falls back to normal.");
            unit.DragSprite = drag; unit.DizzySprite = dizzy; unit.StopMotion();
            Check(shape.radius == radius && shape.offset == offset && shape.sharedMaterial == material && unit.Body.mass == mass &&
                unit.transform.localScale == rootScale && unit.transform.position == rootPosition, "Physics and root never change for visual swaps.");
        }
        private static void Capture(string name)
        {
            Camera camera = Camera.main; var target = new RenderTexture(1280, 720, 24);
            RenderTexture oldTarget = camera.targetTexture, oldActive = RenderTexture.active; float aspect = camera.aspect;
            camera.targetTexture = target; camera.aspect = 1280f / 720f;
            Canvas[] canvases = UnityEngine.Object.FindObjectsOfType<Canvas>();
            var changed = new System.Collections.Generic.List<Canvas>();
            foreach (Canvas canvas in canvases)
            {
                if (canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                changed.Add(canvas); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1f;
                CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
                if (scaler != null) typeof(CanvasScaler).GetMethod("Handle", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(scaler, null);
            }
            Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = target;
            var texture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); texture.Apply();
            File.WriteAllBytes(Path.Combine(Directory.GetParent(Application.dataPath).FullName, name), texture.EncodeToPNG());
            foreach (Canvas canvas in changed) { canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null; }
            camera.targetTexture = oldTarget; camera.aspect = aspect; RenderTexture.active = oldActive;
            UnityEngine.Object.Destroy(texture); UnityEngine.Object.Destroy(target);
        }
        private static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
        private static void Fail(Exception e)
        {
            SessionState.SetBool(Pending, false); Time.timeScale = 1f; Debug.LogException(e); EditorApplication.Exit(1);
        }
    }
}
