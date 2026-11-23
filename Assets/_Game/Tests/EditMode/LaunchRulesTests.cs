using NUnit.Framework;
using UnityEngine;

namespace TuanziArena.Tests
{
    [Category("Physics")]
    public sealed class LaunchRulesTests
    {
        private GameObject host;
        private UnitData data;
        private UnitActor unit;

        [SetUp]
        public void SetUp()
        {
            host = new GameObject("Launch rule test");
            unit = host.AddComponent<UnitActor>();
            data = ScriptableObject.CreateInstance<UnitData>();
            unit.Configure(data, UnitTeam.Player, null, null);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(data);
        }

        [TestCase(0f)]
        [TestCase(0.009f)]
        public void ZeroOrBelowThresholdImpulseIsRejected(float impulse)
        {
            Assert.That(unit.TryLaunch(Vector2.right * impulse), Is.False);
            Assert.That(unit.Velocity, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void NonSimulatedUnitCannotLaunch()
        {
            unit.Body.simulated = false;

            Assert.That(unit.TryLaunch(Vector2.right * 4f), Is.False);
        }
    }
}
