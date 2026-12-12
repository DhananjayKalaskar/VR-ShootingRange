using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace VRRange.Interaction
{
    [RequireComponent(typeof(Rigidbody))]
    public class VRHandTracker : MonoBehaviour
    {
        [SerializeField] private Transform trackingAnchor;
        [SerializeField] private Transform headTransform;
        [SerializeField] private bool isRightHand = true;
        [SerializeField] private Vector3 desktopRestOffset = new Vector3(0.22f, -0.22f, 0.45f);

        private Rigidbody _rb;
        private readonly Vector3[] _velSamples = new Vector3[5];
        private readonly Vector3[] _angVelSamples = new Vector3[5];
        private Vector3 _lastPos;
        private Quaternion _lastRot;
        private int _sampleIndex;

        public bool IsRightHand => isRightHand;
        public Vector3 ShoulderEstimate => headTransform != null
            ? headTransform.position + headTransform.right * (isRightHand ? 0.18f : -0.18f) - Vector3.up * 0.22f
            : transform.position;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _lastPos = transform.position;
            _lastRot = transform.rotation;
        }

        private void FixedUpdate()
        {
            Vector3 targetPos;
            Quaternion targetRot;

            bool hasXrPose = trackingAnchor != null && trackingAnchor.localPosition.sqrMagnitude > 0.0001f;
            if (hasXrPose)
            {
                targetPos = trackingAnchor.position;
                targetRot = trackingAnchor.rotation;
            }
            else if (headTransform != null)
            {
                Vector3 offset = desktopRestOffset;
                offset.x = isRightHand ? Mathf.Abs(offset.x) : -Mathf.Abs(offset.x);
                targetPos = headTransform.TransformPoint(offset);
                targetRot = headTransform.rotation;
            }
            else
            {
                return;
            }

            _rb.MovePosition(targetPos);
            _rb.MoveRotation(targetRot);

            Vector3 frameVel = (targetPos - _lastPos) / Time.fixedDeltaTime;
            Quaternion deltaRot = targetRot * Quaternion.Inverse(_lastRot);
            deltaRot.ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180f) angle -= 360f;
            Vector3 frameAngVel = (axis * (angle * Mathf.Deg2Rad)) / Time.fixedDeltaTime;

            _velSamples[_sampleIndex] = frameVel;
            _angVelSamples[_sampleIndex] = frameAngVel;
            _sampleIndex = (_sampleIndex + 1) % _velSamples.Length;

            _lastPos = targetPos;
            _lastRot = targetRot;
        }

        public Vector3 GetAverageVelocity()
        {
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < _velSamples.Length; i++) sum += _velSamples[i];
            return sum / _velSamples.Length;
        }

        public Vector3 GetAverageAngularVelocity()
        {
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < _angVelSamples.Length; i++) sum += _angVelSamples[i];
            return sum / _angVelSamples.Length;
        }
    }
}

