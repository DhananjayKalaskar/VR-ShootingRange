using UnityEngine;
using UnityEngine.InputSystem;
using VRRange.Interaction;

namespace VRRange.Weapons
{
    [RequireComponent(typeof(Rigidbody))]
    public class FirearmController : MonoBehaviour, VRRange.Interaction.IGrabbable
    {
        [Header("Configuration")]
        [SerializeField] private WeaponDefinition definition;
        [SerializeField] private string acceptedMagTag = "Pistol";

        [Header("Scene Anchors")]
        [SerializeField] private Transform primaryGrabPoint;
        [SerializeField] private Transform secondaryGrabPoint;
        [SerializeField] private Transform stockAnchor;
        [SerializeField] private Transform muzzlePoint;
        [SerializeField] private Transform magSocket;
        [SerializeField] private Transform slideTransform;
        [SerializeField] private MagazineItem startingMagazine;
        [SerializeField] private BallisticsManager ballisticsManager;

        private Rigidbody _rb;
        private Collider[] _weaponColliders;
        private VRHandGrabber _primaryHand;
        private VRHandGrabber _secondaryHand;
        private MagazineItem _insertedMag;

        private int _modeIndex;
        private bool _hasChamberedRound = true;
        private bool _isJammed;
        private float _nextFireTime;
        private float _magReinsertCooldown;
        private int _burstRemaining;
        private Vector3 _recoilPosOffset;
        private float _recoilPitchOffset;
        private Vector3 _slideInitialLocalPos;

        public Transform Transform => transform;
        public bool IsJammed => _isJammed;
        public bool HasChamberedRound => _hasChamberedRound;
        public FireMode CurrentFireMode => definition.supportedModes[_modeIndex];

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _weaponColliders = GetComponentsInChildren<Collider>(true);
            if (definition != null) _rb.mass = definition.weaponMass;
            if (slideTransform != null) _slideInitialLocalPos = slideTransform.localPosition;
        }
        private void Start()
        {
            if (startingMagazine != null && magSocket != null)
            {
                _insertedMag = startingMagazine;
                startingMagazine.AttachToSocket(magSocket);
                _hasChamberedRound = true;
            }
        }

        public bool CanBeGrabbedBy(VRHandGrabber hand, bool isSecondary)
        {
            if (isSecondary)
                return secondaryGrabPoint != null && _primaryHand != null && _primaryHand != hand && _secondaryHand == null;
            return true;
        }

        public void OnGrabbed(VRHandGrabber hand, bool isSecondary)
        {
            SetIgnorePlayerCollision(hand.transform.root, true);

            if (isSecondary)
            {
                _secondaryHand = hand;
                return;
            }

            if (_primaryHand != null && _primaryHand != hand)
                _primaryHand.ForceClearReference(this);

            _primaryHand = hand;
            _rb.useGravity = false;
        }

        public void OnReleased(VRHandGrabber hand, Vector3 linearVelocity, Vector3 angularVelocity)
        {
            if (_secondaryHand == hand)
            {
                _secondaryHand = null;
                return;
            }

            if (_primaryHand == hand)
            {
                if (_secondaryHand != null)
                {
                    _primaryHand = _secondaryHand;
                    _secondaryHand = null;
                    return;
                }

                SetIgnorePlayerCollision(hand.transform.root, false);
                _primaryHand = null;
                _rb.useGravity = true;
                _rb.velocity = linearVelocity;
                _rb.angularVelocity = angularVelocity;
            }
        }

