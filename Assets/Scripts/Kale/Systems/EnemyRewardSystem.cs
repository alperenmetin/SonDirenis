using SonDirenis.Shared;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;

namespace SonDirenis.Kale.Systems
{
    /// <summary>
    /// Ölen düşmanların ödülünü yazar ve entity'yi sahadan kaldırır.
    ///
    /// Her öldürme İKİ şey verir:
    ///   • run-içi PARA — kim öldürürse öldürsün, kule almaya yarar
    ///   • kalıcı PUAN — Hero öldürdüyse hero puanı, kuleler öldürdüyse kule puanı
    ///
    /// Puan kalıcı olduğu için değişiklik <see cref="MetaDirty"/> ile işaretleniyor;
    /// diske yazmayı <see cref="MetaPersistenceSystem"/> yapıyor. Burada dosyaya
    /// dokunulmuyor — bu sistem Burst'te kalabilsin diye.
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
            state.RequireForUpdate<MetaProgress>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var ekonomi = SystemAPI.GetSingletonRW<RunEconomy>();
            var meta = SystemAPI.GetSingletonRW<MetaProgress>();
            var odul = SystemAPI.GetSingleton<RewardConfig>();

            var ecb = new EntityCommandBuffer(Allocator.Temp);
            bool metaDegisti = false;

            foreach (var (kredi, dusman) in
                     SystemAPI.Query<RefRO<KillCredit>>()
                              .WithAll<EnemyTag, DeadTag>()
                              .WithEntityAccess())
            {
                ekonomi.ValueRW.Money += odul.MoneyPerKill;

                if (kredi.ValueRO.ToHero)
                {
                    meta.ValueRW.HeroSkillPoints += odul.HeroPointPerKill;
                }
                else
                {
                    meta.ValueRW.TowerSkillPoints += odul.TowerPointPerKill;
                }

                metaDegisti = true;
                ecb.DestroyEntity(dusman);
            }

            if (metaDegisti)
            {
                // Frame başına tek işaretleme — on düşman ölse de tek yazma olur.
                ecb.SetComponentEnabled<MetaDirty>(
                    SystemAPI.GetSingletonEntity<MetaProgress>(), true);
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
