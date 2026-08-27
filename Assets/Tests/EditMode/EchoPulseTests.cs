using NUnit.Framework;
using SonDirenis.Kale;
using SonDirenis.Kale.Systems;
using SonDirenis.Shared;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace SonDirenis.Tests.EditMode
{
    /// <summary>
    /// Yankı Kulesi testleri. En kritik olanı <see cref="Dalga_HasarVermez"/> — bu kule
    /// SUP tipi ve hasar vermemesi bir kez yanlış yazılmıştı, regresyona karşı kilitli.
    /// </summary>
    public class EchoPulseTests
    {
        private World _dunya;
        private EntityManager _em;

        [SetUp]
        public void Kur()
        {
            _dunya = new World("YankiTestDunyasi");
            _em = _dunya.EntityManager;

            var grup = _dunya.GetOrCreateSystemManaged<SimulationSystemGroup>();
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<EchoPulseEmitSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<EchoPulseSweepSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<TowerTargetingSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<StatusExpirySystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<DamageResolveSystem>());
            grup.SortSystems();
        }

        [TearDown]
        public void Yikim()
        {
            _dunya.Dispose();
        }

        private void Ilerlet(int kare, float dt = 0.1f)
        {
            var grup = _dunya.GetExistingSystemManaged<SimulationSystemGroup>();
            for (int i = 0; i < kare; i++)
            {
                _dunya.SetTime(new Unity.Core.TimeData(_dunya.Time.ElapsedTime + dt, dt));
                grup.Update();
            }
        }

        private Entity YankiKulesiOlustur(float aralik, float azamiYaricap, float hiz)
        {
            Entity kule = _em.CreateEntity(
                typeof(EchoPulseConfig), typeof(EchoPulseState), typeof(LocalTransform));
            _em.SetComponentData(kule, LocalTransform.FromPosition(float3.zero));
            _em.SetComponentData(kule, new EchoPulseConfig
            {
                PulseInterval = aralik,
                MaxRadius = azamiYaricap,
                ExpandSpeed = hiz,
                SlowFactor = 0.4f,
                SlowDuration = 2.5f,
                RevealDuration = 4f,
            });
            _em.SetComponentData(kule, new EchoPulseState { Cooldown = 0f });
            return kule;
        }

        private Entity DusmanOlustur(float3 konum, bool gizli = false)
        {
            Entity dusman = _em.CreateEntity(
                typeof(EnemyTag), typeof(LocalTransform), typeof(Health), typeof(IncomingDamage));
            _em.SetComponentData(dusman, LocalTransform.FromPosition(konum));
            _em.SetComponentData(dusman, new Health { Current = 100f, Max = 100f });

            if (gizli)
            {
                _em.AddComponent<HiddenTag>(dusman);
                _em.SetComponentEnabled<HiddenTag>(dusman, true);
            }

            return dusman;
        }

        private int DalgaSayisi()
        {
            using var sorgu = _em.CreateEntityQuery(ComponentType.ReadOnly<EchoPulse>());
            return sorgu.CalculateEntityCount();
        }

        [Test]
        public void Kule_PeriyodikOlarakDalgaCikarir()
        {
            // Aralık 1 sn, dalga hızı düşük ve azami yarıçap büyük → dalgalar üst üste yaşasın.
            YankiKulesiOlustur(aralik: 1f, azamiYaricap: 100f, hiz: 1f);

            Ilerlet(1, 0.1f);
            Assert.AreEqual(1, DalgaSayisi(), "İlk dalga hemen çıkmalıydı.");

            // 1 sn dolunca ikinci dalga.
            Ilerlet(11, 0.1f);
            Assert.AreEqual(2, DalgaSayisi(), "Aralık dolunca ikinci dalga çıkmalıydı.");
        }

        [Test]
        public void Dalga_AzamiYaricapaUlasincaSoner()
        {
            YankiKulesiOlustur(aralik: 1000f, azamiYaricap: 2f, hiz: 10f);

            Ilerlet(1, 0.1f);
            Assert.AreEqual(1, DalgaSayisi(), "Dalga oluşmalıydı.");

            // 10 m/s × 0.1 sn = 1 m/kare → 2 karede 2 m'ye ulaşır.
            Ilerlet(3, 0.1f);
            Assert.AreEqual(0, DalgaSayisi(), "Azami yarıçapa ulaşan dalga sönmeliydi.");
        }

        [Test]
        public void OnKenariDegenDusmanYavaslar()
        {
            YankiKulesiOlustur(aralik: 1000f, azamiYaricap: 20f, hiz: 10f);
            Entity dusman = DusmanOlustur(new float3(5f, 0f, 0f));

            Assert.IsFalse(_em.HasComponent<Slowed>(dusman), "Başlangıçta yavaşlatma olmamalı.");

            // 10 m/s → 5 m'ye ~0.5 sn'de varır.
            Ilerlet(8, 0.1f);

            Assert.IsTrue(_em.HasComponent<Slowed>(dusman), "Dalganın ön kenarı düşmanı yavaşlatmalıydı.");
            Assert.AreEqual(0.4f, _em.GetComponentData<Slowed>(dusman).Factor, 0.001f);
        }

        [Test]
        public void MenzilDisindakiDusmanEtkilenmez()
        {
            // Azami yarıçap 5, düşman 30 m ötede — dalga oraya hiç varamaz.
            YankiKulesiOlustur(aralik: 1000f, azamiYaricap: 5f, hiz: 10f);
            Entity dusman = DusmanOlustur(new float3(30f, 0f, 0f));

            Ilerlet(20, 0.1f);

            Assert.IsFalse(_em.HasComponent<Slowed>(dusman), "Dalganın ulaşamadığı düşman yavaşlamamalı.");
        }

        [Test]
        public void Dalga_HasarVermez()
        {
            // Yankı Kulesi SUP tipi. Bu davranış Mimari'nin ilk taslağında yanlış
            // yazılmıştı — test regresyonu engelliyor.
            YankiKulesiOlustur(aralik: 0.2f, azamiYaricap: 20f, hiz: 10f);
            Entity dusman = DusmanOlustur(new float3(3f, 0f, 0f));

            Ilerlet(40, 0.1f);

            Assert.IsTrue(_em.HasComponent<Slowed>(dusman), "Etki uygulanmış olmalı (test anlamlı olsun).");
            Assert.AreEqual(100f, _em.GetComponentData<Health>(dusman).Current, 0.001f,
                "Yankı Kulesi HASAR VERMEMELİ.");
            Assert.IsFalse(_em.HasComponent<DeadTag>(dusman));
        }

        [Test]
        public void GizliDusmanAcigaCikarilir()
        {
            YankiKulesiOlustur(aralik: 1000f, azamiYaricap: 20f, hiz: 10f);
            Entity dusman = DusmanOlustur(new float3(5f, 0f, 0f), gizli: true);

            Assert.IsTrue(_em.IsComponentEnabled<HiddenTag>(dusman), "Başlangıçta gizli olmalı.");

            Ilerlet(8, 0.1f);

            Assert.IsFalse(_em.IsComponentEnabled<HiddenTag>(dusman),
                "Dalga gizli düşmanı açığa çıkarmalıydı.");
            Assert.IsTrue(_em.HasComponent<RevealTimer>(dusman));
        }

        [Test]
        public void AcigaCikmaSuresiBitinceDusmanTekrarGizlenir()
        {
            YankiKulesiOlustur(aralik: 1000f, azamiYaricap: 20f, hiz: 10f);
            Entity dusman = DusmanOlustur(new float3(5f, 0f, 0f), gizli: true);

            Ilerlet(8, 0.1f);
            Assert.IsFalse(_em.IsComponentEnabled<HiddenTag>(dusman));

            // Açığa çıkma süresi 4 sn.
            Ilerlet(50, 0.1f);

            Assert.IsTrue(_em.IsComponentEnabled<HiddenTag>(dusman),
                "Süre bitince düşman tekrar gizlenmeliydi.");
            Assert.IsFalse(_em.HasComponent<RevealTimer>(dusman));
        }

        [Test]
        public void GizliDusmanHedeflenmez_AcikOlanHedeflenir()
        {
            YankiKulesiOlustur(aralik: 1000f, azamiYaricap: 20f, hiz: 10f);
            Entity dusman = DusmanOlustur(new float3(5f, 0f, 0f), gizli: true);

            // Menzilinde bu düşman olan bir hedefleyici (okçu birimi gibi).
            Entity okcu = _em.CreateEntity(
                typeof(TowerRange), typeof(TowerTarget), typeof(LocalTransform));
            _em.SetComponentData(okcu, LocalTransform.FromPosition(float3.zero));
            _em.SetComponentData(okcu, new TowerRange { Value = 30f });

            // Dalga henüz düşmana varmadan: gizli olduğu için hedeflenemez.
            Ilerlet(1, 0.01f);
            Assert.AreEqual(Entity.Null, _em.GetComponentData<TowerTarget>(okcu).Value,
                "Gizli düşman hedeflenmemeliydi.");

            // Dalga varınca açığa çıkar ve hedeflenebilir olur.
            Ilerlet(10, 0.1f);
            Assert.AreEqual(dusman, _em.GetComponentData<TowerTarget>(okcu).Value,
                "Açığa çıkan düşman hedeflenebilir olmalıydı.");
        }

        [Test]
        public void DusmanDalgaBasinaYalnizcaBirKezEtkilenir()
        {
            // Ön kenar bandı mantığının kanıtı: dalga üzerinden geçtikten sonra
            // yavaşlatma TAZELENMEMELİ, süresi normal geri saymalı.
            YankiKulesiOlustur(aralik: 1000f, azamiYaricap: 20f, hiz: 10f);
            Entity dusman = DusmanOlustur(new float3(2f, 0f, 0f));

            Ilerlet(4, 0.1f);
            Assert.IsTrue(_em.HasComponent<Slowed>(dusman), "Etkilenmiş olmalı.");
            float ilkKalan = _em.GetComponentData<Slowed>(dusman).Remaining;

            Ilerlet(5, 0.1f);
            float sonrakiKalan = _em.GetComponentData<Slowed>(dusman).Remaining;

            Assert.Less(sonrakiKalan, ilkKalan,
                "Dalga geçtikten sonra yavaşlatma tazelenmemeli, geri saymalı.");
        }

        [Test]
        public void YavaslatmaSuresiBitinceKalkar()
        {
            Entity dusman = DusmanOlustur(new float3(5f, 0f, 0f));
            _em.AddComponentData(dusman, new Slowed { Factor = 0.4f, Remaining = 0.5f });

            Ilerlet(10, 0.1f);

            Assert.IsFalse(_em.HasComponent<Slowed>(dusman), "Süresi biten yavaşlatma kalkmalıydı.");
        }
    }
}