        private void SetIgnorePlayerCollision(Transform playerRoot, bool ignore)
        {
            if (playerRoot == null || _weaponColliders == null) return;
            Collider[] playerCols = playerRoot.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < _weaponColliders.Length; i++)
            {
                if (_weaponColliders[i] == null || _weaponColliders[i].isTrigger) continue;
                for (int j = 0; j < playerCols.Length; j++)
                {
                    if (playerCols[j] == null || playerCols[j].isTrigger) continue;
                    Physics.IgnoreCollision(_weaponColliders[i], playerCols[j], ignore);
                }
            }
        }

        public void OnPrimaryAction(bool isPressed, bool justPressed)
        {
            if (definition == null) return;

            FireMode mode = CurrentFireMode;
            if (mode == FireMode.Semi && justPressed)
                TryFireFrameAccurate();
            else if (mode == FireMode.Burst)
            {
                if (justPressed && _burstRemaining <= 0)
                    _burstRemaining = definition.burstCount;
                if (_burstRemaining > 0)
                    TryFireFrameAccurate();
            }
            else if (mode == FireMode.Auto && isPressed)
                TryFireFrameAccurate();
        }

        public void OnSecondaryAction()
        {
            if (_insertedMag != null)
            {
                _insertedMag.EjectFromSocket(-transform.up * 1.5f);
                _insertedMag = null;
                _magReinsertCooldown = 0.6f;
                Debug.Log($"[{name}] Magazine Ejected! Press R again to insert a fresh mag.");
                return;
            }

            MagazineItem[] mags = FindObjectsOfType<MagazineItem>();
            for (int i = 0; i < mags.Length; i++)
            {
                if (mags[i].WeaponTypeTag == acceptedMagTag)
                {
                    if (mags[i].CurrentRounds <= 0) mags[i].Refill();
                    InsertMagazine(mags[i]);
                    break;
                }
            }
        }

        private void InsertMagazine(MagazineItem mag)
        {
            _insertedMag = mag;
            _rb.angularVelocity = Vector3.zero;
            mag.AttachToSocket(magSocket);
            Debug.Log($"[{name}] Magazine Inserted ({mag.CurrentRounds} rounds). Now press F once to chamber a round!");
        }

        public void RackSlide()
        {
            if (_isJammed)
            {
                _isJammed = false;
                Debug.Log($"[{name}] Jam Cleared!");
                return;
            }

            if (!_hasChamberedRound && _insertedMag != null && _insertedMag.TryConsumeRound())
            {
                _hasChamberedRound = true;
                Debug.Log($"[{name}] Slide Racked -> Round Chambered! (Mag remaining: {_insertedMag.CurrentRounds})");
            }
        }

        private void TryFireFrameAccurate()
        {
            float interval = 60f / Mathf.Max(1f, definition.roundsPerMinute);
            if (Time.time < _nextFireTime) return;

            if (_nextFireTime <= 0f) _nextFireTime = Time.time;
            while (_nextFireTime <= Time.time)
            {
                _nextFireTime += interval;
                if (!ExecuteSingleShot())
                {
                    _burstRemaining = 0;
                    break;
                }
                if (_burstRemaining > 0) _burstRemaining--;
            }
        }

        private bool ExecuteSingleShot()
        {
            if (_isJammed)
            {
                Debug.LogWarning($"[{name}] JAMMED! Press F to rack slide and clear.");
                return false;
            }

            if (!_hasChamberedRound)
            {
                Debug.Log($"[{name}] Click (Empty). Press R to insert magazine, then F to rack slide.");
                return false;
            }

            if (Random.value < definition.jamProbability)
            {
                _isJammed = true;
                Debug.LogWarning($"[{name}] Weapon Jammed! Press F to clear.");
                return false;
            }

            _hasChamberedRound = _insertedMag != null && _insertedMag.TryConsumeRound();

            float gripFactor = (_secondaryHand != null) ? definition.twoHandRecoilScale : 1f;
            float massFactor = 1.2f / Mathf.Max(0.5f, definition.weaponMass);
            _recoilPosOffset += definition.kickBackAndUp * (gripFactor * massFactor);
            _recoilPitchOffset += definition.pitchKickDegrees * (gripFactor * massFactor);

            if (muzzlePoint != null)
                Debug.DrawRay(muzzlePoint.position, muzzlePoint.forward * 25f, Color.yellow, 0.35f);
           
            if (ballisticsManager != null && muzzlePoint != null)
            {
                ballisticsManager.SpawnBullet(
                    muzzlePoint.position,
                    muzzlePoint.forward * definition.muzzleVelocity,
                    definition.baseDamage,
                    0);
            }

            int magRounds = _insertedMag != null ? _insertedMag.CurrentRounds : 0;
            Debug.Log($"[{name}] BANG! Mode: {CurrentFireMode} | TwoHanded: {_secondaryHand != null} | Mag: {magRounds}");
            return true;
        }

        private void Update()
        {
            if (_magReinsertCooldown > 0f) _magReinsertCooldown -= Time.deltaTime;

            _recoilPosOffset = Vector3.Lerp(_recoilPosOffset, Vector3.zero, Time.deltaTime * 14f);
            _recoilPitchOffset = Mathf.Lerp(_recoilPitchOffset, 0f, Time.deltaTime * 12f);

            if (slideTransform != null)
            {
                float slideBack = _isJammed ? -0.025f : Mathf.Clamp(_recoilPosOffset.z, -0.045f, 0f);
                slideTransform.localPosition = _slideInitialLocalPos + new Vector3(0f, 0f, slideBack);
            }

            if (_primaryHand != null && Keyboard.current != null)
            {
                if (Keyboard.current.bKey.wasPressedThisFrame)
                {
                    _modeIndex = (_modeIndex + 1) % definition.supportedModes.Length;
                    Debug.Log($"[{name}] Fire Mode switched to: {CurrentFireMode}");
                }
                if (Keyboard.current.fKey.wasPressedThisFrame)
                    RackSlide();
            }
        }

        private void FixedUpdate()
        {
            if (_primaryHand == null) return;

            Vector3 targetPos;
            Quaternion targetRot;

            if (_secondaryHand != null && secondaryGrabPoint != null)
            {
                // On desktop, offset secondary hand forward so two-handed aim points downrange
                Vector3 secPos = _secondaryHand.transform.position + _primaryHand.transform.forward * 0.28f;
                Vector3 aimDir = (secPos - _primaryHand.transform.position).normalized;
                targetRot = Quaternion.LookRotation(aimDir, _primaryHand.transform.up);
                targetPos = _primaryHand.transform.position - (targetRot * primaryGrabPoint.localPosition);

                if (stockAnchor != null)
                {
                    Vector3 stockDelta = _primaryHand.Tracker.ShoulderEstimate - stockAnchor.position;
                    targetPos += Vector3.ClampMagnitude(stockDelta, 0.08f) * 0.4f;
                }
            }
            else
            {
                targetRot = _primaryHand.transform.rotation * Quaternion.Inverse(primaryGrabPoint.localRotation);
                targetPos = _primaryHand.transform.position - (targetRot * primaryGrabPoint.localPosition);
            }

            targetRot *= Quaternion.Euler(-_recoilPitchOffset, 0f, 0f);
            targetPos += targetRot * _recoilPosOffset;

            _rb.velocity = (targetPos - _rb.position) * 28f;
            Quaternion rotErr = targetRot * Quaternion.Inverse(_rb.rotation);
            rotErr.ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180f) angle -= 360f;
            _rb.angularVelocity = Mathf.Abs(angle) > 0.01f
                ? axis.normalized * (angle * Mathf.Deg2Rad * 20f)
                : Vector3.zero;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_magReinsertCooldown > 0f || _insertedMag != null || magSocket == null) return;
            if (other.TryGetComponent<MagazineItem>(out var mag) && mag.WeaponTypeTag == acceptedMagTag)
            {
                if (Vector3.Distance(mag.transform.position, magSocket.position) < 0.22f)
                    InsertMagazine(mag);
            }
        }
    }
}
