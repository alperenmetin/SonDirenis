using NUnit.Framework;
using SonDirenis.Kale;
using SonDirenis.Kale.Systems;
using SonDirenis.Shared;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace SonDirenis.Tests.EditMode
{
    /// <summary>
    /// Alev Kulesi testleri. Ayırt edici davranış kaçma penceresi:
    /// <see cref="TelegrafSirasindaKacanDusmanHasarAlmaz"/> bu kulenin bütün tasarım fikri.
    /// </summary>
    public class FlameBurstTests
    {
        private World _dunya;
        private EntityManager _em;

        [SetUp]
        public void Kur()
        {
            _dunya = new World("AlevTestDunyasi");
            _em = _dunya.EntityManager;

            var grup = _dunya.GetOrCreateSystemManaged<SimulationSystemGroup>();
            // Hedefleme artık uzamsal ızgaraya dayanıyor; ızgara sistemi olmadan
            // hiçbir kule hedef bulamaz.
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<EnemySpatialGridSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<TowerTargetingSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<FlameBurstCastSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<FlameBurstDetonateSystem>());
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

        private Entity AlevKulesiOlustur(float menzil = 20f, float uyariSuresi = 0.8f,
                                         float patlamaYaricapi = 3.5f, float hasar = 45f,
                                         float buyuAraligi = 1000f)
        {
            Entity kule = _em.CreateEntity(
                typeof(FlameBurstConfig), typeof(FlameBurstState),
                typeof(TowerRange), typeof(TowerTarget), typeof(LocalTransform));

            _em.SetComponentData(kule, LocalTransform.FromPosition(float3.zero));
            _em.SetComponentData(kule, new TowerRange { Value = menzil });
            _em.SetComponentData(kule, new TowerTarget { Value = Entity.Null });
            _em.SetComponentData(kule, new FlameBurstConfig
            {
                CastInterval = buyuAraligi,
                TelegraphDuration = uyariSuresi,
                BurstRadius = patlamaYaricapi,
                Damage = hasar,
            });
            _em.SetComponentData(kule, new FlameBurstState { Cooldown = 0f });
            return kule;
        }

        private Entity DusmanOlustur(float3 konum, float can = 1000f)
        {
            Entity dusman = _em.CreateEntity(
                typeof(EnemyTag), typeof(LocalTransform), typeof(Health), typeof(IncomingDamage));
            _em.SetComponentData(dusman, LocalTransform.FromPosition(konum));
            _em.SetComponentData(dusman, new Health { Current = can, Max = can });
            return dusman;
        }

        private void Tasi(Entity dusman, float3 yeniKonum)
        {
            _em.SetComponentData(dusman, LocalTransform.FromPosition(yeniKonum));
        }

        private float AlinanHasar(Entity dusman)
        {
            var can = _em.GetComponentData<Health>(dusman);
            return can.Max - can.Current;
        }

        private int TelegrafSayisi()
        {
            using var sorgu = _em.CreateEntityQuery(ComponentType.ReadOnly<FlameTelegraph>());
            return sorgu.CalculateEntityCount();
        }

        [Test]
        public void HedefVarsaBolgeIsaretlenir()
        {
            AlevKulesiOlustur();
            DusmanOlustur(new float3(6f, 0f, 0f));

            Ilerlet(1, 0.1f);

            Assert.AreEqual(1, TelegrafSayisi(), "Hedef varken bölge işaretlenmeliydi.");
        }

        [Test]
        public void HedefYoksaBolgeIsaretlenmez()
        {
            AlevKulesiOlustur();

            Ilerlet(5, 0.1f);

            Assert.AreEqual(0, TelegrafSayisi(), "Hedefsiz büyü başlamamalı.");
        }

        [Test]
        public void TelegrafSirasindaHasarYok()
        {
            AlevKulesiOlustur(uyariSuresi: 1f);
            Entity dusman = DusmanOlustur(new float3(6f, 0f, 0f));

            // 0.5 sn — uyarı henüz bitmedi.
            Ilerlet(5, 0.1f);

            Assert.AreEqual(1, TelegrafSayisi(), "Telegraf hâlâ beklemeli.");
            Assert.AreEqual(0f, AlinanHasar(dusman), 0.001f,
                "Uyarı süresi boyunca hasar uygulanmamalı.");
        }

        [Test]
        public void PatlamaAnindaBolgedekilerHasarAlir()
        {
            AlevKulesiOlustur(uyariSuresi: 0.5f, patlamaYaricapi: 4f, hasar: 45f);

            Entity hedef = DusmanOlustur(new float3(6f, 0f, 0f));
            // Aynı bölgede duran ikinci düşman da vurulmalı (alan hasarı).
            Entity komsu = DusmanOlustur(new float3(8f, 0f, 0f));

            Ilerlet(10, 0.1f);

            Assert.AreEqual(45f, AlinanHasar(hedef), 0.001f);
            Assert.AreEqual(45f, AlinanHasar(komsu), 0.001f,
                "Patlama alan hasarı — bölgedeki herkes vurulmalı.");
        }

        [Test]
        public void TelegrafSirasindaKacanDusmanHasarAlmaz()
        {
            // Bu kulenin bütün tasarım fikri. Bölge büyü anında kilitleniyor,
            // hedefi takip etmiyor — kaçmak işe yaramalı.
            AlevKulesiOlustur(uyariSuresi: 1f, patlamaYaricapi: 3f);
            Entity kacan = DusmanOlustur(new float3(6f, 0f, 0f));

            Ilerlet(3, 0.1f);
            Assert.AreEqual(1, TelegrafSayisi(), "Telegraf beklemede olmalı.");

            // Patlamadan önce bölgeden uzaklaş.
            Tasi(kacan, new float3(40f, 0f, 0f));

            Ilerlet(15, 0.1f);

            Assert.AreEqual(0, TelegrafSayisi(), "Patlama gerçekleşmiş olmalı.");
            Assert.AreEqual(0f, AlinanHasar(kacan), 0.001f,
                "Bölgeden kaçan düşman hasar ALMAMALI.");
        }

        [Test]
        public void BolgeyeSonradanGirenDusmanHasarAlir()
        {
            // Kaçmanın tersi de doğru olmalı: bölge sabit, patlama anında kim varsa yanar.
            AlevKulesiOlustur(uyariSuresi: 1f, patlamaYaricapi: 3f, hasar: 45f);
            DusmanOlustur(new float3(6f, 0f, 0f));

            Entity geleceki = DusmanOlustur(new float3(50f, 0f, 0f));

            Ilerlet(3, 0.1f);
            Tasi(geleceki, new float3(6.5f, 0f, 0f));

            Ilerlet(15, 0.1f);

            Assert.AreEqual(45f, AlinanHasar(geleceki), 0.001f,
                "Patlama anında bölgede olan düşman hasar almalı.");
        }

        [Test]
        public void PatlamaYaricapiDisindakiDusmanHasarAlmaz()
        {
            AlevKulesiOlustur(uyariSuresi: 0.5f, patlamaYaricapi: 3f);

            DusmanOlustur(new float3(6f, 0f, 0f));
            Entity uzaktaki = DusmanOlustur(new float3(18f, 0f, 0f));

            Ilerlet(10, 0.1f);

            Assert.AreEqual(0f, AlinanHasar(uzaktaki), 0.001f,
                "Patlama yarıçapı dışındaki düşman etkilenmemeli.");
        }

        [Test]
        public void PatlamaTekSeferlik()
        {
            // Telegraf patlayınca yok olmalı, sürekli hasar kaynağına dönüşmemeli.
            AlevKulesiOlustur(uyariSuresi: 0.5f, patlamaYaricapi: 4f, hasar: 45f,
                              buyuAraligi: 1000f);
            Entity dusman = DusmanOlustur(new float3(6f, 0f, 0f));

            Ilerlet(30, 0.1f);

            Assert.AreEqual(0, TelegrafSayisi(), "Telegraf patlamadan sonra yok olmalı.");
            Assert.AreEqual(45f, AlinanHasar(dusman), 0.001f,
                "Hasar tam bir kez uygulanmalı.");
        }
    }
}
