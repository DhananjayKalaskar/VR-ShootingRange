using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using CommonUsages = UnityEngine.XR.CommonUsages;
using InputDevice = UnityEngine.XR.InputDevice;

namespace VRRange.Interaction
{
    [RequireComponent(typeof(VRHandTracker))]
    public class VRHandGrabber : MonoBehaviour
    {
        [SerializeField] private bool isRightHand = true;
        [SerializeField] private VRHandGrabber otherHand;
        [SerializeField] private float grabRadius = 0.25f;

        private VRHandTracker _tracker;
        private readonly List<IGrabbable> _nearbyGrabbables = new List<IGrabbable>(8);
        private readonly Collider[] _overlapBuffer = new Collider[16];
        private IGrabbable _heldObject;
        private bool _holdingAsSecondary;
        private bool _prevGrip;
        private bool _prevTrigger;
        private bool _desktopGripToggled;

        public VRHandTracker Tracker => _tracker;
        public IGrabbable HeldObject => _heldObject;
        public bool IsHolding => _heldObject != null;

        private void Awake() => _tracker = GetComponent<VRHandTracker>();

        private void Update()
        {
            ReadInputs(out bool gripPressed, out bool triggerPressed, out bool primaryBtnJustPressed);

            if (gripPressed && !_prevGrip && _heldObject == null)
                TryGrabNearest();
            else if (!gripPressed && _prevGrip && _heldObject != null)
                ReleaseHeld();

            if (_heldObject != null)
            {
                bool triggerJustPressed = triggerPressed && !_prevTrigger;
                _heldObject.OnPrimaryAction(triggerPressed, triggerJustPressed);

                if (primaryBtnJustPressed)
                    _heldObject.OnSecondaryAction();
            }

            _prevGrip = gripPressed;
            _prevTrigger = triggerPressed;
        }

        private void ReadInputs(out bool grip, out bool trigger, out bool primaryBtn)
        {
            grip = false;
            trigger = false;
            primaryBtn = false;

            InputDeviceCharacteristics role = isRightHand
                ? InputDeviceCharacteristics.Right | InputDeviceCharacteristics.Controller
                : InputDeviceCharacteristics.Left | InputDeviceCharacteristics.Controller;

            var devices = new List<InputDevice>();
            InputDevices.GetDevicesWithCharacteristics(role, devices);
            if (devices.Count > 0)
            {
                devices[0].TryGetFeatureValue(CommonUsages.gripButton, out grip);
                devices[0].TryGetFeatureValue(CommonUsages.triggerButton, out trigger);
                devices[0].TryGetFeatureValue(CommonUsages.primaryButton, out primaryBtn);
            }

            if (Keyboard.current != null && Mouse.current != null)
            {
                if (isRightHand)
                {
                    if (Keyboard.current.gKey.wasPressedThisFrame)
                    {
                        _desktopGripToggled = !_desktopGripToggled;
                        Debug.Log($"[RightHand] G pressed -> Grip toggled to: {_desktopGripToggled}");
                    }
                    grip |= _desktopGripToggled;
                    trigger |= Mouse.current.leftButton.isPressed;
                    primaryBtn |= Keyboard.current.rKey.wasPressedThisFrame;
                }
                else
                {
                    if (Keyboard.current.hKey.wasPressedThisFrame)
                    {
                        _desktopGripToggled = !_desktopGripToggled;
                        Debug.Log($"[LeftHand] H pressed -> Grip toggled to: {_desktopGripToggled}");
                    }
                    grip |= _desktopGripToggled;
                    primaryBtn |= Keyboard.current.fKey.wasPressedThisFrame;
                }
            }
        }

        private void TryGrabNearest()
        {
            _nearbyGrabbables.Clear();
            int hitCount = Physics.OverlapSphereNonAlloc(transform.position, grabRadius, _overlapBuffer);
            for (int i = 0; i < hitCount; i++)
            {
                var col = _overlapBuffer[i];
                if (col == null || col.transform.IsChildOf(transform.root)) continue;

                var grabbable = col.GetComponentInParent<IGrabbable>();
                if (grabbable != null && !_nearbyGrabbables.Contains(grabbable))
                    _nearbyGrabbables.Add(grabbable);
            }

            if (_nearbyGrabbables.Count == 0)
            {
                Debug.LogWarning($"[{name}] Grab failed: No IGrabbable found within {grabRadius}m at {transform.position}. (Colliders hit: {hitCount})");
                _desktopGripToggled = false;
                return;
            }

            IGrabbable best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < _nearbyGrabbables.Count; i++)
            {
                var item = _nearbyGrabbables[i];
                float d = Vector3.SqrMagnitude(item.Transform.position - transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = item;
                }
            }

            bool wantSecondary = otherHand != null && otherHand.HeldObject == best && best.CanBeGrabbedBy(this, true);
            if (best != null && best.CanBeGrabbedBy(this, wantSecondary))
            {
                _heldObject = best;
                _holdingAsSecondary = wantSecondary;
                best.OnGrabbed(this, wantSecondary);
                Debug.Log($"[{name}] Grabbed '{best.Transform.name}' (Secondary: {wantSecondary})");
            }
        }

        public void ReleaseHeld()
        {
            if (_heldObject == null) return;
            var obj = _heldObject;
            Debug.Log($"[{name}] Released '{obj.Transform.name}'");
            _heldObject = null;
            _holdingAsSecondary = false;
            _desktopGripToggled = false;
            obj.OnReleased(this, _tracker.GetAverageVelocity(), _tracker.GetAverageAngularVelocity());
        }

        public void ForceClearReference(IGrabbable target)
        {
            if (_heldObject == target)
            {
                _heldObject = null;
                _holdingAsSecondary = false;
                _prevGrip = false;
                _desktopGripToggled = false;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, grabRadius);
        }
    }
}
