using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TuanziArena
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UnitActor))]
    public sealed class UnitStatsUI : MonoBehaviour
    {
        [SerializeField] private UnitActor owner;
        [SerializeField] private Canvas statsCanvas;
        [SerializeField] private TMP_Text attackText;
        [SerializeField] private TMP_Text healthText;
        [SerializeField] private Vector2 localOffset = new Vector2(0f, -0.65f);
        [SerializeField] private ActionRingGraphic actionRing;
        [Header("攻击力 / 血量底框")]
        [SerializeField] private Image attackBadge, healthBadge;
        [SerializeField] private Sprite playerBadgeSprite, enemyBadgeSprite;
        [Header("Q版 TMP 数字 / 阵营描边材质")]
        [SerializeField] private TMP_FontAsset numberFont;
        [SerializeField] private Material playerNumberMaterial, enemyNumberMaterial;
        private UnitActor subscribedOwner;
        private TurnManager turns;
        private TurnManager subscribedTurns;
        private GameFlowController flow;
        private GameFlowController subscribedFlow;

        public TMP_Text AttackText => attackText;
        public TMP_Text HealthText => healthText;
        public bool IsActionIndicatorVisible => actionRing != null && actionRing.gameObject.activeSelf;
        public ActionRingGraphic ActionRing => actionRing;

        private void Awake() => BuildView();
        private void OnEnable()
        {
            BuildView();
            Bind();
            BindTurns(turns);
            BindFlowEvents();
        }

        public void BuildView()
        {
            if (owner == null) owner = GetComponent<UnitActor>();
            if (statsCanvas == null)
            {
                GameObject root = new GameObject("UnitStatsUI", typeof(RectTransform), typeof(Canvas));
                root.transform.SetParent(transform, false);
                root.transform.localPosition = localOffset;
                root.transform.localScale = Vector3.one * 0.01f;
                statsCanvas = root.GetComponent<Canvas>();
                statsCanvas.renderMode = RenderMode.WorldSpace;
                statsCanvas.sortingOrder = 40;
                root.GetComponent<RectTransform>().sizeDelta = new Vector2(156f, 36f);
                // These badges have no GraphicRaycaster and cannot capture aiming input.
                attackText = Badge("Attack", root.transform, -40f, 70f,
                    StatIconGraphic.Shape.Attack, new Color(1f, 0.78f, 0.12f));
                healthText = Badge("Health", root.transform, 37f, 78f,
                    StatIconGraphic.Shape.Heart, new Color(1f, 0.28f, 0.4f));
            }
            if (attackBadge == null) attackBadge = statsCanvas.transform.Find("AttackBadge")?.GetComponent<Image>();
            if (healthBadge == null) healthBadge = statsCanvas.transform.Find("HealthBadge")?.GetComponent<Image>();
            if (attackText == null) attackText = statsCanvas.transform.Find("AttackBadge")?.GetComponentInChildren<TMP_Text>(true);
            if (healthText == null) healthText = statsCanvas.transform.Find("HealthBadge")?.GetComponentInChildren<TMP_Text>(true);
            if (playerBadgeSprite == null) playerBadgeSprite = Resources.Load<Sprite>("UI/Blue-ui");
            if (enemyBadgeSprite == null) enemyBadgeSprite = Resources.Load<Sprite>("UI/Red-ui");
            if (numberFont == null) numberFont = Resources.Load<TMP_FontAsset>("Fonts/Fredoka-Numbers SDF");
            if (playerNumberMaterial == null) playerNumberMaterial = Resources.Load<Material>("Fonts/Fredoka-Player");
            if (enemyNumberMaterial == null) enemyNumberMaterial = Resources.Load<Material>("Fonts/Fredoka-Enemy");
            if (actionRing == null)
            {
                Transform existing = statsCanvas.transform.Find("UnusedActionRing");
                if (existing != null) actionRing = existing.GetComponent<ActionRingGraphic>();
                if (actionRing == null)
                {
                    RectTransform ring = Rect("UnusedActionRing", statsCanvas.transform, new Vector2(0f, 47f), new Vector2(196f, 196f));
                    ring.SetAsFirstSibling();
                    actionRing = ring.gameObject.AddComponent<ActionRingGraphic>();
                    actionRing.color = new Color(0.66f, 0.94f, 0.27f, 1f);
                    actionRing.raycastTarget = false;
                }
            }
            Refresh(owner);
        }

        public void BindTurns(TurnManager manager)
        {
            turns = manager;
            if (actionRing == null) BuildView();
            UnbindTurns();
            if (manager != null && isActiveAndEnabled)
            {
                subscribedTurns = manager;
                subscribedTurns.EligibilityChanged += RefreshActionIndicator;
            }
            RefreshActionIndicator();
        }

        public void BindFlow(GameFlowController controller)
        {
            flow = controller;
            BindTurns(controller != null ? controller.Turns : null);
            BindFlowEvents();
        }

        private void BindFlowEvents()
        {
            UnbindFlow();
            if (flow != null && isActiveAndEnabled)
            {
                subscribedFlow = flow;
                subscribedFlow.StateChanged += OnFlowStateChanged;
            }
            RefreshActionIndicator();
        }

        private void OnFlowStateChanged(BattleState state) => RefreshActionIndicator();

        private void RefreshActionIndicator()
        {
            if (actionRing != null)
                actionRing.gameObject.SetActive(owner != null && owner.Team == UnitTeam.Player &&
                    flow != null && flow.State == BattleState.PlayerSelect && turns != null && !turns.HasActed(owner));
        }

        private void Bind()
        {
            if (subscribedOwner == owner) return;
            Unbind();
            subscribedOwner = owner;
            if (subscribedOwner != null) subscribedOwner.StatsChanged += Refresh;
            Refresh(owner);
        }

        private void Refresh(UnitActor unit)
        {
            if (unit == null) return;
            Sprite badgeSprite = unit.Team == UnitTeam.Player ? playerBadgeSprite : enemyBadgeSprite;
            SetBadgeSprite(attackBadge, badgeSprite);
            SetBadgeSprite(healthBadge, badgeSprite);
            Material numberMaterial = unit.Team == UnitTeam.Player ? playerNumberMaterial : enemyNumberMaterial;
            ApplyNumberStyle(attackText, numberMaterial);
            ApplyNumberStyle(healthText, numberMaterial);
            if (attackText != null) attackText.text = unit.AttackPower.ToString();
            if (healthText != null)
            {
                healthText.text = unit.CurrentHealth.ToString();
                healthText.color = !unit.IsAlive ? new Color(1f, 0.38f, 0.45f)
                    : unit.CurrentHealth <= unit.MaxHealth * 0.3f ? new Color(1f, 0.77f, 0.35f) : Color.white;
            }
            RefreshActionIndicator();
        }

        public void ConfigureNumberStyle(TMP_FontAsset font, Material player, Material enemy)
        {
            numberFont = font; playerNumberMaterial = player; enemyNumberMaterial = enemy;
            Refresh(owner);
        }

        private void ApplyNumberStyle(TMP_Text label, Material material)
        {
            if (label == null) return;
            if (numberFont != null && label.font != numberFont) label.font = numberFont;
            // Swap presets without editing the shared font material: enemy colors cannot tint allies.
            if (material != null && label.fontSharedMaterial != material) label.fontSharedMaterial = material;
            label.raycastTarget = false;
        }

        private static TMP_Text Badge(string name, Transform parent, float x, float width,
            StatIconGraphic.Shape icon, Color iconColor)
        {
            RectTransform panel = Rect(name + "Badge", parent, new Vector2(x, 0f), new Vector2(width, 36f));
            Image background = panel.gameObject.AddComponent<Image>();
            background.color = Color.white;
            background.raycastTarget = false;
            RectTransform image = Rect(name + "Icon", panel, new Vector2(-width / 2f + 17f, 1f), new Vector2(24f, 25f));
            image.gameObject.AddComponent<StatIconGraphic>().Configure(icon, iconColor);
            RectTransform label = Rect(name + "Value", panel, new Vector2(14f, 0f), new Vector2(width - 32f, 34f));
            TMP_Text text = label.gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = 26;
            text.fontStyle = FontStyles.Normal;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static void SetBadgeSprite(Image badge, Sprite sprite)
        {
            if (badge == null) return;
            badge.sprite = sprite;
            badge.color = Color.white;
            badge.raycastTarget = false;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        private void Unbind()
        {
            if (subscribedOwner != null) subscribedOwner.StatsChanged -= Refresh;
            subscribedOwner = null;
        }

        private void UnbindTurns()
        {
            if (subscribedTurns != null) subscribedTurns.EligibilityChanged -= RefreshActionIndicator;
            subscribedTurns = null;
        }

        private void UnbindFlow()
        {
            if (subscribedFlow != null) subscribedFlow.StateChanged -= OnFlowStateChanged;
            subscribedFlow = null;
        }

        private void OnDisable() { Unbind(); UnbindTurns(); UnbindFlow(); }
        private void OnDestroy() { Unbind(); UnbindTurns(); UnbindFlow(); }
    }
}
