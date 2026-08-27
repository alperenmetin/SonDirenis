using SonDirenis.Shared;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;

namespace SonDirenis.Kale.Systems
{
    /// <summary>
    /// Alev Kulesi'nin büyü başlatması: hedefin O ANKİ konumunu işaretleyip telegraf
    /// entity'si doğurur. Patlama bu sistemde DEĞİL — burada sadece bölge işaretleniyor.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(TowerTargetingSystem))]
    public partial struct FlameBurstCastSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<FlameBurstConfig>();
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

            foreach (var (config, target, durum, kule) in
                     SystemAPI.Query<RefRO<FlameBurstConfig>, RefRO<TowerTarget>,
                                     RefRW<FlameBurstState>>()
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

                // Bölge burada kilitleniyor. Hedefi takip ETMİYOR — kaçış penceresinin
                // anlamlı olmasının tek sebebi bu.
                var merkez = SystemAPI.GetComponent<LocalTransform>(hedef).Position;

                Entity telegraf = ecb.CreateEntity();
                ecb.AddComponent(telegraf, LocalTransform.FromPosition(merkez));
                ecb.AddComponent(telegraf, new FlameTelegraph
                {
                    Center = merkez,
                    Radius = config.ValueRO.BurstRadius * skill.TowerRange,
                    TimeRemaining = config.ValueRO.TelegraphDuration,
                    TotalDuration = config.ValueRO.TelegraphDuration,
                    Damage = config.ValueRO.Damage * skill.TowerDamage,
                    Source = kule,
                });

                durum.ValueRW.Cooldown =
                    config.ValueRO.CastInterval * skill.TowerFireInterval;
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
