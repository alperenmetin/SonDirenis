using SonDirenis.Shared;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;

namespace SonDirenis.Kale.Systems
{
    /// <summary>
    /// Ölen düşmanların ödülünü yazar ve entity'yi sahadan kaldırır.
    ///
    /// VARSAYIM (Docs/Mekanikler.md kazanım kaynağını TBD bırakıyor): Hero'nun bizzat
    /// öldürdükleri Hero Parası, diğerleri Kule Parası veriyor.
    ///
    /// Despawn da burada: ödül ile temizlik aynı olayın iki yüzü, ayrı sistemlere
    /// bölünürse "ödül verildi mi" durumunu ayrıca taşımak gerekirdi.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(DamageResolveSystem))]
    public partial struct EnemyRewardSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<RunEconomy>();
            state.RequireForUpdate<RewardConfig>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var ekonomi = SystemAPI.GetSingletonRW<RunEconomy>();
            var odul = SystemAPI.GetSingleton<RewardConfig>();

            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (kredi, dusman) in
                     SystemAPI.Query<RefRO<KillCredit>>()
                              .WithAll<EnemyTag, DeadTag>()
                              .WithEntityAccess())
            {
                if (kredi.ValueRO.ToHero)
                {
                    ekonomi.ValueRW.HeroCurrency += odul.HeroKillReward;
                }
                else
                {
                    ekonomi.ValueRW.TowerCurrency += odul.TowerKillReward;
                }

                ecb.DestroyEntity(dusman);
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
