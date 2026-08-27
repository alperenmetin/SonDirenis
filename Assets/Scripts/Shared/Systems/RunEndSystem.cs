using Unity.Burst;
using Unity.Collections;
using Unity.Entities;

namespace SonDirenis.Shared
{
    /// <summary>
    /// Run'ın bittiğine karar verir: Ana Kule düştü ya da Hero düştü (permadeath).
    ///
    /// Bitişte kalıcı ilerleme diske yazılmak üzere işaretleniyor. Bu, ekonominin
    /// ayrımının pratik karşılığı: run-içi PARA kaybolur, kazanılan PUANLAR kalır.
    /// Docs/Mekanikler.md "Hero düşerse, direniş de düşer" diyor — ama oyuncunun o run'da
    /// kazandığı ilerleme düşmüyor, bir sonraki run'a taşınıyor.
    ///
    /// Singleton'ı kendisi kuruyor; sahneye bir "run durumu" nesnesi koymayı unutmak
    /// oyunun bitişini sessizce devre dışı bırakmasın.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(DamageResolveSystem))]
    public partial struct RunEndSystem : ISystem
    {
        private EntityQuery _dusenAnaKule;
        private EntityQuery _dusenHero;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _dusenAnaKule = SystemAPI.QueryBuilder()
                                     .WithAll<MainTowerTag, DeadTag>()
                                     .Build();

            _dusenHero = SystemAPI.QueryBuilder()
                                  .WithAll<HeroTag, DeadTag>()
                                  .Build();

            Entity durum = state.EntityManager.CreateEntity(typeof(RunState));
            state.EntityManager.SetComponentData(durum, new RunState
            {
                IsOver = false,
                Reason = RunEndReason.None,
            });
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var durum = SystemAPI.GetSingletonRW<RunState>();

            // Bir kez biter; ikinci bir sebep ilkini ezmemeli.
            if (durum.ValueRO.IsOver)
            {
                return;
            }

            RunEndReason sebep = RunEndReason.None;

            if (!_dusenAnaKule.IsEmpty)
            {
                sebep = RunEndReason.MainTowerFallen;
            }
            else if (!_dusenHero.IsEmpty)
            {
                sebep = RunEndReason.HeroFallen;
            }

            if (sebep == RunEndReason.None)
            {
                return;
            }

            durum.ValueRW.IsOver = true;
            durum.ValueRW.Reason = sebep;

            // Kazanılan puanlar run bitişinde kesin olarak yazılsın.
            if (SystemAPI.HasSingleton<MetaProgress>())
            {
                var ecb = new EntityCommandBuffer(Allocator.Temp);
                ecb.SetComponentEnabled<MetaDirty>(
                    SystemAPI.GetSingletonEntity<MetaProgress>(), true);
                ecb.Playback(state.EntityManager);
                ecb.Dispose();
            }
        }
    }
}
