using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace VRRange.Weapons
{
    public interface IBulletReceiver
    {
        void OnBulletImpact(float baseDamage, Vector3 hitPoint, Vector3 hitNormal, int shooterClientId);
    }
}
