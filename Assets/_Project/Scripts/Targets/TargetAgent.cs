using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace VRRange.Targets
{
    public enum TargetMovementType { Strafing, PopUp, ZigZag, Armored }
    public class TargetAgent : MonoBehaviour
    {
        [SerializeField] private TargetMovementType movementType = TargetMovementType.Strafing;
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private Transform pivotTransform;

        private float _currentHealth;
        private Vector3 _anchorPosition;
        private float _phaseOffset;
        private float _hitReactionTimer;
        private float _respawnTimer;
        private bool _isDowned;

        public TargetMovementType MovementType => movementType;
        public bool IsDowned => _isDowned;

        public void Initialize(Vector3 anchorPos, float phaseOffset)
        {
            _anchorPosition = anchorPos;
            _phaseOffset = phaseOffset;
            _currentHealth = maxHealth;
            _isDowned = false;
            _hitReactionTimer = 0f;
            transform.position = anchorPos;
            if (pivotTransform != null) pivotTransform.localRotation = Quaternion.identity;
        }

        public void ApplyDamage(float damage, int shooterClientId)
        {
            if (_isDowned) return;

            _currentHealth -= damage;
            _hitReactionTimer = 0.18f; // Flinch tilt reaction on every hit

            if (_currentHealth <= 0f)
            {
                _isDowned = true;
                _respawnTimer = 3.0f;
                if (pivotTransform != null)
                    pivotTransform.localRotation = Quaternion.Euler(85f, 0f, 0f); // Knocked flat
            }
        }

        // Called exclusively by TargetSimulationManager (zero per-object Update overhead)
        public void TickSimulation(float time, float deltaTime)
        {
            if (_isDowned)
            {
                _respawnTimer -= deltaTime;
                if (_respawnTimer <= 0f)
                {
                    _isDowned = false;
                    _currentHealth = maxHealth;
                    if (pivotTransform != null) pivotTransform.localRotation = Quaternion.identity;
                }
                return;
            }

            if (_hitReactionTimer > 0f)
            {
                _hitReactionTimer -= deltaTime;
                if (pivotTransform != null)
                    pivotTransform.localRotation = Quaternion.Euler(Mathf.Sin(_hitReactionTimer * 40f) * 18f, 0f, 0f);
            }
            else if (pivotTransform != null && movementType != TargetMovementType.PopUp)
            {
                pivotTransform.localRotation = Quaternion.identity;
            }

            float t = time + _phaseOffset;
            switch (movementType)
            {
                case TargetMovementType.Strafing:
                    transform.position = _anchorPosition + new Vector3(Mathf.Sin(t * 1.6f) * 1.4f, 0f, 0f);
                    break;

                case TargetMovementType.PopUp:
                    bool popped = Mathf.Sin(t * 1.2f) > 0f;
                    float targetPitch = popped ? 0f : 88f;
                    if (pivotTransform != null)
                        pivotTransform.localRotation = Quaternion.Slerp(
                            pivotTransform.localRotation,
                            Quaternion.Euler(targetPitch, 0f, 0f),
                            deltaTime * 10f);
                    break;

                case TargetMovementType.ZigZag:
                    transform.position = _anchorPosition + new Vector3(
                        Mathf.PingPong(t * 2.2f, 2.4f) - 1.2f,
                        0f,
                        Mathf.Sin(t * 2.5f) * 1.5f);
                    break;

                case TargetMovementType.Armored:
                    transform.position = _anchorPosition + new Vector3(Mathf.Cos(t * 1.1f) * 0.9f, 0f, 0f);
                    break;
            }
        }
    }
}
