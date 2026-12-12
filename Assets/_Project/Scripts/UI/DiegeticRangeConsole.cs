using UnityEngine;
using UnityEngine.UI;
using VRRange.Interaction;
using VRRange.Networking;
using VRRange.Weapons;

namespace VRRange.UI
{
    public class DiegeticRangeConsole : MonoBehaviour
    {
        [Header("Systems")]
        [SerializeField] private LANSessionManager lanManager;
        [SerializeField] private GhostReplayManager replayManager;
        [SerializeField] private VRHandGrabber rightHandGrabber;

        [Header("World-Space Buttons")]
        [SerializeField] private Button hostLanButton;
        [SerializeField] private Button joinLanButton;
        [SerializeField] private Button reconnectButton;
        [SerializeField] private Button toggleReplayButton;

        [Header("Wrist / Weapon Status Text")]
        [SerializeField] private Text wristWeaponText;

        private float _uiTimer;

        private void Start()
        {
            if (hostLanButton != null && lanManager != null)
                hostLanButton.onClick.AddListener(lanManager.StartHostLAN);

            if (joinLanButton != null && lanManager != null)
                joinLanButton.onClick.AddListener(lanManager.StartClientLAN);

            if (reconnectButton != null && lanManager != null)
                reconnectButton.onClick.AddListener(lanManager.DisconnectAndReconnect);

            if (toggleReplayButton != null && replayManager != null)
                toggleReplayButton.onClick.AddListener(() =>
                {
                    if (replayManager.IsPlayingBack) replayManager.StopPlayback();
                    else replayManager.StartPlayback();
                });
        }

        private void Update()
        {
            _uiTimer -= Time.unscaledDeltaTime;
            if (_uiTimer > 0f || wristWeaponText == null) return;
            _uiTimer = 0.15f;

            if (rightHandGrabber != null && rightHandGrabber.HeldObject is FirearmController weapon)
            {
                string state = weapon.IsJammed ? "<color=red>JAMMED (F)</color>"
                    : (weapon.HasChamberedRound ? "<color=green>READY</color>" : "<color=yellow>EMPTY (R+F)</color>");
                wristWeaponText.text = $"Weapon: {weapon.name}\nMode: {weapon.CurrentFireMode}\nStatus: {state}";
            }
            else
            {
                string replayState = (replayManager != null && replayManager.IsPlayingBack) ? "REPLAYING" : "REC (30s)";
                wristWeaponText.text = $"Hands: Empty\nGhost Buffer: {replayState}";
            }
        }
    }
}
