using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace VRRange.Weapons
{
    public enum SurfaceBehavior { Stop, Penetrate, Ricochet }
    public class SurfaceMaterial : MonoBehaviour
    {
        [SerializeField] private SurfaceBehavior behavior = SurfaceBehavior.Stop;
        [Range(0.1f, 1f)][SerializeField] private float velocityRetention = 0.65f;
        [Range(0.1f, 1f)][SerializeField] private float damageRetention = 0.60f;
        [SerializeField] private float minPenetrationDamage = 15f;
        [SerializeField] private float thicknessMeters = 0.06f;

        public SurfaceBehavior Behavior => behavior;
        public float VelocityRetention => velocityRetention;
        public float DamageRetention => damageRetention;
        public float MinPenetrationDamage => minPenetrationDamage;
        public float ThicknessMeters => thicknessMeters;
    }
}
