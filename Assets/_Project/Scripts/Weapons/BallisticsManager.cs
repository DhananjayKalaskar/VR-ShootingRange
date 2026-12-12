using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Profiling;
using UnityEngine;

namespace VRRange.Weapons
{
    public struct BulletData
    {
        public float3 Position;
        public float3 Velocity;
        public float Damage;
        public float Lifetime;
        public int ShooterClientId;
        public bool Active;
    }

    [BurstCompile]
    public struct IntegrateBulletsJob : IJobParallelFor
    {
        public NativeArray<BulletData> Bullets;
        [WriteOnly] public NativeArray<RaycastCommand> Commands;
        public float3 Gravity;
        public float3 Wind;
        public float DeltaTime;
        public QueryParameters QueryParams;

        public void Execute(int index)
        {
            BulletData b = Bullets[index];
            if (!b.Active)
            {
                Commands[index] = default;
                return;
            }

            b.Lifetime -= DeltaTime;
            if (b.Lifetime <= 0f)
            {
                b.Active = false;
                Bullets[index] = b;
                Commands[index] = default;
                return;
            }

            // Velocity Verlet integration + swept segment prevents tunneling through thin walls
            float3 nextVel = b.Velocity + (Gravity + Wind) * DeltaTime;
            float3 step = (b.Velocity + nextVel) * 0.5f * DeltaTime;
            float dist = math.length(step);

            if (dist > 0.0001f)
                Commands[index] = new RaycastCommand(b.Position, step / dist, QueryParams, dist);
            else
                Commands[index] = default;

            b.Position += step;
            b.Velocity = nextVel;
            Bullets[index] = b;
        }
    }
    public class BallisticsManager : MonoBehaviour
    {
        public const int MaxBullets = 600;

        [SerializeField] private LayerMask collisionMask = ~0;
        [SerializeField] private Vector3 windAcceleration = new Vector3(1.8f, 0f, 0f);
        [SerializeField] private bool drawDebugTrails = true;

        private NativeArray<BulletData> _bullets;
        private NativeArray<RaycastCommand> _commands;
        private NativeArray<RaycastHit> _results;
        private int _ringCursor;
        private int _activeCount;

        private static readonly ProfilerMarker BallisticsMarker = new ProfilerMarker("VRRange.Ballistics.FixedUpdate");

        public int ActiveBulletCount => _activeCount;

        private void Awake()
        {
            _bullets = new NativeArray<BulletData>(MaxBullets, Allocator.Persistent);
            _commands = new NativeArray<RaycastCommand>(MaxBullets, Allocator.Persistent);
            _results = new NativeArray<RaycastHit>(MaxBullets, Allocator.Persistent);
        }

        public void SpawnBullet(Vector3 origin, Vector3 velocity, float damage, int shooterClientId = 0)
        {
            for (int i = 0; i < MaxBullets; i++)
            {
                int idx = (_ringCursor + i) % MaxBullets;
                if (!_bullets[idx].Active)
                {
                    _bullets[idx] = new BulletData
                    {
                        Position = origin,
                        Velocity = velocity,
                        Damage = damage,
                        Lifetime = 4.0f,
                        ShooterClientId = shooterClientId,
                        Active = true
                    };
                    _ringCursor = (idx + 1) % MaxBullets;
                    return;
                }
            }
        }

        private void FixedUpdate()
        {
            using (BallisticsMarker.Auto())
            {
                var job = new IntegrateBulletsJob
                {
                    Bullets = _bullets,
                    Commands = _commands,
                    Gravity = Physics.gravity,
                    Wind = windAcceleration,
                    DeltaTime = Time.fixedDeltaTime,
                    QueryParams = new QueryParameters(collisionMask, false, QueryTriggerInteraction.Ignore)
                };

                JobHandle integrateHandle = job.Schedule(MaxBullets, 64);
                JobHandle raycastHandle = RaycastCommand.ScheduleBatch(_commands, _results, 32, integrateHandle);
                raycastHandle.Complete();

                int count = 0;
                for (int i = 0; i < MaxBullets; i++)
                {
                    BulletData b = _bullets[i];
                    if (!b.Active) continue;
                    count++;

                    RaycastHit hit = _results[i];
                    if (hit.collider != null)
                    {
                        if (drawDebugTrails)
                            Debug.DrawLine(_commands[i].from, hit.point, Color.red, 0.4f);
                        ResolveHit(i, b, hit);
                    }
                    else if (drawDebugTrails)
                    {
                        Debug.DrawLine(_commands[i].from, b.Position, Color.cyan, 0.25f);
                    }
                }
                _activeCount = count;
            }
        }

        private void ResolveHit(int index, BulletData b, RaycastHit hit)
        {
            if (hit.collider.TryGetComponent<IBulletReceiver>(out var receiver))
            {
                receiver.OnBulletImpact(b.Damage, hit.point, hit.normal, b.ShooterClientId);
            }

            if (hit.collider.TryGetComponent<SurfaceMaterial>(out var surface))
            {
                float speed = math.length(b.Velocity);
                if (surface.Behavior == SurfaceBehavior.Ricochet && speed > 35f)
                {
                    b.Velocity = Vector3.Reflect(b.Velocity, hit.normal) * surface.VelocityRetention;
                    b.Position = hit.point + hit.normal * 0.015f;
                    b.Damage *= surface.DamageRetention;
                    _bullets[index] = b;
                    return;
                }

                if (surface.Behavior == SurfaceBehavior.Penetrate && b.Damage >= surface.MinPenetrationDamage)
                {
                    Vector3 dir = math.normalize(b.Velocity);
                    b.Velocity *= surface.VelocityRetention;
                    b.Position = hit.point + dir * (surface.ThicknessMeters + 0.02f);
                    b.Damage *= surface.DamageRetention;
                    _bullets[index] = b;
                    return;
                }
            }

            b.Active = false;
            _bullets[index] = b;
        }

        private void OnDestroy()
        {
            if (_bullets.IsCreated) _bullets.Dispose();
            if (_commands.IsCreated) _commands.Dispose();
            if (_results.IsCreated) _results.Dispose();
        }
    }
}
