using SonDirenis.Shared;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;

namespace SonDirenis.Kale.Systems
{
    /// <summary>
    /// Yankı Kulesi'nin periyodik dalga üretimi.
    ///
    /// VARSAYIM: dalga menzilde düşman olup olmadığına bakılmaksızın periyodik olarak
    /// çıkar (Mekanikler.md "Periyodik" diyor, koşul belirtmiyor). Boş dalgalar ucuz —
    /// yayılan halka düşman yoksa hiçbir şeye dokunmadan sönüyor. Görsel/işitsel geri
    /// bildirim açısından da kulenin sürekli "çalışıyor" görünmesi doğru.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial struct EchoPulseEmitSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<EchoPulseConfig>();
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

            foreach (var (config, transform, durum, kule) in
                     SystemAPI.Query<RefRO<EchoPulseConfig>, RefRO<LocalTransform>,
                                     RefRW<EchoPulseState>>()
                              .WithEntityAccess())
            {
                if (durum.ValueRO.Cooldown > 0f)
                {
                    durum.ValueRW.Cooldown -= dt;
                    continue;
                }

                Entity dalga = ecb.CreateEntity();

                // Dalga kulenin konumunda doğar ve orada sabit kalır; genişleyen şey
                // yarıçapı, konumu değil.
                ecb.AddComponent(dalga, LocalTransform.FromPosition(transform.ValueRO.Position));
                ecb.AddComponent(dalga, new EchoPulse
                {
                    Radius = 0f,
                    PreviousRadius = 0f,
                    MaxRadius = config.ValueRO.MaxRadius * skill.TowerRange,
                    Damage = config.ValueRO.Damage * skill.TowerDamage,
                    ExpandSpeed = config.ValueRO.ExpandSpeed,
                    SlowFactor = config.ValueRO.SlowFactor,
                    SlowDuration = config.ValueRO.SlowDuration,
                    RevealDuration = config.ValueRO.RevealDuration,
                    Source = kule,
                });

                durum.ValueRW.Cooldown =
                    config.ValueRO.PulseInterval * skill.TowerFireInterval;
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
