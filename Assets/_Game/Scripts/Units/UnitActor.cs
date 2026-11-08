using System;
using UnityEngine;

namespace TuanziArena
{
    public enum UnitTeam { Player, Enemy }
    public enum UnitVisualState { Normal, Dragging, Dizzy }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class UnitActor : MonoBehaviour
    {
        [SerializeField] private UnitData data;
        [SerializeField] private UnitTeam team;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private SpriteRenderer selectionIndicator;

        [SerializeField] public Sprite HeadSprite;
        [SerializeField] public Sprite DragSprite;
        [SerializeField] public Sprite DizzySprite;

        [Header("角色外观（仅调整 Visual，不改变碰撞体）")]
        [Tooltip("图片最长边相对碰撞体直径的比例。1 = 与直径一致。")]
        [SerializeField, Min(0.1f)] private float visualSizeRatio = 1.15f;
        [Tooltip("实际移动速度达到此值时切换为眩晕图，包括被动碰撞与接力。")]
        [SerializeField, Min(0.01f)] private float dizzyEnterSpeed = 0.2f;
        [Tooltip("速度低于此值时恢复普通图，避免临界速度附近频繁切换。")]
        [SerializeField, Min(0f)] private float dizzyExitSpeed = 0.1f;

        [Header("半透明阵营圆环")]
        [SerializeField] private bool showTeamRing = true;
        [Tooltip("圆环外径相对角色图片最长边的比例。")]
        [SerializeField, Range(1.05f, 1.8f)] private float teamRingSizeRatio = 1.25f;
        [SerializeField] private Color playerRingColor = new Color(0.16f, 0.70f, 1f, 0.55f);
        [SerializeField] private Color enemyRingColor = new Color(1f, 0.25f, 0.36f, 0.55f);
        private UnitTeamRing teamRing;

        private bool selectedForDrag, movingVisual;
        private SpriteRenderer cachedVisual;
        private SpriteRenderer[] placeholderEyes;
        private bool[] placeholderEyeStates;
        private Sprite fittedSprite;
        private float fittedDiameter;
        private Vector3 fittedParentScale;
        private Vector2 fittedOffset;
        public UnitVisualState VisualState { get; private set; }

        private Rigidbody2D body;
        [SerializeField, Tooltip("Runtime health. Reset from UnitData when a battle starts.")]
        private int currentHealth;
        private bool healthInitialized;
        private int pendingRespawnHealth = -1;
        private Color livingColor;
        private Vector2 spawnPosition;
        private bool spawnRecorded;
        public event Action<UnitActor> StatsChanged;
        public event Action<UnitActor> Defeated;
        public event Action<UnitActor> Respawned;
        public UnitData Data => data;
        public SpriteRenderer BodyVisual => visual;
        public Vector2 LastHitDirection { get; private set; } = Vector2.up;
        public UnitTeam Team => team;
        public Rigidbody2D Body => body != null ? body : body = GetComponent<Rigidbody2D>();
        public int MaxHealth => data != null ? Mathf.Max(1, data.maxHealth) : 0;
        public int AttackPower => data != null ? Mathf.Max(0, data.attackPower) : 0;
        public int CurrentHealth { get { EnsureHealth(); return currentHealth; } }
        public bool IsAlive => data != null && CurrentHealth > 0;
        public bool CanLaunch => isActiveAndEnabled && Body.simulated && IsAlive;
        public Vector2 SpawnPosition { get { RecordSpawn(); return spawnPosition; } }

        private void Awake()
        {
            ApplyConfiguration();
            RecordSpawn();
            EnsureHealth();
            SetSelected(false);
        }

        public void Configure(UnitData configuration, UnitTeam unitTeam,
            SpriteRenderer bodyVisual, SpriteRenderer indicator)
        {
            data = configuration;
            team = unitTeam;
            visual = bodyVisual;
            selectionIndicator = indicator;
            ApplyConfiguration();
            RecordSpawn();
            pendingRespawnHealth = -1;
            ResetHealth();
            SetSelected(false);
        }

        private void EnsureHealth()
        {
            if (healthInitialized) return;
            currentHealth = MaxHealth;
            healthInitialized = true;
        }

        private void RecordSpawn()
        {
            if (spawnRecorded) return;
            spawnPosition = transform.position;
            spawnRecorded = true;
        }

        public void RespawnAtSpawn() => RespawnAt(SpawnPosition);

