using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VRRange.Weapons;

namespace VRRange.Targets
{
    public class TargetHitZone : MonoBehaviour, IBulletReceiver
    {
        [SerializeField] private TargetAgent ownerTarget;
        [SerializeField] private float damageMultiplier = 1.0f;

        private void Awake()
        {
            if (ownerTarget == null)
                ownerTarget = GetComponentInParent<TargetAgent>();
        }

        public void OnBulletImpact(float baseDamage, Vector3 hitPoint, Vector3 hitNormal, int shooterClientId)
        {
            if (ownerTarget != null)
            {
                float finalDamage = baseDamage * damageMultiplier;
                Debug.Log($"[HIT] {ownerTarget.name} -> {name} ({damageMultiplier}x) | Damage: {finalDamage:F1}");
                ownerTarget.ApplyDamage(finalDamage, shooterClientId);
            }
        }
    }
}
