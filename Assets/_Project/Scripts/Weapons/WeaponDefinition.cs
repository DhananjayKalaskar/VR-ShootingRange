
using UnityEngine;

namespace VRRange.Weapons
{
    public enum FireMode { Semi, Burst, Auto }

    [CreateAssetMenu(fileName = "NewWeaponDef", menuName = "VR Range/Weapon Definition")]
    public class WeaponDefinition : ScriptableObject
    {
        [Header("Identity & Ballistics")]
        public string weaponName = "Pistol";
        public float muzzleVelocity = 340f;
        public float baseDamage = 35f;
        public float weaponMass = 1.1f;

        [Header("Fire Rate & Modes")]
        public FireMode[] supportedModes = { FireMode.Semi };
        public float roundsPerMinute = 450f;
        public int burstCount = 3;

        [Header("Recoil & Reliability")]
        public Vector3 kickBackAndUp = new Vector3(0.015f, 0.035f, -0.04f);
        public float pitchKickDegrees = 6.5f;
        [Range(0.2f, 1f)] public float twoHandRecoilScale = 0.45f;
        [Range(0f, 0.15f)] public float jamProbability = 0.04f;
    }
}
