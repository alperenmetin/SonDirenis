using SonDirenis.Shared;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;

namespace SonDirenis.Kale.Systems
{
    /// <summary>
    /// Kart satın alma ve boş slota yerleştirme.
    ///
    /// Kapı koşulu Docs/Mimari.md'de net: kule inşası sadece <b>Kale Modu VE Dinlenme
    /// Turu</b> iken açık. Sadece "Dinlenme Turu" yetmiyor (Hero sahadayken kale yönetimi
    /// kilitli), sadece "Kale Modu" da yetmiyor (dalga sürerken de kapalı).
    ///
    /// Doğrulamanın tamamı burada, UI'da değil: UI kuralları bilmek zorunda kalmasın,
    /// tek doğruluk noktası olsun.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(WavePhaseSystem))]
    public partial struct TowerPurchaseSystem : ISystem
    {
        private EntityQuery _sahadakiHeroSorgusu;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _sahadakiHeroSorgusu = SystemAPI.QueryBuilder()
                                            .WithAll<HeroTag, HeroDeployedTag>()
                                            .Build();

            state.RequireForUpdate<WaveState>();
            state.RequireForUpdate<RunEconomy>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            bool heroSahada = !_sahadakiHeroSorgusu.IsEmpty;
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (durum, ekonomi, kartlar, istekler) in
                     SystemAPI.Query<RefRO<WaveState>, RefRW<RunEconomy>,
                                     DynamicBuffer<OfferedCard>,
                                     DynamicBuffer<PurchaseCardRequest>>())
            {
                for (int i = 0; i < istekler.Length; i++)
                {
                    IstegiIsle(ref state, ref ecb, durum.ValueRO, ekonomi, kartlar,
                               istekler[i], heroSahada);
                }

                // İstekler her frame tüketilir — işlenmemiş istek birikmesin.
                istekler.Clear();
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }

        private static void IstegiIsle(ref SystemState state, ref EntityCommandBuffer ecb,
                                       in WaveState durum, RefRW<RunEconomy> ekonomi,
                                       DynamicBuffer<OfferedCard> kartlar,
                                       in PurchaseCardRequest istek, bool heroSahada)
        {
            if (durum.Phase != WavePhase.Rest || heroSahada)
            {
                return;
            }

            if (istek.CardIndex < 0 || istek.CardIndex >= kartlar.Length)
            {
                return;
            }

            OfferedCard kart = kartlar[istek.CardIndex];
            if (kart.Purchased)
            {
                return;
            }

            if (ekonomi.ValueRO.TowerCurrency < kart.Cost)
            {
                return;
            }

            if (istek.Slot == Entity.Null ||
                !state.EntityManager.HasComponent<TowerSlot>(istek.Slot))
            {
                return;
            }

            TowerSlot slot = state.EntityManager.GetComponentData<TowerSlot>(istek.Slot);
            if (slot.Occupied)
            {
                return;
            }

            ekonomi.ValueRW.TowerCurrency -= kart.Cost;

            kart.Purchased = true;
            kartlar[istek.CardIndex] = kart;

            slot.Occupied = true;
            slot.Built = kart.Type;
            ecb.SetComponent(istek.Slot, slot);

            // Gerçek kule entity'sini üretmek ayrı bir işin konusu (kule prefab'ları
            // Editor'de authoring edilmeli). Bu etiket dikişi şimdiden ayırıyor.
            ecb.AddComponent(istek.Slot, new TowerBuildPending { Type = kart.Type });
        }
    }
}
