using SonDirenis.Shared;
using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;

namespace SonDirenis.Kale.Systems
{
    /// <summary>
    /// Dalga ⟷ Dinlenme durum makinesi ve Dinlenme Turu'nun kart çekilişi.
    ///
    /// Dalga, "spawn edilmiş düşman var VE sahada canlı düşman kalmadı" olunca biter.
    /// Sadece "canlı düşman yok" yetmez — dalga daha başlamamış da olabilir.
    ///
    /// Kart çekilişi burada, ayrı bir sistemde değil: çekiliş faza GİRİŞ anında bir kez
    /// olan bir şey, kendi başına her frame koşacak bir işi yok. Ayrı sistem olsaydı
    /// "faza yeni mi girildi" bilgisini paylaşmak için ekstra durum gerekirdi.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial struct WavePhaseSystem : ISystem
    {
        private EntityQuery _canliDusmanSorgusu;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _canliDusmanSorgusu = SystemAPI.QueryBuilder()
                                           .WithAll<EnemyTag>()
                                           .WithNone<DeadTag>()
                                           .Build();

            state.RequireForUpdate<WaveState>();
            state.RequireForUpdate<WaveConfig>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            float dt = SystemAPI.Time.DeltaTime;
            int canliDusman = _canliDusmanSorgusu.CalculateEntityCount();

            foreach (var (durum, ayar, kartlar) in
                     SystemAPI.Query<RefRW<WaveState>, RefRO<WaveConfig>,
                                     DynamicBuffer<OfferedCard>>())
            {
                durum.ValueRW.PhaseElapsed += dt;

                if (durum.ValueRO.Phase == WavePhase.Wave)
                {
                    if (durum.ValueRO.SpawnedThisWave > 0 && canliDusman == 0)
                    {
                        durum.ValueRW.Phase = WavePhase.Rest;
                        durum.ValueRW.PhaseElapsed = 0f;

                        KartlariCek(ref durum.ValueRW, ayar.ValueRO, kartlar);
                    }

                    continue;
                }

                if (durum.ValueRO.PhaseElapsed >= ayar.ValueRO.RestDuration)
                {
                    durum.ValueRW.Phase = WavePhase.Wave;
                    durum.ValueRW.PhaseElapsed = 0f;
                    durum.ValueRW.WaveIndex += 1;
                    durum.ValueRW.SpawnedThisWave = 0;

                    // Alınmayan kartlar kaybolur — el, mağaza değil.
                    kartlar.Clear();
                }
            }
        }

        /// <summary>
        /// Her Dinlenme Turu'nda garantili 3-4 rastgele kule kartı
        /// (Docs/Mekanikler.md). Tekrar eden tipe izin veriliyor: dört kule varken
        /// tekrarsız çekiliş, dört kart istendiğinde her seferinde tüm desteyi vermek
        /// olurdu — rastgeleliğin bütün anlamı kaybolurdu.
        /// </summary>
        private static void KartlariCek(ref WaveState durum, in WaveConfig ayar,
                                        DynamicBuffer<OfferedCard> kartlar)
        {
            kartlar.Clear();

            int adet = math.max(0, ayar.CardsPerRest);
            for (int i = 0; i < adet; i++)
            {
                var tip = (TowerCardType)durum.Rng.NextInt(0, 4);

                kartlar.Add(new OfferedCard
                {
                    Type = tip,
                    Cost = KartMaliyeti(tip),
                    Purchased = false,
                });
            }
        }

        /// <summary>
        /// TODO(denge): maliyetler tamamen placeholder, hiçbir dengeleme yapılmadı.
        /// Tek bir yerde durması bilinçli — denge verisi Inspector'a taşınana kadar
        /// değiştirilecek tek nokta burası.
        /// </summary>
        private static int KartMaliyeti(TowerCardType tip)
        {
            switch (tip)
            {
                case TowerCardType.Archer: return 60;
                case TowerCardType.Echo: return 50;
                case TowerCardType.Whip: return 70;
                case TowerCardType.Flame: return 80;
                default: return 60;
            }
        }
    }
}
