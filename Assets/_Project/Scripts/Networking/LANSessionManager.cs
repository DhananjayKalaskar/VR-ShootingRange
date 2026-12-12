using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.InputSystem;

namespace VRRange.Networking
{
    public class LANSessionManager : MonoBehaviour
    {
        [SerializeField] private string lanAddress = "127.0.0.1";
        [SerializeField] private ushort port = 7777;
        [SerializeField] private int simulatedLatencyMs = 80;

        private readonly Dictionary<ulong, int> _savedScoresByClient = new Dictionary<ulong, int>(4);
        private bool _latencyEnabled = true;

        private void Start()
        {
            if (NetworkManager.Singleton == null) return;

            NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
            ApplyTransportSettings();
        }

        private void ApplyTransportSettings()
        {
            if (NetworkManager.Singleton.NetworkConfig.NetworkTransport is UnityTransport utp)
            {
                utp.SetConnectionData(lanAddress, port);
                utp.SetDebugSimulatorParameters(
                    packetDelay: _latencyEnabled ? simulatedLatencyMs : 0,
                    packetJitter: _latencyEnabled ? 8 : 0,
                    dropRate: 0);
            }
        }

        public void StartHostLAN()
        {
            ApplyTransportSettings();
            NetworkManager.Singleton.StartHost();
            Debug.Log($"[LAN] Started Host on {lanAddress}:{port} (Simulated Latency: {(_latencyEnabled ? simulatedLatencyMs : 0)} ms)");
        }

        public void StartClientLAN()
        {
            ApplyTransportSettings();
            NetworkManager.Singleton.StartClient();
            Debug.Log($"[LAN] Connecting Client to {lanAddress}:{port}...");
        }

        public void DisconnectAndReconnect()
        {
            if (NetworkManager.Singleton.IsConnectedClient || NetworkManager.Singleton.IsHost)
            {
                NetworkManager.Singleton.Shutdown();
                Debug.Log("[LAN] Disconnected cleanly. Press F3 again to reconnect.");
            }
            else
            {
                StartClientLAN();
            }
        }

        private void OnClientConnected(ulong clientId)
        {
            Debug.Log($"[LAN] Client {clientId} connected.");
            if (NetworkManager.Singleton.IsServer && _savedScoresByClient.TryGetValue(clientId, out int restoredScore))
            {
                if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client) &&
                    client.PlayerObject != null &&
                    client.PlayerObject.TryGetComponent<NetworkPlayerAvatar>(out var avatar))
                {
                    avatar.PlayerScore.Value = restoredScore;
                    Debug.Log($"[LAN] Restored score ({restoredScore}) for reconnected client {clientId}.");
                }
            }
        }

        private void OnClientDisconnected(ulong clientId)
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer)
            {
                if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client) &&
                    client.PlayerObject != null &&
                    client.PlayerObject.TryGetComponent<NetworkPlayerAvatar>(out var avatar))
                {
                    _savedScoresByClient[clientId] = avatar.PlayerScore.Value;
                }
            }
            Debug.LogWarning($"[LAN] Client {clientId} disconnected. Local simulation continues uninterrupted.");
        }

        private void Update()
        {
            if (Keyboard.current == null) return;

            // Desktop LAN shortcuts: F1 = Host, F2 = Join Client, F3 = Toggle Disconnect/Reconnect, F4 = Toggle 80ms Lag Sim
            if (Keyboard.current.f1Key.wasPressedThisFrame) StartHostLAN();
            if (Keyboard.current.f2Key.wasPressedThisFrame) StartClientLAN();
            if (Keyboard.current.f3Key.wasPressedThisFrame) DisconnectAndReconnect();
            if (Keyboard.current.f4Key.wasPressedThisFrame)
            {
                _latencyEnabled = !_latencyEnabled;
                ApplyTransportSettings();
                Debug.Log($"[LAN] 80ms Latency Simulator: {(_latencyEnabled ? "ON" : "OFF")}");
            }
        }

        private void OnDestroy()
        {
            if (NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
                NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
            }
        }
    }
}
