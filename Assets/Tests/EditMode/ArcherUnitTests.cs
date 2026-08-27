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
    /// Okçu alt sisteminin mantık testleri: hedefleme → ateş → ok uçuşu → hasar zinciri.
    /// Ana Kule okçuları ve Gerilim Okçuları aynı kodu kullandığı için ikisi de buradan
    /// doğrulanıyor (Docs/Mimari.md → "Kule Tipi Mimarisi").
    /// </summary>
    public class ArcherUnitTests
    {
        private World _dunya;
        private EntityManager _em;

        [SetUp]
        public void Kur()
        {
            _dunya = new World("OkcuTestDunyasi");
            _em = _dunya.EntityManager;

            var grup = _dunya.GetOrCreateSystemManaged<SimulationSystemGroup>();
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<ArcherTowerSpawnSystem>());
            // Hedefleme artık uzamsal ızgaraya dayanıyor; ızgara sistemi olmadan
            // hiçbir kule hedef bulamaz.
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<EnemySpatialGridSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<TowerTargetingSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<ArcherUnitFireSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<ArrowFlightSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<DamageResolveSystem>());
            grup.SortSystems();
        }

        [TearDown]
        public void Yikim()
        {
            _dunya.Dispose();
        }

        /// <summary>Sabit adımla ilerlet — testler kare hızından bağımsız olsun.</summary>
        private void Ilerlet(int kare, float dt = 0.1f)
        {
            var grup = _dunya.GetExistingSystemManaged<SimulationSystemGroup>();
            for (int i = 0; i < kare; i++)
            {
                _dunya.SetTime(new Unity.Core.TimeData(_dunya.Time.ElapsedTime + dt, dt));
                grup.Update();
            }
        }

        private Entity OkPrefabiOlustur()
        {
            Entity prefab = _em.CreateEntity(
                typeof(Arrow), typeof(ArrowFlight), typeof(LocalTransform), typeof(Prefab));
            return prefab;
        }

        private Entity KuleOlustur(int birimSayisi, float menzil, float hasar,
                                   float atisAraligi, float3 konum, Entity okPrefabi)
        {
            Entity kule = _em.CreateEntity(typeof(ArcherTowerConfig), typeof(LocalTransform));
            _em.SetComponentData(kule, LocalTransform.FromPosition(konum));
            _em.SetComponentData(kule, new ArcherTowerConfig
            {
                UnitCount = birimSayisi,
                Range = menzil,
                Damage = hasar,
                FireInterval = atisAraligi,
                ArrowSpeed = 30f,
                ArrowLifetime = 4f,
                ArrowHitRadius = 0.5f,
                ArrowPrefab = okPrefabi,
                UnitRingRadius = 0f,
                MuzzleHeight = 0f,
            });
            return kule;
        }

        private Entity DusmanOlustur(float3 konum, float can)
        {
            Entity dusman = _em.CreateEntity(
                typeof(EnemyTag), typeof(LocalTransform), typeof(Health), typeof(IncomingDamage));
            _em.SetComponentData(dusman, LocalTransform.FromPosition(konum));
            _em.SetComponentData(dusman, new Health { Current = can, Max = can });
            return dusman;
        }

        private int Say<T>() where T : unmanaged, IComponentData
        {
            using var sorgu = _em.CreateEntityQuery(ComponentType.ReadOnly<T>());
            return sorgu.CalculateEntityCount();
        }

        [Test]
        public void AnaKule_UcBagimsizOkcuBirimiKurar()
        {
            KuleOlustur(3, 20f, 10f, 1f, float3.zero, OkPrefabiOlustur());

            Ilerlet(1);

            Assert.AreEqual(3, Say<ArcherUnit>(), "Ana Kule 3 bağımsız okçu birimi kurmalı.");
        }

        [Test]
        public void GerilimOkculari_AyniSistemiIkiBirimleKullanir()
        {
            // Aynı component + aynı sistem, sadece config farkı. Kule tipine göre kod
            // dallanması olmadığının kanıtı.
            KuleOlustur(2, 25f, 25f, 0.7f, float3.zero, OkPrefabiOlustur());

            Ilerlet(1);

            Assert.AreEqual(2, Say<ArcherUnit>(), "Gerilim Okçuları 2 birim kurmalı.");
        }

        [Test]
        public void BirimlerYalnizcaBirKezKurulur()
        {
            KuleOlustur(3, 20f, 10f, 1f, float3.zero, OkPrefabiOlustur());

            Ilerlet(5);

            Assert.AreEqual(3, Say<ArcherUnit>(), "Birimler her frame yeniden kurulmamalı.");
        }

        [Test]
        public void MenzildekiDusmanaKilitlenir()
        {
            KuleOlustur(1, 20f, 10f, 1f, float3.zero, OkPrefabiOlustur());
            Entity dusman = DusmanOlustur(new float3(5f, 0f, 0f), 100f);

            Ilerlet(2);

            using var sorgu = _em.CreateEntityQuery(ComponentType.ReadOnly<TowerTarget>());
            var hedefler = sorgu.ToComponentDataArray<TowerTarget>(Unity.Collections.Allocator.Temp);

            Assert.AreEqual(1, hedefler.Length);
            Assert.AreEqual(dusman, hedefler[0].Value, "Menzildeki düşmana kilitlenmeliydi.");
        }

        [Test]
        public void MenzilDisindakiDusmanaKilitlenmez()
        {
            KuleOlustur(1, 10f, 10f, 1f, float3.zero, OkPrefabiOlustur());
            DusmanOlustur(new float3(50f, 0f, 0f), 100f);

            Ilerlet(2);

            using var sorgu = _em.CreateEntityQuery(ComponentType.ReadOnly<TowerTarget>());
            var hedefler = sorgu.ToComponentDataArray<TowerTarget>(Unity.Collections.Allocator.Temp);

            Assert.AreEqual(1, hedefler.Length);
            Assert.AreEqual(Entity.Null, hedefler[0].Value, "Menzil dışına kilitlenmemeliydi.");
        }

        [Test]
        public void HedefVarsaOkUretir()
        {
            KuleOlustur(1, 20f, 10f, 1f, float3.zero, OkPrefabiOlustur());
            DusmanOlustur(new float3(5f, 0f, 0f), 1000f);

            // Kurulum + hedefleme + ilk atış için birkaç kare yeterli.
            Ilerlet(3, 0.01f);

            Assert.Greater(Say<Arrow>(), 0, "Geçerli hedefi olan okçu ok üretmeliydi.");
        }

        [Test]
        public void HedefYoksaOkUretmez()
        {
            KuleOlustur(1, 20f, 10f, 1f, float3.zero, OkPrefabiOlustur());

            Ilerlet(5, 0.01f);

            Assert.AreEqual(0, Say<Arrow>(), "Hedef yokken ok üretilmemeli.");
        }

        [Test]
        public void OkDusmanaIsabetEdinceCanAzalir()
        {
            KuleOlustur(1, 20f, 10f, 1f, float3.zero, OkPrefabiOlustur());
            Entity dusman = DusmanOlustur(new float3(5f, 0f, 0f), 100f);

            // 30 m/s ok, 5 m mesafe → ~0.17 sn. Bolca kare ver.
            Ilerlet(30, 0.02f);

            float can = _em.GetComponentData<Health>(dusman).Current;
            Assert.Less(can, 100f, "Ok isabet edince düşmanın canı azalmalıydı.");
        }

        [Test]
        public void HeroKuleHasarinaBagisik()
        {
            // Docs/Mimari.md → "Mod Mimarisi": kule kaynaklı hasar Hero'ya işlemez.
            Entity hero = _em.CreateEntity(
                typeof(Health), typeof(IncomingDamage), typeof(ImmuneToTowerDamage));
            _em.SetComponentData(hero, new Health { Current = 100f, Max = 100f });

            var buffer = _em.GetBuffer<IncomingDamage>(hero);
            buffer.Add(new IncomingDamage { Amount = 40f, Origin = Entity.Null, Kind = DamageSource.Tower });
            buffer.Add(new IncomingDamage { Amount = 15f, Origin = Entity.Null, Kind = DamageSource.Hero });

            Ilerlet(1);

            float can = _em.GetComponentData<Health>(hero).Current;
            Assert.AreEqual(85f, can, 0.001f,
                "Sadece kule kaynaklı olmayan 15 hasar işlemeliydi.");
        }

        [Test]
        public void CaniBitenDusmanOluIsaretlenir()
        {
            Entity dusman = DusmanOlustur(new float3(5f, 0f, 0f), 10f);

            var buffer = _em.GetBuffer<IncomingDamage>(dusman);
            buffer.Add(new IncomingDamage { Amount = 25f, Origin = Entity.Null, Kind = DamageSource.Tower });

            Ilerlet(1);

            Assert.AreEqual(0f, _em.GetComponentData<Health>(dusman).Current, 0.001f,
                "Can sıfırın altına inmemeli.");
            Assert.IsTrue(_em.HasComponent<DeadTag>(dusman), "Ölü etiketi eklenmeliydi.");
        }
    }
}
