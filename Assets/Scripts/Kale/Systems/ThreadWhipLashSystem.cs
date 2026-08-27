using SonDirenis.Shared;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace SonDirenis.Kale.Systems
{
    /// <summary>
    /// İplik Kırbacı'nın savuruş üretimi. Cooldown'u biten ve geçerli hedefi olan kule
    /// bir kırbaç entity'si doğurur; yön o an hedefe bakılarak kilitlenir.
    ///
    /// Yankı Kulesi'nden farkı: kırbaç hedefsiz savrulmaz. Uzayan bir hattın yönü olması
    /// gerekiyor, hedef yoksa nereye savrulacağı tanımsız.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(TowerTargetingSystem))]
    public partial struct ThreadWhipLashSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<ThreadWhipConfig>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            float dt = SystemAPI.Time.DeltaTime;
            if (!SystemAPI.TryGetSingleton(out SkillModifiers skill))
            {
                skill = SkillModifiers.Identity;
            }

            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (config, transform, target, durum, kule) in
                     SystemAPI.Query<RefRO<ThreadWhipConfig>, RefRO<LocalTransform>,
                                     RefRO<TowerTarget>, RefRW<ThreadWhipState>>()
                              .WithEntityAccess())
            {
                if (durum.ValueRO.Cooldown > 0f)
                {
                    durum.ValueRW.Cooldown -= dt;
                    continue;
                }

                Entity hedef = target.ValueRO.Value;
                if (hedef == Entity.Null || !SystemAPI.HasComponent<LocalTransform>(hedef))
                {
                    continue;
                }

                float3 kok = transform.ValueRO.Position;
                float3 yon = SystemAPI.GetComponent<LocalTransform>(hedef).Position - kok;

                float uzaklikKare = math.lengthsq(yon);
                if (uzaklikKare < 1e-6f)
                {
                    continue;
                }

                yon = yon * math.rsqrt(uzaklikKare);

                Entity kirbac = ecb.CreateEntity();
                ecb.AddComponent(kirbac, LocalTransform.FromPosition(kok));
                ecb.AddComponent(kirbac, new ThreadWhip
                {
                    Origin = kok,
                    Direction = yon,
                    Length = 0f,
                    MaxLength = config.ValueRO.MaxLength * skill.TowerRange,
                    ExtendSpeed = config.ValueRO.ExtendSpeed,
                    RetractSpeed = config.ValueRO.RetractSpeed,
                    Damage = config.ValueRO.Damage * skill.TowerDamage,
                    HitRadius = config.ValueRO.HitRadius,
                    Extending = true,
                    Source = kule,
                });
                ecb.AddBuffer<WhipHitRecord>(kirbac);

                durum.ValueRW.Cooldown =
                    config.ValueRO.LashInterval * skill.TowerFireInterval;
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
