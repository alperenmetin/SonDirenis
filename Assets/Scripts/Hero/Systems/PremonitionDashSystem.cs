using SonDirenis.Shared;
using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;

namespace SonDirenis.Hero.Systems
{
    /// <summary>
    /// Önsezi Sıçraması'nı açar/kapatır ve dokunulmazlık penceresini yönetir.
    ///
    /// Hareketten ÖNCE çalışır ki hız çarpanı aynı frame'de işlesin — bir frame gecikme,
    /// "acil durum butonu" olması gereken bir yetenekte hissedilir bir gecikmedir.
    /// Hasar çözümlemesinden de önce çalışır ki pencere aynı frame içinde koruma sağlasın.
    ///
    /// Cooldown pencere BAŞLARKEN işlemeye başlıyor (pencere bitince değil): oyuncunun
    /// gerçek bekleme süresi Cooldown, Cooldown+Duration değil. Bu bilinçli bir seçim,
    /// Mekanikler.md ikisini de belirtmiyor.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateBefore(typeof(HeroMovementSystem))]
    [UpdateBefore(typeof(DamageResolveSystem))]
    public partial struct PremonitionDashSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<PremonitionDashState>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            float dt = SystemAPI.Time.DeltaTime;

            if (!SystemAPI.TryGetSingleton(out SkillModifiers skill))
            {
                skill = SkillModifiers.Identity;
            }

            foreach (var (girdi, ayar, durum, hero) in
                     SystemAPI.Query<RefRO<HeroInput>, RefRO<PremonitionDashConfig>,
                                     RefRW<PremonitionDashState>>()
                              .WithAll<HeroTag, HeroDeployedTag>()
                              .WithEntityAccess())
            {
                if (durum.ValueRO.CooldownRemaining > 0f)
                {
                    durum.ValueRW.CooldownRemaining =
                        math.max(0f, durum.ValueRO.CooldownRemaining - dt);
                }

                bool aktifti = durum.ValueRO.ActiveRemaining > 0f;

                if (aktifti)
                {
                    durum.ValueRW.ActiveRemaining =
                        math.max(0f, durum.ValueRO.ActiveRemaining - dt);
                }
                else if (girdi.ValueRO.DashPressed && durum.ValueRO.CooldownRemaining <= 0f)
                {
                    durum.ValueRW.ActiveRemaining =
                        ayar.ValueRO.Duration + skill.DashDurationBonus;
                    durum.ValueRW.CooldownRemaining =
                        ayar.ValueRO.Cooldown * skill.DashCooldown;
                }

                bool aktif = durum.ValueRO.ActiveRemaining > 0f;

                if (SystemAPI.HasComponent<Invulnerable>(hero) &&
                    SystemAPI.IsComponentEnabled<Invulnerable>(hero) != aktif)
                {
                    SystemAPI.SetComponentEnabled<Invulnerable>(hero, aktif);
                }
            }
        }
    }
}
