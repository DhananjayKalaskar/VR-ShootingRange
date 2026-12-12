using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using VRRange.Targets;

namespace VRRange.Networking
{
    public struct TargetSnapshot
    {
        public float Timestamp;
        public float3 Position;
        public quaternion Rotation;
    }
    public class LagCompensatedTargetHistory : MonoBehaviour
    {
        public const int HistoryFrames = 32; // ~0.53s at 60Hz

        [SerializeField] private TargetSimulationManager targetManager;

        private NativeArray<TargetSnapshot> _ringBuffer;
        private int _maxTargets;
        private int _writeFrame;

        private void Awake()
        {
            _maxTargets = 300;
            _ringBuffer = new NativeArray<TargetSnapshot>(_maxTargets * HistoryFrames, Allocator.Persistent);
        }

        private void LateUpdate()
        {
            if (targetManager == null) return;
            var targets = targetManager.ActiveTargets;
            int count = math.min(targets.Count, _maxTargets);
            float now = Time.unscaledTime;

            for (int i = 0; i < count; i++)
            {
                Transform t = targets[i].transform;
                _ringBuffer[i * HistoryFrames + _writeFrame] = new TargetSnapshot
                {
                    Timestamp = now,
                    Position = t.position,
                    Rotation = t.rotation
                };
            }

            _writeFrame = (_writeFrame + 1) % HistoryFrames;
        }

        public bool ValidateRewoundHit(int targetIndex, float clientShotTime, Vector3 rayOrigin, Vector3 rayDir, float maxDist, float hitRadius = 0.45f)
        {
            if (targetIndex < 0 || targetIndex >= _maxTargets) return false;

            float bestDiff = float.MaxValue;
            float3 rewoundPos = float3.zero;

            for (int f = 0; f < HistoryFrames; f++)
            {
                TargetSnapshot snap = _ringBuffer[targetIndex * HistoryFrames + f];
                if (snap.Timestamp <= 0f) continue;

                float diff = math.abs(snap.Timestamp - clientShotTime);
                if (diff < bestDiff)
                {
                    bestDiff = diff;
                    rewoundPos = snap.Position + new float3(0f, 0.55f, 0f);
                }
            }

            // Ray-to-sphere distance check against rewound historical target center
            float3 toCenter = rewoundPos - (float3)rayOrigin;
            float proj = math.clamp(math.dot(toCenter, (float3)rayDir), 0f, maxDist);
            float3 closest = (float3)rayOrigin + (float3)rayDir * proj;
            return math.distancesq(closest, rewoundPos) <= (hitRadius * hitRadius);
        }

        private void OnDestroy()
        {
            if (_ringBuffer.IsCreated) _ringBuffer.Dispose();
        }
    }
}
