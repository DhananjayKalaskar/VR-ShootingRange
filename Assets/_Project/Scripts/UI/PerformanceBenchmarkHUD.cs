using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.UI;
using VRRange.Targets;
using VRRange.Weapons;

namespace VRRange.UI
{
    public class PerformanceBenchmarkHUD : MonoBehaviour
    {
        [SerializeField] private Text telemetryText;
        [SerializeField] private BallisticsManager ballisticsManager;
        [SerializeField] private TargetSimulationManager targetManager;

        private ProfilerRecorder _mainThreadTimeRecorder;
        private ProfilerRecorder _gcAllocRecorder;
        private readonly StringBuilder _sb = new StringBuilder(256);
        private float _refreshTimer;

        private void OnEnable()
        {
            _mainThreadTimeRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 15);
            _gcAllocRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        }

        private void OnDisable()
        {
            _mainThreadTimeRecorder.Dispose();
            _gcAllocRecorder.Dispose();
        }

        private void Update()
        {
            _refreshTimer -= Time.unscaledDeltaTime;
            if (_refreshTimer > 0f || telemetryText == null) return;
            _refreshTimer = 0.25f;

            double frameMs = GetRecorderAverage(_mainThreadTimeRecorder) * 1e-6;
            if (frameMs <= 0.01) frameMs = Time.unscaledDeltaTime * 1000.0;
            double fps = 1000.0 / frameMs;
            long gcBytes = _gcAllocRecorder.Valid ? _gcAllocRecorder.LastValue : 0;

            int activeBullets = ballisticsManager != null ? ballisticsManager.ActiveBulletCount : 0;
            int totalTargets = targetManager != null ? targetManager.ActiveTargets.Count : 0;

            _sb.Clear();
            _sb.AppendLine("<b>VR SHOOTING RANGE — TELEMETRY</b>");
            _sb.AppendLine($"FPS: {fps:F1} ({frameMs:F2} ms)");
            _sb.AppendLine($"Frame GC Alloc: {gcBytes} B");
            _sb.AppendLine($"Active Bullets (Burst): {activeBullets} / {BallisticsManager.MaxBullets}");
            _sb.AppendLine($"Pooled Targets: {totalTargets}");
            _sb.AppendLine("Controls: [G/H] Grab | [LMB] Fire | [R] Mag | [F] Rack | [B] Mode | [F1] Host | [P] Replay");

            telemetryText.text = _sb.ToString();
        }

        private static double GetRecorderAverage(ProfilerRecorder recorder)
        {
            if (!recorder.Valid || recorder.Count == 0) return 0;
            double sum = 0;
            for (int i = 0; i < recorder.Count; i++)
                sum += recorder.GetSample(i).Value;
            return sum / recorder.Count;
        }
    }
}
