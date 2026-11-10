using UnityEngine;

namespace TuanziArena
{
    // Shared configuration only. Current health belongs to each UnitActor instance.
    [CreateAssetMenu(menuName = "Tuanzi/Unit Data", fileName = "UD_Dango")]
    public sealed class UnitData : ScriptableObject
    {
        public string displayName = "Dango";
        [Min(1)] public int maxHealth = 50;
        [Min(0)] public int attackPower = 10;
        [Min(0.01f)] public float mass = 1f;
        [Tooltip("移动阻力，越小滑行越远。初始化时写入 Rigidbody2D，请在非运行状态调整此资产。")]
        [Min(0.01f)] public float linearDamping = 1f;
        [Tooltip("该角色的发射冲量倍率；初速度还会受到 Mass 质量影响。")]
        [Min(0.01f)] public float launchMultiplier = 1f;
        public PhysicsMaterial2D physicsMaterial;
        public Sprite sprite;
        public Color playerColor = new Color(0.29f, 0.83f, 0.76f);
        public Color enemyColor = new Color(1f, 0.48f, 0.57f);
    }
}
