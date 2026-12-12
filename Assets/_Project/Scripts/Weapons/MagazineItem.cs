using UnityEngine;
using VRRange.Interaction;

namespace VRRange.Weapons
{
    [RequireComponent(typeof(Rigidbody))]
    public class MagazineItem : MonoBehaviour, VRRange.Interaction.IGrabbable
    {
        [SerializeField] private string weaponTypeTag = "Pistol";
        [SerializeField] private int maxCapacity = 15;
        [SerializeField] private int currentRounds = 15;

        private Rigidbody _rb;
        private Collider _col;
        private VRHandGrabber _holder;
        private bool _isInserted;

        public string WeaponTypeTag => weaponTypeTag;
        public int CurrentRounds => currentRounds;
        public Transform Transform => transform;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _col = GetComponent<Collider>();
        }

        public bool TryConsumeRound()
        {
            if (currentRounds <= 0) return false;
            currentRounds--;
            return true;
        }

        public void Refill() => currentRounds = maxCapacity;

        public void AttachToSocket(Transform socket)
        {
            if (_holder != null) _holder.ForceClearReference(this);
            _holder = null;
            _isInserted = true;
            _rb.isKinematic = true;
            if (_col != null) _col.enabled = false;
            transform.SetParent(socket);
            transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        public void EjectFromSocket(Vector3 ejectVelocity)
        {
            _isInserted = false;
            transform.SetParent(null);
            if (_col != null) _col.enabled = true;
            _rb.isKinematic = false;
            _rb.velocity = ejectVelocity;
        }

        public bool CanBeGrabbedBy(VRHandGrabber hand, bool isSecondary) => !_isInserted && !isSecondary && _holder == null;

        public void OnGrabbed(VRHandGrabber hand, bool isSecondary)
        {
            _holder = hand;
            _rb.useGravity = false;
        }

        public void OnReleased(VRHandGrabber hand, Vector3 linearVelocity, Vector3 angularVelocity)
        {
            _holder = null;
            _rb.useGravity = true;
            _rb.velocity = linearVelocity;
            _rb.angularVelocity = angularVelocity;
        }

        private void FixedUpdate()
        {
            if (_holder == null) return;
            _rb.velocity = (_holder.transform.position - _rb.position) * 30f;
            _rb.MoveRotation(_holder.transform.rotation);
        }

        public void OnPrimaryAction(bool isPressed, bool justPressed) { }
        public void OnSecondaryAction() { }
    }
}
