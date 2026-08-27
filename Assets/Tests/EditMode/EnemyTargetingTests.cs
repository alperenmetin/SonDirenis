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
    /// Mod bağlantısı testleri: düşman hedef önceliği (Ana Kule ⟷ Hero) ve dost ateşine
    /// bağışıklık.
    ///
    /// Docs/Mimari.md'nin "mod ayrı bir SystemGroup değil, bir bayrak" kararının
    /// doğrulaması — Hero sahaya inip çıkarken hiçbir sistem açılıp kapanmıyor, sadece
    /// hedef değişiyor.
    /// </summary>
    public class EnemyTargetingTests
    {
        private World _dunya;
        private EntityManager _em;

        [SetUp]
        public void Kur()
        {
            _dunya = new World("HedefTestDunyasi");
            _em = _dunya.EntityManager;

            var grup = _dunya.GetOrCreateSystemManaged<SimulationSystemGroup>();
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<EnemyTargetingSystem>());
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

        private void Ilerlet(int kare, float dt = 0.05f)
        {
            var grup = _dunya.GetExistingSystemManaged<SimulationSystemGroup>();
            for (int i = 0; i < kare; i++)
            {
                _dunya.SetTime(new Unity.Core.TimeData(_dunya.Time.ElapsedTime + dt, dt));
                grup.Update();
            }
        }

        private Entity AnaKuleOlustur(float3 konum)
        {
            Entity kule = _em.CreateEntity(
                typeof(MainTowerTag), typeof(LocalTransform), typeof(Health), typeof(IncomingDamage));
            _em.SetComponentData(kule, LocalTransform.FromPosition(konum));
            _em.SetComponentData(kule, new Health { Current = 1000f, Max = 1000f });
            return kule;
        }

        private Entity HeroOlustur(float3 konum, bool sahada)
        {
            Entity hero = _em.CreateEntity(
                typeof(HeroTag), typeof(HeroDeployedTag), typeof(LocalTransform),
                typeof(Health), typeof(IncomingDamage), typeof(ImmuneToTowerDamage));
            _em.SetComponentData(hero, LocalTransform.FromPosition(konum));
            _em.SetComponentData(hero, new Health { Current = 200f, Max = 200f });
            _em.SetComponentEnabled<HeroDeployedTag>(hero, sahada);
            return hero;
        }

        private Entity DusmanOlustur(float3 konum, float heroOncelikMenzili = 12f)
        {
            Entity dusman = _em.CreateEntity(
                typeof(EnemyTag), typeof(LocalTransform), typeof(Health),
                typeof(IncomingDamage), typeof(EnemyTarget), typeof(EnemyAggroConfig));
            _em.SetComponentData(dusman, LocalTransform.FromPosition(konum));
            _em.SetComponentData(dusman, new Health { Current = 40f, Max = 40f });
            _em.SetComponentData(dusman, new EnemyAggroConfig
            {
                HeroPriorityRange = heroOncelikMenzili,
            });
            return dusman;
        }

        private Entity Hedef(Entity dusman)
        {
            return _em.GetComponentData<EnemyTarget>(dusman).Value;
        }

        [Test]
        public void HeroSahadaDegilse_AnaKuleHedeflenir()
        {
            Entity anaKule = AnaKuleOlustur(float3.zero);
            HeroOlustur(new float3(1f, 0f, 0f), sahada: false);
            Entity dusman = DusmanOlustur(new float3(2f, 0f, 0f));

            Ilerlet(1);

            Assert.AreEqual(anaKule, Hedef(dusman),
                "Hero sahada değilken hedef Ana Kule olmalı (Hero hemen yanında olsa bile).");
        }

        [Test]
        public void HeroSahadaVeYakinsa_HeroHedeflenir()
        {
            AnaKuleOlustur(float3.zero);
            Entity hero = HeroOlustur(new float3(20f, 0f, 0f), sahada: true);
            Entity dusman = DusmanOlustur(new float3(25f, 0f, 0f), heroOncelikMenzili: 12f);

            Ilerlet(1);

            Assert.AreEqual(hero, Hedef(dusman), "Yakındaki sahadaki Hero hedeflenmeli.");
        }

        [Test]
        public void HeroSahadaAmaUzaksa_AnaKuleHedeflenir()
        {
            // Temel Gerilim'in mekanik karşılığı: Hero uzaktan durup dikkat çekemiyor,
            // düşmanların arasına inmek zorunda.
            Entity anaKule = AnaKuleOlustur(float3.zero);
            HeroOlustur(new float3(100f, 0f, 0f), sahada: true);
            Entity dusman = DusmanOlustur(new float3(5f, 0f, 0f), heroOncelikMenzili: 12f);

            Ilerlet(1);

            Assert.AreEqual(anaKule, Hedef(dusman),
                "Öncelik menzilinin dışındaki Hero hedeflenmemeli.");
        }

        [Test]
        public void HeroGeriCagrilinca_HedefAnaKuleyeDoner()
        {
            Entity anaKule = AnaKuleOlustur(float3.zero);
            Entity hero = HeroOlustur(new float3(5f, 0f, 0f), sahada: true);
            Entity dusman = DusmanOlustur(new float3(6f, 0f, 0f));

            Ilerlet(1);
            Assert.AreEqual(hero, Hedef(dusman));

            // Geri çağırma = entity'yi yok etmek değil, bayrağı kapatmak.
            _em.SetComponentEnabled<HeroDeployedTag>(hero, false);
            Ilerlet(1);

            Assert.AreEqual(anaKule, Hedef(dusman),
                "Hero geri çağrılınca hedef Ana Kule'ye dönmeli.");
        }

        [Test]
        public void OlenHeroHedeflenmez()
        {
            Entity anaKule = AnaKuleOlustur(float3.zero);
            Entity hero = HeroOlustur(new float3(5f, 0f, 0f), sahada: true);
            Entity dusman = DusmanOlustur(new float3(6f, 0f, 0f));

            Ilerlet(1);
            Assert.AreEqual(hero, Hedef(dusman));

            _em.AddComponent<DeadTag>(hero);
            Ilerlet(1);

            Assert.AreEqual(anaKule, Hedef(dusman));
        }

        [Test]
        public void YerlestirilebilirKuleAslaHedeflenmez()
        {
            // Docs/Mekanikler.md → Kolidor Modeli: düşmanlar yan kulelerin yanından
            // geçip gider. Okçu kulesi düşmana Ana Kule'den çok daha yakın olsa bile.
            Entity anaKule = AnaKuleOlustur(new float3(0f, 0f, 0f));

            Entity okcuKulesi = _em.CreateEntity(
                typeof(ArcherTowerConfig), typeof(LocalTransform));
            _em.SetComponentData(okcuKulesi, LocalTransform.FromPosition(new float3(30f, 0f, 0f)));
            _em.SetComponentData(okcuKulesi, new ArcherTowerConfig
            {
                UnitCount = 1,
                Range = 20f,
                Damage = 10f,
                FireInterval = 1f,
                ArrowSpeed = 30f,
                ArrowLifetime = 4f,
                ArrowHitRadius = 0.5f,
                ArrowPrefab = Entity.Null,
                UnitRingRadius = 0f,
                MuzzleHeight = 0f,
            });

            Entity dusman = DusmanOlustur(new float3(31f, 0f, 0f));

            Ilerlet(1);

            Assert.AreEqual(anaKule, Hedef(dusman),
                "Yerleştirilebilir kule hedef adayı bile olmamalı.");

            Assert.AreEqual(0, _em.CreateEntityQuery(ComponentType.ReadOnly<Arrow>())
                                  .CalculateEntityCount(),
                "Ok prefab'ı atanmamış kule sessizce ateş etmemeli, istisna atmamalı.");
        }

        [Test]
        public void KuleOkuHeroyaZararVermez()
        {
            // Dost ateşi bağışıklığının uçtan uca doğrulaması: gerçek bir okçu kulesi,
            // gerçek bir ok, Hero tam hattın üzerinde.
            AnaKuleOlustur(new float3(-50f, 0f, 0f));

            Entity okPrefabi = _em.CreateEntity(
                typeof(Arrow), typeof(ArrowFlight), typeof(LocalTransform), typeof(Prefab));

            Entity okcuKulesi = _em.CreateEntity(
                typeof(ArcherTowerConfig), typeof(LocalTransform));
            _em.SetComponentData(okcuKulesi, LocalTransform.FromPosition(float3.zero));
            _em.SetComponentData(okcuKulesi, new ArcherTowerConfig
            {
                UnitCount = 1,
                Range = 30f,
                Damage = 10f,
                FireInterval = 0.2f,
                ArrowSpeed = 30f,
                ArrowLifetime = 4f,
                ArrowHitRadius = 1.5f,
                ArrowPrefab = okPrefabi,
                UnitRingRadius = 0f,
                MuzzleHeight = 0f,
            });

            // Hero, kule ile düşman arasında — okların tam üzerinden geçeceği yerde.
            Entity hero = HeroOlustur(new float3(5f, 0f, 0f), sahada: true);
            DusmanOlustur(new float3(15f, 0f, 0f), heroOncelikMenzili: 0f);

            Ilerlet(60, 0.05f);

            Assert.AreEqual(200f, _em.GetComponentData<Health>(hero).Current, 0.001f,
                "Kendi kulesinin okları Hero'ya zarar vermemeli.");
        }
    }
}
