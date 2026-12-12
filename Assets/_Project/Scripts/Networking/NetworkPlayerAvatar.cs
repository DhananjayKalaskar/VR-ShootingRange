using Unity.Netcode;
using UnityEngine;

namespace VRRange.Networking
{
    public class NetworkPlayerAvatar : NetworkBehaviour
    {
        [SerializeField] private Transform headProxy;
        [SerializeField] private Transform leftHandProxy;
        [SerializeField] private Transform rightHandProxy;

        public NetworkVariable<int> PlayerScore = new NetworkVariable<int>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private Transform _localHead;
        private Transform _localLeft;
        private Transform _localRight;

        public override void OnNetworkSpawn()
        {
            if (IsOwner)
            {
                Camera mainCam = Camera.main;
                if (mainCam != null) _localHead = mainCam.transform;

                GameObject leftObj = GameObject.Find("LeftHand_Physics");
                GameObject rightObj = GameObject.Find("RightHand_Physics");
                if (leftObj != null) _localLeft = leftObj.transform;
                if (rightObj != null) _localRight = rightObj.transform;

                foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
            }
            else
            {
                transform.position = new Vector3(1.6f, 0f, 0f);
            }
        }

        private void LateUpdate()
        {
            if (!IsOwner) return;

            if (_localHead != null && headProxy != null)
                headProxy.SetPositionAndRotation(_localHead.position, _localHead.rotation);
            if (_localLeft != null && leftHandProxy != null)
                leftHandProxy.SetPositionAndRotation(_localLeft.position, _localLeft.rotation);
            if (_localRight != null && rightHandProxy != null)
                rightHandProxy.SetPositionAndRotation(_localRight.position, _localRight.rotation);
        }

        [ServerRpc]
        public void SubmitHitReportServerRpc(int targetIndex, float shotTimestamp, Vector3 origin, Vector3 direction, float damage)
        {
            var history = FindObjectOfType<LagCompensatedTargetHistory>();
            if (history == null || history.ValidateRewoundHit(targetIndex, shotTimestamp, origin, direction, 80f))
            {
                PlayerScore.Value += Mathf.RoundToInt(damage);
            }
        }
    }
}
