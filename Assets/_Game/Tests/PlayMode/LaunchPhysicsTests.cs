using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TuanziArena.Tests
{
    [Category("Physics")]
    public sealed class LaunchPhysicsTests
    {
        private const float Step = 0.02f;
        private const float Tolerance = 0.001f;
        private readonly List<UnitData> dataAssets = new List<UnitData>();
        private Scene scene;
        private PhysicsScene2D physics;

        [SetUp]
        public void SetUp()
        {
            scene = SceneManager.CreateScene("Launch physics tests", new CreateSceneParameters(LocalPhysicsMode.Physics2D));
            physics = scene.GetPhysicsScene2D();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return SceneManager.UnloadSceneAsync(scene);
            foreach (UnitData data in dataAssets) Object.Destroy(data);
            dataAssets.Clear();
            yield return null;
        }

        // 在物理步之前测冲量。斜向用例同时检查向量的两个分量。
        [TestCase(1f, 1f, 4f, 0f, 4f, 0f)]
        [TestCase(2f, 1f, 4f, 0f, 2f, 0f)]
        [TestCase(2f, 1.5f, -4f, 6f, -3f, 4.5f)]
        public void LaunchVelocityUsesMassAndMultiplier(float mass, float multiplier,
            float impulseX, float impulseY, float expectedX, float expectedY)
        {
            UnitActor unit = CreateUnit(Vector2.zero, mass: mass, multiplier: multiplier);

            Assert.That(unit.TryLaunch(new Vector2(impulseX, impulseY)), Is.True);

            AssertVector(unit.Velocity, new Vector2(expectedX, expectedY));
        }

        [Test]
        public void UnobstructedShotMovesInLaunchDirection()
        {
            UnitActor unit = CreateUnit(new Vector2(2f, -1f), damping: 0.01f);
            DisableDampingForConstantVelocity(unit);
            Assert.That(unit.TryLaunch(new Vector2(3f, -4f)), Is.True);

            SimulateSteps(10);

            // 0.2 秒内以 (3, -4) 匀速移动，起点为 (2, -1)。
            AssertVector(unit.Body.position, new Vector2(2.6f, -1.8f));
        }

        [Test]
        public void HigherConfiguredDampingReducesSpeedAndTravel()
        {
            UnitActor lowDamping = CreateUnit(Vector2.zero, damping: 0.25f);
            UnitActor highDamping = CreateUnit(Vector2.up * 3f, damping: 3f);
            Assert.That(lowDamping.TryLaunch(Vector2.right * 6f), Is.True);
            Assert.That(highDamping.TryLaunch(Vector2.right * 6f), Is.True);

            SimulateSteps(25);

            Assert.That(highDamping.Velocity.x, Is.GreaterThan(0f).And.LessThan(lowDamping.Velocity.x));
            Assert.That(lowDamping.Velocity.x, Is.LessThan(6f));
            Assert.That(highDamping.Body.position.x, Is.GreaterThan(0f).And.LessThan(lowDamping.Body.position.x));
        }

        [Test]
        public void ShotMovesStationaryTargetThroughRealCollision()
        {
            UnitActor shooter = CreateUnit(Vector2.zero);
            UnitActor target = CreateUnit(Vector2.right * 2f, UnitTeam.Enemy);
            Assert.That(shooter.TryLaunch(Vector2.right * 6f), Is.True);

            // 圆半径各为 0.25，首个物理步无法接触目标。
            SimulateSteps(1);
            AssertVector(target.Body.position, Vector2.right * 2f);
            SimulateSteps(49);

            Assert.That(target.Body.position.x, Is.GreaterThan(2.1f));
            Assert.That(target.Body.position.y, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(target.Velocity.x, Is.GreaterThan(0f));
        }

        [Test]
        public void BattleLaunchCapsImpulseAndRejectsSecondShotWhileResolving()
        {
            UnitActor player = CreateUnit(Vector2.zero, mass: 2f);
            UnitActor enemy = CreateUnit(Vector2.right * 5f, UnitTeam.Enemy);
            GameObject host = CreateObject("Battle session");
            host.SetActive(false);
            PrototypeSession session = host.AddComponent<PrototypeSession>();
            session.Configure(new[] { player, enemy });
            host.SetActive(true);

            Assert.That(session.TryLaunch(player, new Vector2(-30f, 40f)), Is.True);
            // 测试场景使用默认冲量上限 10。方向 (-0.6, 0.8)，质量 2。
            AssertVector(player.Velocity, new Vector2(-3f, 4f));
            Assert.That(session.IsResolving, Is.True);
            Assert.That(session.TryLaunch(player, Vector2.right * 5f), Is.False);
            AssertVector(player.Velocity, new Vector2(-3f, 4f));
            Assert.That(session.ActionId, Is.EqualTo(1));
        }

        private UnitActor CreateUnit(Vector2 position, UnitTeam team = UnitTeam.Player,
            float mass = 1f, float multiplier = 1f, float damping = 0.25f)
        {
            GameObject host = CreateObject(team.ToString());
            host.transform.position = position;
            UnitActor unit = host.AddComponent<UnitActor>();
            host.GetComponent<CircleCollider2D>().radius = 0.25f;
            UnitData data = ScriptableObject.CreateInstance<UnitData>();
            dataAssets.Add(data);
            data.mass = mass;
            data.launchMultiplier = multiplier;
            data.linearDamping = damping;
            unit.Configure(data, team, null, null);
            return unit;
        }

        private GameObject CreateObject(string name)
        {
            var host = new GameObject(name);
            SceneManager.MoveGameObjectToScene(host, scene);
            return host;
        }

        private void SimulateSteps(int count)
        {
            Physics2D.SyncTransforms();
            for (int i = 0; i < count; i++)
                Assert.That(physics.Simulate(Step), Is.True);
        }

        private static void DisableDampingForConstantVelocity(UnitActor unit)
        {
#if UNITY_6000_0_OR_NEWER
            unit.Body.linearDamping = 0f;
#else
            unit.Body.drag = 0f;
#endif
        }

        private static void AssertVector(Vector2 actual, Vector2 expected)
        {
            Assert.That(actual.x, Is.EqualTo(expected.x).Within(Tolerance), "X");
            Assert.That(actual.y, Is.EqualTo(expected.y).Within(Tolerance), "Y");
        }
    }
}
