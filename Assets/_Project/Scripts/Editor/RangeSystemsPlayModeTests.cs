using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VRRange.Targets;
using VRRange.Weapons;

namespace VRRange.Editor.Tests
{
    public class RangeSystemsPlayModeTests
    {
        [UnityTest]
        public IEnumerator BallisticsManager_HitsTargetAndAppliesDamage()
        {
            var ballisticsGo = new GameObject("TestBallistics");
            var ballistics = ballisticsGo.AddComponent<BallisticsManager>();

            var targetGo = new GameObject("TestTarget");
            targetGo.transform.position = new Vector3(0f, 0f, 10f);
            var agent = targetGo.AddComponent<TargetAgent>();
            agent.Initialize(targetGo.transform.position, 0f);

            var hitZoneGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hitZoneGo.transform.SetParent(targetGo.transform);
            hitZoneGo.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            var zone = hitZoneGo.AddComponent<TargetHitZone>();

            // Fire lethal shot straight at target center
            ballistics.SpawnBullet(new Vector3(0f, 0.55f, 0f), Vector3.forward * 300f, 150f, 0);

            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.IsTrue(agent.IsDowned, "Target should be downed after receiving lethal bullet impact.");

            Object.Destroy(ballisticsGo);
            Object.Destroy(targetGo);
        }

        [UnityTest]
        public IEnumerator TargetAgent_RespawnsAfterThreeSeconds()
        {
            var targetGo = new GameObject("TestRespawnTarget");
            var agent = targetGo.AddComponent<TargetAgent>();
            agent.Initialize(Vector3.zero, 0f);

            agent.ApplyDamage(200f, 0);
            Assert.IsTrue(agent.IsDowned);

            // Simulate 3.2 seconds of centralized manager ticks
            for (int i = 0; i < 32; i++)
            {
                agent.TickSimulation(i * 0.1f, 0.1f);
                yield return null;
            }

            Assert.IsFalse(agent.IsDowned, "Downed target must automatically reset after 3.0s.");
            Object.Destroy(targetGo);
        }
    }
}