        // A temporary safe placement must never change the recorded initial spawn.
        public void RespawnAt(Vector2 position)
        {
            RecordSpawn();
            Body.simulated = false;
            StopMotion();
            RigidbodyInterpolation2D interpolation = Body.interpolation;
            Body.interpolation = RigidbodyInterpolation2D.None;
            Body.position = position;
            Body.rotation = 0f;
            // A disabled body's transform may still hold its old interpolated pose. Synchronize
            // both while simulation is off, so re-enabling cannot overwrite the spawn position.
            transform.SetPositionAndRotation(new Vector3(position.x, position.y, transform.position.z), Quaternion.identity);
            SetSelected(false);
            ResetHealth();
            Body.position = position;
            StopMotion();
            Body.interpolation = interpolation;
            Respawned?.Invoke(this);
        }

        public void ResetHealth()
        {
            // A self-inflicted hazard death restores the health the unit had before the fatal hit,
            // so suicide cannot be used as a free full heal.
            currentHealth = pendingRespawnHealth >= 0
                ? Mathf.Clamp(pendingRespawnHealth, 1, Mathf.Max(1, MaxHealth))
                : MaxHealth;
            pendingRespawnHealth = -1;
            healthInitialized = true;
            Body.simulated = true;
            GetComponent<CircleCollider2D>().enabled = true;
            if (visual != null) visual.color = livingColor;
            RefreshAppearance(true);
            StatsChanged?.Invoke(this);
        }

        // Only used by self-inflicted hazard damage: the next respawn restores this value.
        public void SetRespawnHealth(int health) =>
            pendingRespawnHealth = Mathf.Clamp(health, 1, Mathf.Max(1, MaxHealth));

        public void ClearRespawnHealth() => pendingRespawnHealth = -1;

        public void TakeDamage(int amount) => TakeDamage(amount, Vector2.up);

        public void TakeDamage(int amount, Vector2 hitDirection)
        {
            if (amount <= 0 || !IsAlive) return;
            LastHitDirection = hitDirection.sqrMagnitude > 0.0001f ? hitDirection.normalized : Vector2.up;
            currentHealth = Mathf.Max(0, currentHealth - amount);
            if (currentHealth == 0)
            {
                StopMotion();
                Body.simulated = false;
                GetComponent<CircleCollider2D>().enabled = false;
                SetSelected(false);
            }
            StatsChanged?.Invoke(this);
            if (currentHealth == 0) Defeated?.Invoke(this);
        }

        private void ApplyConfiguration()
        {
            Body.bodyType = RigidbodyType2D.Dynamic;
            Body.gravityScale = 0f;
            Body.constraints = RigidbodyConstraints2D.FreezeRotation;
            Body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            Body.interpolation = RigidbodyInterpolation2D.Interpolate;
            if (data == null) return;

            Body.mass = Mathf.Max(0.01f, data.mass);
#if UNITY_6000_0_OR_NEWER
            Body.linearDamping = Mathf.Max(0.01f, data.linearDamping);
#else
            Body.drag = Mathf.Max(0.01f, data.linearDamping);
#endif
            GetComponent<CircleCollider2D>().sharedMaterial = data.physicsMaterial;
            if (visual == null) return;
            livingColor = team == UnitTeam.Player ? data.playerColor : data.enemyColor;
            RefreshAppearance(true);
        }

        public bool TryLaunch(Vector2 impulse)
        {
            if (!CanLaunch || impulse.sqrMagnitude < 0.0001f) return false;
            Body.AddForce(impulse * data.launchMultiplier, ForceMode2D.Impulse);
            SetSelected(false);
            return true;
        }

        // Scene hazards drive the body directly: they overwrite the velocity instead of queueing a force,
        // so the result is exact and can be followed by a speed cap in the same call.
        public void SetVelocity(Vector2 velocity)
        {
            if (!Body.simulated) return;
#if UNITY_6000_0_OR_NEWER
            Body.linearVelocity = velocity;
#else
            Body.velocity = velocity;
#endif
            RefreshAppearance();
        }

        public Vector2 Velocity
        {
            get
            {
#if UNITY_6000_0_OR_NEWER
                return Body.linearVelocity;
#else
                return Body.velocity;
#endif
            }
        }

        public float SpeedSquared
        {
            get
            {
#if UNITY_6000_0_OR_NEWER
                return Body.linearVelocity.sqrMagnitude;
#else
                return Body.velocity.sqrMagnitude;
#endif
            }
        }

        public void StopMotion()
        {
#if UNITY_6000_0_OR_NEWER
            Body.linearVelocity = Vector2.zero;
#else
            Body.velocity = Vector2.zero;
#endif
            Body.angularVelocity = 0f;
            RefreshAppearance();
        }

