using System.Runtime.InteropServices;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
namespace VRRange.Networking
{
    public class GhostReplayManager : MonoBehaviour
    {
        [StructLayout(LayoutKind.Sequential, Pack = 2)]
        public struct CompactReplayFrame
        {
            public float Timestamp;
            public half3 HeadPos;
            public half4 HeadRot;
            public half3 LeftPos;
            public half3 RightPos;
            public byte ShotFlags; // Bit 0 = Fired this frame
        }
        public const int SampleRateHz = 60;
        public const int MaxDurationSeconds = 30;
        public const int Capacity = SampleRateHz * MaxDurationSeconds; // 1,800 frames (~46 KB total!)

        [Header("Tracked Live Transforms")]
        [SerializeField] private Transform liveHead;
        [SerializeField] private Transform liveLeftHand;
        [SerializeField] private Transform liveRightHand;

        [Header("Ghost Playback Visuals")]
        [SerializeField] private Transform ghostHeadVisual;
        [SerializeField] private Transform ghostLeftVisual;
        [SerializeField] private Transform ghostRightVisual;

        private NativeArray<CompactReplayFrame> _ringBuffer;
        private int _writeIndex;
        private int _recordedCount;
        private float _sampleAccumulator;
        private bool _isPlayingBack;
        private int _playbackCursor;
        private float _playbackTimer;

        public bool IsPlayingBack => _isPlayingBack;
        public int RecordedFrameCount => _recordedCount;

        private void Awake()
        {
            _ringBuffer = new NativeArray<CompactReplayFrame>(Capacity, Allocator.Persistent);
            SetGhostVisible(false);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.pKey.wasPressedThisFrame)
            {
                if (_isPlayingBack) StopPlayback();
                else StartPlayback();
            }

            if (_isPlayingBack)
                TickPlayback(Time.deltaTime);
            else
                TickRecording(Time.deltaTime);
        }

        private void TickRecording(float dt)
        {
            if (liveHead == null || liveLeftHand == null || liveRightHand == null) return;

            _sampleAccumulator += dt;
            float interval = 1f / SampleRateHz;
            if (_sampleAccumulator < interval) return;
            _sampleAccumulator -= interval;

            Quaternion hRot = liveHead.rotation;
            _ringBuffer[_writeIndex] = new CompactReplayFrame
            {
                Timestamp = Time.time,
                HeadPos = new half3((float3)liveHead.position),
                HeadRot = new half4(new float4(hRot.x, hRot.y, hRot.z, hRot.w)),
                LeftPos = new half3((float3)liveLeftHand.position),
                RightPos = new half3((float3)liveRightHand.position),
                ShotFlags = (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ? (byte)1 : (byte)0
            };

            _writeIndex = (_writeIndex + 1) % Capacity;
            if (_recordedCount < Capacity) _recordedCount++;
        }

        public void StartPlayback()
        {
            if (_recordedCount < 10)
            {
                Debug.LogWarning("[Replay] Not enough recorded frames yet.");
                return;
            }

            _isPlayingBack = true;
            _playbackCursor = 0;
            _playbackTimer = 0f;
            SetGhostVisible(true);
            Debug.Log($"[Replay] Playing back last {_recordedCount / (float)SampleRateHz:F1}s ghost run ({_recordedCount} compact frames). Press P to stop.");
        }

        public void StopPlayback()
        {
            _isPlayingBack = false;
            SetGhostVisible(false);
            Debug.Log("[Replay] Ghost playback stopped; resumed recording.");
        }

        private void TickPlayback(float dt)
        {
            _playbackTimer += dt;
            int targetStep = Mathf.FloorToInt(_playbackTimer * SampleRateHz);
            if (targetStep >= _recordedCount)
            {
                StopPlayback();
                return;
            }

            _playbackCursor = targetStep;
            int oldestIdx = (_recordedCount < Capacity) ? 0 : _writeIndex;
            int readIdx = (oldestIdx + _playbackCursor) % Capacity;
            CompactReplayFrame frame = _ringBuffer[readIdx];

            if (ghostHeadVisual != null)
            {
                float4 r = (float4)frame.HeadRot;
                ghostHeadVisual.SetPositionAndRotation((float3)frame.HeadPos, new Quaternion(r.x, r.y, r.z, r.w));
            }
            if (ghostLeftVisual != null)
                ghostLeftVisual.position = (float3)frame.LeftPos;
            if (ghostRightVisual != null)
                ghostRightVisual.position = (float3)frame.RightPos;
        }

        private void SetGhostVisible(bool visible)
        {
            if (ghostHeadVisual != null) ghostHeadVisual.gameObject.SetActive(visible);
            if (ghostLeftVisual != null) ghostLeftVisual.gameObject.SetActive(visible);
            if (ghostRightVisual != null) ghostRightVisual.gameObject.SetActive(visible);
        }

        private void OnDestroy()
        {
            if (_ringBuffer.IsCreated) _ringBuffer.Dispose();
        }
    }
}
