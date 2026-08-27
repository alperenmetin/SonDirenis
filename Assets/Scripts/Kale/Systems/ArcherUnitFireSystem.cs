using SonDirenis.Shared;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace SonDirenis.Kale.Systems
{
    /// <summary>
    /// Okçu birimlerinin ateşi. Cooldown biten ve geçerli hedefi olan her birim bir ok
    /// üretir. Ana Kule okçuları ve Gerilim Okçuları AYNI sistemi kullanır — fark sadece
    /// bake edilen değerlerde (Docs/Mimari.md → "Kule Tipi Mimarisi").
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(TowerTargetingSystem))]
    [UpdateBefore(typeof(DamageResolveSystem))]
    public partial struct ArcherUnitFireSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<ArcherUnit>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var ecb = new EntityCommandBuffer(Allocator.Temp);
            float dt = SystemAPI.Time.DeltaTime;

            foreach (var (transform, target, spawner, unit, durum, birim) in
                     SystemAPI.Query<RefRO<LocalTransform>, RefRO<TowerTarget>,
                                     RefRO<ArrowSpawner>, RefRO<ArcherUnit>,
                                     RefRW<ArcherUnitState>>()
                              .WithEntityAccess())
            {
                if (durum.ValueRO.Cooldown > 0f)
                {
                    durum.ValueRW.Cooldown -= dt;
                    continue;
                }

                // Ok prefab'ı atanmamışsa sessizce atla. Instantiate(Entity.Null)
                // istisna atıp bütün simülasyonu düşürürdü; Inspector'da prefab
                // atamayı unutmak tek bir kulenin ateş etmemesine mal olmalı, oyunun
                // çökmesine değil. Baker bake sırasında ayrıca uyarı basıyor.
                if (spawner.ValueRO.Prefab == Entity.Null)
                {
                    continue;
                }

                Entity hedef = target.ValueRO.Value;

                // Hedef aynı frame içinde ölmüş/yok olmuş olabilir — kilitlenilmiş
                // olması yeterli değil, hâlâ var olduğunu doğrula.
                if (hedef == Entity.Null || !SystemAPI.HasComponent<LocalTransform>(hedef))
                {
                    continue;
                }

                float3 namlu = transform.ValueRO.Position + spawner.ValueRO.MuzzleOffset;
                float3 hedefKonum = SystemAPI.GetComponent<LocalTransform>(hedef).Position;
                float3 yon = hedefKonum - namlu;

                float uzaklikKare = math.lengthsq(yon);
                if (uzaklikKare < 1e-6f)
                {
                    continue;
                }

                yon = yon * math.rsqrt(uzaklikKare);

                Entity ok = ecb.Instantiate(spawner.ValueRO.Prefab);
                ecb.SetComponent(ok, LocalTransform.FromPositionRotation(
                    namlu, quaternion.LookRotationSafe(yon, math.up())));
                ecb.SetComponent(ok, new Arrow
                {
                    Damage = unit.ValueRO.Damage,
                    HitRadius = spawner.ValueRO.HitRadius,
                    LifeRemaining = spawner.ValueRO.Lifetime,
                    Source = birim,
                });
                ecb.SetComponent(ok, new ArrowFlight
                {
                    Velocity = yon * spawner.ValueRO.Speed,
                });

                durum.ValueRW.Cooldown = unit.ValueRO.FireInterval;
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
