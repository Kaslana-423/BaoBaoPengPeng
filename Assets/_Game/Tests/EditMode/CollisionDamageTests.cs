using NUnit.Framework;
using UnityEngine;

namespace TuanziArena.Tests
{
    [TestFixture]
    [Category("Combat")]
    public sealed class CollisionDamageTests
    {
        private GameObject fixture;
        private UnitData attackerData;
        private UnitActor attacker;
        private CollisionDamageSystem damage;

        [SetUp]
        public void SetUp()
        {
            fixture = new GameObject("Damage formula test");
            damage = fixture.AddComponent<CollisionDamageSystem>();
            attacker = fixture.AddComponent<UnitActor>();
            attackerData = ScriptableObject.CreateInstance<UnitData>();
            attacker.Configure(attackerData, UnitTeam.Player, null, null);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(fixture);
            Object.DestroyImmediate(attackerData);
        }

        // 默认参考速度为 4。速度低于 2、介于 2 到 8、高于 8，分别属于三个区间。
        [TestCase(0f, 5, TestName = "SpeedClass_ZeroSpeed_UsesHalfStrength")]
        [TestCase(1f, 5, TestName = "SpeedClass_LowSpeed_UsesHalfStrength")]
        [TestCase(4f, 10, TestName = "SpeedClass_ReferenceSpeed_UsesBaseAttack")]
        [TestCase(6f, 15, TestName = "SpeedClass_AboveReference_ScalesDamage")]
        [TestCase(100f, 20, TestName = "SpeedClass_HighSpeed_CapsDamage")]
        public void SpeedEquivalenceClasses(float speed, int expected)
        {
            AssertDamage(10, speed, expected);
        }

        // 攻击力 8 让速度上界处的伤害为 16，避免 20 点伤害上限掩盖倍率错误。
        [TestCase(1.5f, 4, TestName = "SpeedBoundary_BelowHalfStrength")]
        [TestCase(2f, 4, TestName = "SpeedBoundary_AtHalfStrength")]
        [TestCase(2.5f, 5, TestName = "SpeedBoundary_AboveHalfStrength")]
        [TestCase(7.5f, 15, TestName = "SpeedBoundary_BelowDoubleStrength")]
        [TestCase(8f, 16, TestName = "SpeedBoundary_AtDoubleStrength")]
        [TestCase(8.5f, 16, TestName = "SpeedBoundary_AboveDoubleStrength")]
        public void SpeedMultiplierBoundaries(float speed, int expected)
        {
            AssertDamage(8, speed, expected);
        }

        // 在参考速度下让倍率正好为 1，独立验证 4～20 的最终伤害限制。
        [TestCase(3, 4, TestName = "DamageBoundary_BelowMinimum")]
        [TestCase(4, 4, TestName = "DamageBoundary_AtMinimum")]
        [TestCase(5, 5, TestName = "DamageBoundary_AboveMinimum")]
        [TestCase(19, 19, TestName = "DamageBoundary_BelowMaximum")]
        [TestCase(20, 20, TestName = "DamageBoundary_AtMaximum")]
        [TestCase(21, 20, TestName = "DamageBoundary_AboveMaximum")]
        public void FinalDamageBoundaries(int attackPower, int expected)
        {
            AssertDamage(attackPower, 4f, expected);
        }

        [TestCase(2.59f, 6, TestName = "Rounding_JustBelowSixAndAHalf")]
        [TestCase(2.60f, 6, TestName = "Rounding_SixAndAHalf_RoundsToEven")]
        [TestCase(2.61f, 7, TestName = "Rounding_JustAboveSixAndAHalf")]
        [TestCase(3f, 8, TestName = "Rounding_SevenAndAHalf_RoundsToEven")]
        public void FractionalDamageRounding(float speed, int expected)
        {
            AssertDamage(10, speed, expected);
        }

        [TestCase(-1)]
        [TestCase(0)]
        public void NonPositiveAttackDealsZeroWithoutMinimumDamage(int attackPower)
        {
            AssertDamage(attackPower, 4f, 0);
        }

        [Test]
        public void MissingAttackerDealsZero()
        {
            Assert.That(damage.CalculateDamage(null, 4f), Is.Zero);
        }

        private void AssertDamage(int attackPower, float speed, int expected)
        {
            attackerData.attackPower = attackPower;
            int actual = damage.CalculateDamage(attacker, speed);
            Assert.That(actual, Is.EqualTo(expected), $"Attack={attackPower}, relative speed={speed}");
        }
    }
}
