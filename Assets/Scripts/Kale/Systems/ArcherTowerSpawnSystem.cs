using SonDirenis.Shared;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace SonDirenis.Kale.Systems
{
    /// <summary>
    /// <see cref="ArcherTowerConfig"/> taşıyan ama birimleri henüz kurulmamış kuleler için
    /// bağımsız okçu birimi entity'leri üretir.
    ///
    /// Birimler kule etrafında eşit açılı bir halkaya dizilir ve atışları zaman içinde
    /// KAYDIRILIR (birinci birim hemen, diğerleri sırayla) — hepsi aynı anda ateş edip
    /// salvo yapmasın, "bağımsız birimler" hissi korunsun.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateBefore(typeof(TowerTargetingSystem))]
    public partial struct ArcherTowerSpawnSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<ArcherTowerConfig>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            if (!SystemAPI.TryGetSingleton(out SkillModifiers skill))
            {
                skill = SkillModifiers.Identity;
            }

            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (config, transform, kule) in
                     SystemAPI.Query<RefRO<ArcherTowerConfig>, RefRO<LocalTransform>>()
                              .WithNone<ArcherTowerSpawned>()
                              .WithEntityAccess())
            {
                int adet = math.max(0, config.ValueRO.UnitCount + skill.ArcherUnitBonus);

                for (int i = 0; i < adet; i++)
                {
                    float aci = adet > 1 ? (2f * math.PI * i) / adet : 0f;
                    float3 ofset = new float3(
                        math.cos(aci) * config.ValueRO.UnitRingRadius,
                        0f,
                        math.sin(aci) * config.ValueRO.UnitRingRadius);

                    Entity birim = ecb.CreateEntity();

                    ecb.AddComponent(birim, LocalTransform.FromPosition(
                        transform.ValueRO.Position + ofset));

                    ecb.AddComponent(birim, new ArcherUnit
                    {
                        Damage = config.ValueRO.Damage * skill.TowerDamage,
                        FireInterval = config.ValueRO.FireInterval * skill.TowerFireInterval,
                    });

                    // Atışları kaydır: birimler sırayla ateş etsin, hep birlikte değil.
                    ecb.AddComponent(birim, new ArcherUnitState
                    {
                        Cooldown = adet > 0 ? (config.ValueRO.FireInterval * i) / adet : 0f,
                    });

                    ecb.AddComponent(birim, new TowerRange { Value = config.ValueRO.Range });
                    ecb.AddComponent(birim, new TowerTarget { Value = Entity.Null });
                    ecb.AddComponent(birim, new ArcherUnitOwner { Value = kule });

                    ecb.AddComponent(birim, new ArrowSpawner
                    {
                        Prefab = config.ValueRO.ArrowPrefab,
                        Speed = config.ValueRO.ArrowSpeed,
                        Lifetime = config.ValueRO.ArrowLifetime,
                        HitRadius = config.ValueRO.ArrowHitRadius,
                        MuzzleOffset = new float3(0f, config.ValueRO.MuzzleHeight, 0f),
                    });
                }

                ecb.AddComponent<ArcherTowerSpawned>(kule);
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
