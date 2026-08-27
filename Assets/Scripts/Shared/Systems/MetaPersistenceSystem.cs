using SonDirenis.Core;
using Unity.Collections;
using Unity.Entities;

namespace SonDirenis.Shared
{
    /// <summary>
    /// Kalıcı ilerlemeyi diskten yükler ve değiştiğinde geri yazar.
    ///
    /// Yönetilen (<c>SystemBase</c>) olmak zorunda: dosya sistemi ve JSON serileştirme
    /// Burst'te çalışmaz. Mimari'nin kuralına uygun — <c>SystemBase</c> sadece Unity
    /// API'sine dokunulan yerlerde.
    ///
    /// Singleton'ı kendisi oluşturuyor, authoring'den gelmiyor: kalıcı ilerlemenin
    /// kaynağı sahne değil disk. Sahneye konsaydı her sahne kendi başlangıç puanını
    /// dayatırdı.
    /// </summary>
    [UpdateInGroup(typeof(InitializationSystemGroup))]
    public partial class MetaPersistenceSystem : SystemBase
    {
        protected override void OnCreate()
        {
            if (SystemAPI.HasSingleton<MetaProgress>())
            {
                return;
            }

            MetaSaveData kayit = MetaSave.Store.Load();

            Entity meta = EntityManager.CreateEntity(
                typeof(MetaProgress), typeof(MetaDirty), typeof(UnlockedSkillNode));

            EntityManager.SetName(meta, "MetaProgress");
            EntityManager.SetComponentData(meta, new MetaProgress
            {
                HeroSkillPoints = kayit.HeroSkillPoints,
                TowerSkillPoints = kayit.TowerSkillPoints,
            });

            var acilanlar = EntityManager.GetBuffer<UnlockedSkillNode>(meta);
            for (int i = 0; i < kayit.UnlockedNodes.Count; i++)
            {
                acilanlar.Add(new UnlockedSkillNode { NodeId = kayit.UnlockedNodes[i] });
            }

            // Yeni yüklenen veri "değişmiş" sayılmaz — hemen geri yazmanın anlamı yok.
            EntityManager.SetComponentEnabled<MetaDirty>(meta, false);
        }

        protected override void OnUpdate()
        {
            if (!SystemAPI.HasSingleton<MetaProgress>())
            {
                return;
            }

            Entity meta = SystemAPI.GetSingletonEntity<MetaProgress>();

            if (!EntityManager.IsComponentEnabled<MetaDirty>(meta))
            {
                return;
            }

            Kaydet(meta);
            EntityManager.SetComponentEnabled<MetaDirty>(meta, false);
        }

        /// <summary>
        /// Oyun kapanırken de yazılsın — dalga ortasında alt-F4 yapan oyuncu son
        /// kazandığı puanları kaybetmesin.
        /// </summary>
        protected override void OnDestroy()
        {
            if (!SystemAPI.HasSingleton<MetaProgress>())
            {
                return;
            }

            Entity meta = SystemAPI.GetSingletonEntity<MetaProgress>();
            if (EntityManager.IsComponentEnabled<MetaDirty>(meta))
            {
                Kaydet(meta);
            }
        }

        private void Kaydet(Entity meta)
        {
            var ilerleme = EntityManager.GetComponentData<MetaProgress>(meta);
            var acilanlar = EntityManager.GetBuffer<UnlockedSkillNode>(meta);

            var kayit = new MetaSaveData
            {
                Version = MetaSaveData.CurrentVersion,
                HeroSkillPoints = ilerleme.HeroSkillPoints,
                TowerSkillPoints = ilerleme.TowerSkillPoints,
            };

            for (int i = 0; i < acilanlar.Length; i++)
            {
                kayit.UnlockedNodes.Add(acilanlar[i].NodeId);
            }

            MetaSave.Store.Save(kayit);
        }
    }

    /// <summary>
    /// Kalıcı ilerlemeyi değiştiren sistemler için ortak yardımcı.
    /// </summary>
    public static class MetaProgressExtensions
    {
        /// <summary>Değişikliği işaretle — bir sonraki frame diske yazılır.</summary>
        public static void MarkMetaDirty(this EntityCommandBuffer ecb, Entity meta)
        {
            ecb.SetComponentEnabled<MetaDirty>(meta, true);
        }
    }
}
