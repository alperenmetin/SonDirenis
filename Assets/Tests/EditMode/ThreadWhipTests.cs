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
    /// İplik Kırbacı testleri. Ayırt edici davranış çoklu vuruş:
    /// <see cref="Kirbac_HatUzerindekiTumDusmanlariVurur"/> bu kulenin bütün karakteri.
    /// </summary>
    public class ThreadWhipTests
    {
        private World _dunya;
        private EntityManager _em;

        [SetUp]
        public void Kur()
        {
            _dunya = new World("KirbacTestDunyasi");
            _em = _dunya.EntityManager;

            var grup = _dunya.GetOrCreateSystemManaged<SimulationSystemGroup>();
            // Hedefleme artık uzamsal ızgaraya dayanıyor; ızgara sistemi olmadan
            // hiçbir kule hedef bulamaz.
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<EnemySpatialGridSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<TowerTargetingSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<ThreadWhipLashSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<ThreadWhipSweepSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<DamageResolveSystem>());
            grup.SortSystems();
        }

        [TearDown]
        public void Yikim()
        {
            _dunya.Dispose();
        }

        private void Ilerlet(int kare, float dt = 0.05f)
        {
            var grup = _dunya.GetExistingSystemManaged<SimulationSystemGroup>();
            for (int i = 0; i < kare; i++)
            {
                _dunya.SetTime(new Unity.Core.TimeData(_dunya.Time.ElapsedTime + dt, dt));
                grup.Update();
            }
        }

        private Entity KirbacKulesiOlustur(float menzil = 20f, float azamiBoy = 20f,
                                           float hasar = 18f, float savurusAraligi = 1000f)
        {
            Entity kule = _em.CreateEntity(
                typeof(ThreadWhipConfig), typeof(ThreadWhipState),
                typeof(TowerRange), typeof(TowerTarget), typeof(LocalTransform));

            _em.SetComponentData(kule, LocalTransform.FromPosition(float3.zero));
            _em.SetComponentData(kule, new TowerRange { Value = menzil });
            _em.SetComponentData(kule, new TowerTarget { Value = Entity.Null });
            _em.SetComponentData(kule, new ThreadWhipConfig
            {
                LashInterval = savurusAraligi,
                MaxLength = azamiBoy,
                ExtendSpeed = 40f,
                RetractSpeed = 25f,
                Damage = hasar,
                HitRadius = 0.6f,
            });
            _em.SetComponentData(kule, new ThreadWhipState { Cooldown = 0f });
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

        private float AlinanHasar(Entity dusman)
        {
            var can = _em.GetComponentData<Health>(dusman);
            return can.Max - can.Current;
        }

        private int KirbacSayisi()
        {
            using var sorgu = _em.CreateEntityQuery(ComponentType.ReadOnly<ThreadWhip>());
            return sorgu.CalculateEntityCount();
        }

        [Test]
        public void HedefVarsaKirbacSavrulur()
        {
            KirbacKulesiOlustur();
            DusmanOlustur(new float3(5f, 0f, 0f));

            Ilerlet(1);

            Assert.AreEqual(1, KirbacSayisi(), "Hedef varken kırbaç savrulmalıydı.");
        }

        [Test]
        public void HedefYoksaKirbacSavrulmaz()
        {
            KirbacKulesiOlustur();

            Ilerlet(5);

            Assert.AreEqual(0, KirbacSayisi(),
                "Hedefsiz kırbaç savrulmamalı — uzayan hattın yönü tanımsız olurdu.");
        }

        [Test]
        public void Kirbac_HatUzerindekiTumDusmanlariVurur()
        {
            // Bu kulenin bütün karakteri: tek hedef değil, hat boyunca HERKES.
            KirbacKulesiOlustur(menzil: 20f, azamiBoy: 20f, hasar: 18f);

            Entity yakin = DusmanOlustur(new float3(3f, 0f, 0f));
            Entity orta = DusmanOlustur(new float3(8f, 0f, 0f));
            Entity uzak = DusmanOlustur(new float3(15f, 0f, 0f));

            // Uzayıp geri çekilmesi için bolca kare.
            Ilerlet(40);

            Assert.Greater(AlinanHasar(yakin), 0f, "Hattaki yakın düşman vurulmalıydı.");
            Assert.Greater(AlinanHasar(orta), 0f, "Hattaki orta düşman vurulmalıydı.");
            Assert.Greater(AlinanHasar(uzak), 0f, "Hattaki uzak düşman vurulmalıydı.");
        }

        [Test]
        public void HattinDisindakiDusmanVurulmaz()
        {
            KirbacKulesiOlustur(menzil: 20f, azamiBoy: 20f);

            // Hedef +X ekseninde; yön savuruş anında kilitleniyor.
            DusmanOlustur(new float3(10f, 0f, 0f));

            // Bu düşman hattın epeyce yanında (Z ekseninde 6 m sapma).
            Entity yandaki = DusmanOlustur(new float3(10f, 0f, 6f));

            Ilerlet(40);

            Assert.AreEqual(0f, AlinanHasar(yandaki), 0.001f,
                "Hattın dışındaki düşman vurulmamalı — ıskalama mümkün olmalı.");
        }

        [Test]
        public void AzamiBoyunOtesindekiDusmanVurulmaz()
        {
            // Menzil (hedef seçimi) geniş, fiziksel boy dar: kırbaç oraya erişemez.
            KirbacKulesiOlustur(menzil: 30f, azamiBoy: 5f);

            DusmanOlustur(new float3(2f, 0f, 0f));
            Entity erisilemez = DusmanOlustur(new float3(25f, 0f, 0f));

            Ilerlet(40);

            Assert.AreEqual(0f, AlinanHasar(erisilemez), 0.001f,
                "Kırbacın boyu yetmeyen düşman vurulmamalı.");
        }

        [Test]
        public void DusmanSavurusBasinaYalnizcaBirKezVurulur()
        {
            // Kırbaç birçok frame yaşıyor; kayıt tutulmasa hat üzerindeki düşman her
            // frame yeniden hasar alırdı.
            KirbacKulesiOlustur(menzil: 20f, azamiBoy: 20f, hasar: 18f,
                                savurusAraligi: 1000f);
            Entity dusman = DusmanOlustur(new float3(5f, 0f, 0f));

            Ilerlet(40);

            Assert.AreEqual(18f, AlinanHasar(dusman), 0.001f,
                "Savuruş başına tam bir kez hasar almalıydı.");
        }

        [Test]
        public void KirbacGeriCekilinceYokOlur()
        {
            KirbacKulesiOlustur(menzil: 20f, azamiBoy: 4f);
            DusmanOlustur(new float3(3f, 0f, 0f));

            Ilerlet(1);
            Assert.AreEqual(1, KirbacSayisi(), "Kırbaç oluşmalıydı.");

            // 4 m uzama (40 m/s) + 4 m geri çekilme (25 m/s) ≈ 0.26 sn.
            Ilerlet(20);

            Assert.AreEqual(0, KirbacSayisi(), "Tamamen geri çekilen kırbaç yok olmalıydı.");
        }

        [Test]
        public void GizliDusmanVurulmaz()
        {
            KirbacKulesiOlustur(menzil: 20f, azamiBoy: 20f);

            // Hedeflenebilir bir düşman ki savuruş tetiklensin.
            DusmanOlustur(new float3(10f, 0f, 0f));

            Entity gizli = DusmanOlustur(new float3(5f, 0f, 0f));
            _em.AddComponent<HiddenTag>(gizli);
            _em.SetComponentEnabled<HiddenTag>(gizli, true);

            Ilerlet(40);

            Assert.AreEqual(0f, AlinanHasar(gizli), 0.001f,
                "Gizli düşman kırbaçtan da etkilenmemeli (hedefleme ile tutarlı).");
        }
    }
}
