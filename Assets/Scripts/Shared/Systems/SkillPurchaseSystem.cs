using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace SonDirenis.Shared
{
    /// <summary>
    /// Skill düğümü açma. Doğrulamanın tamamı burada, UI'da değil.
    ///
    /// Dört koşul: düğüm var mı, zaten açık mı, önkoşulu açık mı, o ağacın puanı yetiyor mu.
    /// Hero puanı hero ağacında, kule puanı kule ağacında harcanır — birbirine
    /// dönüştürülemez, iki ayrı ilerleme hattı olmasının bütün anlamı bu.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial struct SkillPurchaseSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<SkillTreeTag>();
            state.RequireForUpdate<MetaProgress>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            Entity metaEntity = SystemAPI.GetSingletonEntity<MetaProgress>();
            var meta = SystemAPI.GetSingletonRW<MetaProgress>();
            var acilanlar = SystemAPI.GetBuffer<UnlockedSkillNode>(metaEntity);

            bool degisti = false;
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (tanimlar, istekler) in
                     SystemAPI.Query<DynamicBuffer<SkillNodeDefinition>,
                                     DynamicBuffer<SkillPurchaseRequest>>()
                              .WithAll<SkillTreeTag>())
            {
                for (int i = 0; i < istekler.Length; i++)
                {
                    if (Ac(tanimlar, acilanlar, meta, istekler[i].NodeId))
                    {
                        degisti = true;
                    }
                }

                istekler.Clear();
            }

            if (degisti)
            {
                ecb.SetComponentEnabled<MetaDirty>(metaEntity, true);
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }

        private static bool Ac(in DynamicBuffer<SkillNodeDefinition> tanimlar,
                               DynamicBuffer<UnlockedSkillNode> acilanlar,
                               RefRW<MetaProgress> meta, int nodeId)
        {
            int indeks = TanimBul(tanimlar, nodeId);
            if (indeks < 0)
            {
                return false;
            }

            SkillNodeDefinition dugum = tanimlar[indeks];

            if (Acik(acilanlar, dugum.Id))
            {
                return false;
            }

            // Önkoşul 0 = kök düğüm.
            if (dugum.PrerequisiteId != 0 && !Acik(acilanlar, dugum.PrerequisiteId))
            {
                return false;
            }

            if (dugum.Tree == SkillTree.Hero)
            {
                if (meta.ValueRO.HeroSkillPoints < dugum.Cost)
                {
                    return false;
                }

                meta.ValueRW.HeroSkillPoints -= dugum.Cost;
            }
            else
            {
                if (meta.ValueRO.TowerSkillPoints < dugum.Cost)
                {
                    return false;
                }

                meta.ValueRW.TowerSkillPoints -= dugum.Cost;
            }

            acilanlar.Add(new UnlockedSkillNode { NodeId = dugum.Id });
            return true;
        }

        private static int TanimBul(in DynamicBuffer<SkillNodeDefinition> tanimlar, int id)
        {
            for (int i = 0; i < tanimlar.Length; i++)
            {
                if (tanimlar[i].Id == id)
                {
                    return i;
                }
            }

            return -1;
        }

        private static bool Acik(in DynamicBuffer<UnlockedSkillNode> acilanlar, int id)
        {
            for (int i = 0; i < acilanlar.Length; i++)
            {
                if (acilanlar[i].NodeId == id)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// Açılmış düğümlerin toplam etkisini hesaplayıp <see cref="SkillModifiers"/>
    /// singleton'ına yazar.
    ///
    /// Her frame yeniden hesaplanıyor ama liste onlarca eleman — ölçülebilir bir maliyet
    /// değil. Alternatifi "değişti mi" durumunu ayrıca taşımak olurdu; bu boyutta
    /// karmaşıklık, kazandırdığından pahalı.
    ///
    /// Satın almadan SONRA çalışması şart, yoksa yeni açılan düğüm bir frame gecikirdi.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(SkillPurchaseSystem))]
    public partial struct SkillModifierAggregateSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<SkillTreeTag>();
            state.RequireForUpdate<MetaProgress>();

            // Toplamı taşıyacak singleton'ı kendisi kuruyor — authoring'e bağımlı olmasın.
            Entity mod = state.EntityManager.CreateEntity(typeof(SkillModifiers));
            state.EntityManager.SetComponentData(mod, SkillModifiers.Identity);
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            Entity metaEntity = SystemAPI.GetSingletonEntity<MetaProgress>();
            var acilanlar = SystemAPI.GetBuffer<UnlockedSkillNode>(metaEntity);

            var toplam = SkillModifiers.Identity;

            foreach (var tanimlar in
                     SystemAPI.Query<DynamicBuffer<SkillNodeDefinition>>().WithAll<SkillTreeTag>())
            {
                for (int i = 0; i < tanimlar.Length; i++)
                {
                    SkillNodeDefinition dugum = tanimlar[i];

                    if (!Acik(acilanlar, dugum.Id))
                    {
                        continue;
                    }

                    Uygula(ref toplam, dugum);
                }
            }

            // Azaltma etkileri sıfırın altına inmesin — sıfır cooldown/atış aralığı
            // bölme hatası ve sonsuz atış demek.
            toplam.DashCooldown = math.max(0.05f, toplam.DashCooldown);
            toplam.TowerFireInterval = math.max(0.05f, toplam.TowerFireInterval);

            SystemAPI.SetSingleton(toplam);
        }

        private static void Uygula(ref SkillModifiers toplam, in SkillNodeDefinition dugum)
        {
            switch (dugum.Effect)
            {
                case SkillEffect.HeroDamage:
                    toplam.HeroDamage += dugum.Value;
                    break;
                case SkillEffect.HeroMoveSpeed:
                    toplam.HeroMoveSpeed += dugum.Value;
                    break;
                case SkillEffect.HeroMaxHealth:
                    toplam.HeroMaxHealthBonus += dugum.Value;
                    break;
                case SkillEffect.DashCooldown:
                    toplam.DashCooldown -= dugum.Value;
                    break;
                case SkillEffect.DashDuration:
                    toplam.DashDurationBonus += dugum.Value;
                    break;
                case SkillEffect.TowerDamage:
                    toplam.TowerDamage += dugum.Value;
                    break;
                case SkillEffect.TowerRange:
                    toplam.TowerRange += dugum.Value;
                    break;
                case SkillEffect.TowerFireRate:
                    toplam.TowerFireInterval -= dugum.Value;
                    break;
                case SkillEffect.ArcherUnitCount:
                    toplam.ArcherUnitBonus += (int)dugum.Value;
                    break;
            }
        }

        private static bool Acik(in DynamicBuffer<UnlockedSkillNode> acilanlar, int id)
        {
            for (int i = 0; i < acilanlar.Length; i++)
            {
                if (acilanlar[i].NodeId == id)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
