using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;

namespace VRRange.Targets
{
    public class TargetSimulationManager : MonoBehaviour
    {
        [Header("4 Target Archetype Prefabs")]
        [SerializeField] private TargetAgent[] targetPrefabs;
        [SerializeField] private int totalTargetCount = 300;
        [SerializeField] private int columns = 15;
        [SerializeField] private float startZ = 16f;
        [SerializeField] private float rowSpacingZ = 2.0f;
        [SerializeField] private float colSpacingX = 1.75f;

        private readonly List<TargetAgent> _activePool = new List<TargetAgent>(300);
        private static readonly ProfilerMarker TargetsMarker = new ProfilerMarker("VRRange.Targets.Simulate300");

        public IReadOnlyList<TargetAgent> ActiveTargets => _activePool;

        private void Start()
        {
            if (targetPrefabs == null || targetPrefabs.Length == 0) return;

            for (int i = 0; i < totalTargetCount; i++)
            {
                int row = i / columns;
                int col = i % columns;
                float x = (col - (columns - 1) * 0.5f) * colSpacingX;
                float z = startZ + row * rowSpacingZ;
                Vector3 spawnPos = new Vector3(x, 0f, z);

                TargetAgent prefab = targetPrefabs[i % targetPrefabs.Length];
                TargetAgent instance = Instantiate(prefab, spawnPos, Quaternion.identity, transform);
                instance.Initialize(spawnPos, i * 0.37f);
                _activePool.Add(instance);
            }
        }

        private void Update()
        {
            using (TargetsMarker.Auto())
            {
                float t = Time.time;
                float dt = Time.deltaTime;
                for (int i = 0; i < _activePool.Count; i++)
                {
                    _activePool[i].TickSimulation(t, dt);
                }
            }
        }
    }
}