        public void SetSelected(bool selected)
        {
            selectedForDrag = selected;
            if (selectionIndicator != null) selectionIndicator.enabled = selected;
            RefreshAppearance();
        }

        private void Update() => RefreshAppearance();

        // Uses velocity rather than the acting shooter: allies and enemies knocked into motion,
        // booster launches and relay impulses all receive the same moving expression.
        public void RefreshAppearance(bool resetToNormal = false)
        {
            if (visual == null || data == null || (!resetToNormal && !IsAlive)) return;
            // Death owns the visual transform until it restores it immediately before respawning.
            if (resetToNormal) { selectedForDrag = false; movingVisual = false; }
            else
            {
                float threshold = movingVisual ? Mathf.Min(dizzyExitSpeed, dizzyEnterSpeed) : dizzyEnterSpeed;
                movingVisual = Body.simulated && SpeedSquared > threshold * threshold;
            }
            VisualState = selectedForDrag ? UnitVisualState.Dragging : movingVisual ? UnitVisualState.Dizzy : UnitVisualState.Normal;
            Sprite normal = HeadSprite != null ? HeadSprite : data.sprite;
            Sprite desired = VisualState == UnitVisualState.Dragging && DragSprite != null ? DragSprite :
                VisualState == UnitVisualState.Dizzy && DizzySprite != null ? DizzySprite : normal;
            bool custom = desired != null && (desired == HeadSprite || desired == DragSprite || desired == DizzySprite);
            visual.sprite = desired;
            visual.color = custom ? Color.white : livingColor;

            if (cachedVisual != visual)
            {
                cachedVisual = visual;
                fittedSprite = null;
                var eyes = new System.Collections.Generic.List<SpriteRenderer>();
                foreach (SpriteRenderer child in visual.GetComponentsInChildren<SpriteRenderer>(true))
                    if (child != visual && (child.name == "Eye_Left" || child.name == "Eye_Right")) eyes.Add(child);
                placeholderEyes = eyes.ToArray();
                placeholderEyeStates = new bool[placeholderEyes.Length];
                for (int i = 0; i < placeholderEyes.Length; i++) placeholderEyeStates[i] = placeholderEyes[i].enabled;
            }
            for (int i = 0; i < placeholderEyes.Length; i++)
                if (placeholderEyes[i] != null) placeholderEyes[i].enabled = !custom && placeholderEyeStates[i];
            FitVisual(desired);
            if (Application.isPlaying)
            {
                if (teamRing == null) teamRing = GetComponent<UnitTeamRing>();
                if (teamRing == null) teamRing = gameObject.AddComponent<UnitTeamRing>();
                teamRing.Configure(this, showTeamRing, teamRingSizeRatio,
                    team == UnitTeam.Player ? playerRingColor : enemyRingColor);
            }
        }

        private void FitVisual(Sprite sprite)
        {
            // Never scale the physics root, even if a future prefab binds its root renderer here.
            if (sprite == null || visual.transform == transform) return;
            CircleCollider2D circle = GetComponent<CircleCollider2D>();
            Vector3 rootScale = transform.lossyScale;
            float diameter = circle.radius * 2f * Mathf.Max(Mathf.Abs(rootScale.x), Mathf.Abs(rootScale.y)) *
                Mathf.Max(0.1f, visualSizeRatio);
            Transform imageTransform = visual.transform;
            Vector3 parentScale = imageTransform.parent != null ? imageTransform.parent.lossyScale : Vector3.one;
            if (fittedSprite == sprite && Mathf.Approximately(fittedDiameter, diameter) &&
                fittedParentScale == parentScale && fittedOffset == circle.offset) return;
            Vector3 size = sprite.bounds.size;
            float extent = Mathf.Max(size.x * Mathf.Abs(parentScale.x), size.y * Mathf.Abs(parentScale.y));
            if (extent < 0.00001f) return;
            float scale = diameter / extent;
            imageTransform.localScale = new Vector3(scale, scale, 1f);
            Vector3 center = transform.TransformPoint(circle.offset);
            Vector3 localCenter = imageTransform.parent != null ? imageTransform.parent.InverseTransformPoint(center) : center;
            Vector3 pivotCorrection = imageTransform.localRotation * Vector3.Scale(sprite.bounds.center, imageTransform.localScale);
            Vector3 position = localCenter - pivotCorrection;
            position.z = imageTransform.localPosition.z;
            imageTransform.localPosition = position;
            fittedSprite = sprite; fittedDiameter = diameter; fittedParentScale = parentScale; fittedOffset = circle.offset;
        }

        private void OnDisable() => SetSelected(false);
    }
}
