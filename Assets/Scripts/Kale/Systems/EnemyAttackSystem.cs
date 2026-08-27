using SonDirenis.Shared;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace SonDirenis.Kale.Systems
{
    /// <summary>
    /// Menzile girmiş düşmanların hedeflerine vurması.
    ///
    /// Hedef ya Ana Kule ya da Hero — yerleştirilebilir kuleler hiç hedeflenmediği için
    /// buraya da hiç girmez (Docs/Mekanikler.md → Kolidor Modeli).
    ///
    /// Hasar <see cref="DamageSource.Enemy"/> olarak yazılıyor: ne dost ateşi
    /// bağışıklığına takılıyor (Hero kule hasarına bağışık, düşman hasarına değil) ne de
    /// öldürme kredisi üretiyor.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(EnemyMovementSystem))]
    [UpdateBefore(typeof(DamageResolveSystem))]
    public partial struct EnemyAttackSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<EnemyAttackConfig>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            float dt = SystemAPI.Time.DeltaTime;
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (transform, ayar, hedef, durum, dusman) in
                     SystemAPI.Query<RefRO<LocalTransform>, RefRO<EnemyAttackConfig>,
                                     RefRO<EnemyTarget>, RefRW<EnemyAttackState>>()
                              .WithAll<EnemyTag>()
                              .WithNone<DeadTag>()
                              .WithEntityAccess())
            {
                if (durum.ValueRO.Cooldown > 0f)
                {
                    durum.ValueRW.Cooldown -= dt;
                    continue;
                }

                Entity hedefEntity = hedef.ValueRO.Value;
                if (hedefEntity == Entity.Null ||
                    !SystemAPI.HasComponent<LocalTransform>(hedefEntity) ||
                    !SystemAPI.HasComponent<Health>(hedefEntity) ||
                    SystemAPI.HasComponent<DeadTag>(hedefEntity))
                {
                    continue;
                }

                float3 hedefKonum = SystemAPI.GetComponent<LocalTransform>(hedefEntity).Position;
                float menzil = ayar.ValueRO.Range;

                if (math.distancesq(transform.ValueRO.Position, hedefKonum) > menzil * menzil)
                {
                    continue;
                }

                ecb.AppendToBuffer(hedefEntity, new IncomingDamage
                {
                    Amount = ayar.ValueRO.Damage,
                    Origin = dusman,
                    Kind = DamageSource.Enemy,
                });

                durum.ValueRW.Cooldown = ayar.ValueRO.Interval;
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
