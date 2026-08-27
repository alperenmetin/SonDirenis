using NUnit.Framework;
using SonDirenis.Core;
using SonDirenis.Hero;
using SonDirenis.Hero.Systems;
using SonDirenis.Kale;
using SonDirenis.Kale.Systems;
using SonDirenis.Shared;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace SonDirenis.Tests.EditMode
{
    /// <summary>
    /// Skill ağaçları: düğüm açma kuralları, iki puan hattının ayrılığı, etkilerin
    /// gerçekten oyuna işlemesi ve run'lar arası kalıcılık.
    /// </summary>
    public class SkillTreeTests
    {
        private World _dunya;
        private EntityManager _em;
        private Entity _agac;
        private InMemoryMetaSaveStore _depo;
        private IMetaSaveStore _oncekiDepo;

        // Test ağacı: hero tarafı 1-2-3, kule tarafı 10-11-12.
        private const int HeroHasar = 1;
        private const int HeroHasar2 = 2;      // önkoşulu HeroHasar
        private const int HeroHiz = 3;
        private const int KuleHasar = 10;
        private const int KuleMenzil = 11;
        private const int OkcuBirimi = 12;

        [SetUp]
        public void Kur()
        {
            _depo = new InMemoryMetaSaveStore();
            _oncekiDepo = MetaSave.Store;
            MetaSave.Store = _depo;

            _dunya = new World("SkillTestDunyasi");
            _em = _dunya.EntityManager;

            var baslangic = _dunya.GetOrCreateSystemManaged<InitializationSystemGroup>();
            baslangic.AddSystemToUpdateList(
                _dunya.GetOrCreateSystemManaged<MetaPersistenceSystem>());
            baslangic.SortSystems();

            AgacOlustur();

            var grup = _dunya.GetOrCreateSystemManaged<SimulationSystemGroup>();
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<SkillPurchaseSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<SkillModifierAggregateSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<ArcherTowerSpawnSystem>());
            // Hedefleme artık uzamsal ızgaraya dayanıyor; ızgara sistemi olmadan
            // hiçbir kule hedef bulamaz.
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<EnemySpatialGridSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<TowerTargetingSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<HeroMovementSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<HeroComboSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<DamageResolveSystem>());
            grup.SortSystems();
        }

        [TearDown]
        public void Yikim()
        {
            _dunya.Dispose();
            MetaSave.Store = _oncekiDepo;
        }

        private void AgacOlustur()
        {
            _agac = _em.CreateEntity(
                typeof(SkillTreeTag), typeof(SkillNodeDefinition), typeof(SkillPurchaseRequest));

            var tanimlar = _em.GetBuffer<SkillNodeDefinition>(_agac);

            tanimlar.Add(new SkillNodeDefinition
            {
                Id = HeroHasar, PrerequisiteId = 0, Tree = SkillTree.Hero,
                Effect = SkillEffect.HeroDamage, Value = 0.5f, Cost = 2,
            });
            tanimlar.Add(new SkillNodeDefinition
            {
                Id = HeroHasar2, PrerequisiteId = HeroHasar, Tree = SkillTree.Hero,
                Effect = SkillEffect.HeroDamage, Value = 0.5f, Cost = 3,
            });
            tanimlar.Add(new SkillNodeDefinition
            {
                Id = HeroHiz, PrerequisiteId = 0, Tree = SkillTree.Hero,
                Effect = SkillEffect.HeroMoveSpeed, Value = 0.5f, Cost = 2,
            });
            tanimlar.Add(new SkillNodeDefinition
            {
                Id = KuleHasar, PrerequisiteId = 0, Tree = SkillTree.Tower,
                Effect = SkillEffect.TowerDamage, Value = 1f, Cost = 2,
            });
            tanimlar.Add(new SkillNodeDefinition
            {
                Id = KuleMenzil, PrerequisiteId = 0, Tree = SkillTree.Tower,
                Effect = SkillEffect.TowerRange, Value = 1f, Cost = 2,
            });
            tanimlar.Add(new SkillNodeDefinition
            {
                Id = OkcuBirimi, PrerequisiteId = 0, Tree = SkillTree.Tower,
                Effect = SkillEffect.ArcherUnitCount, Value = 2f, Cost = 2,
            });
        }

        private void Ilerlet(int kare, float dt = 0.05f)
        {
            var baslangic = _dunya.GetExistingSystemManaged<InitializationSystemGroup>();
            var grup = _dunya.GetExistingSystemManaged<SimulationSystemGroup>();

            for (int i = 0; i < kare; i++)
            {
                _dunya.SetTime(new Unity.Core.TimeData(_dunya.Time.ElapsedTime + dt, dt));
                baslangic.Update();
                grup.Update();
            }
        }

        private Entity MetaEntity()
        {
            using var sorgu = _em.CreateEntityQuery(ComponentType.ReadOnly<MetaProgress>());
            return sorgu.GetSingletonEntity();
        }

        private void PuanVer(int hero, int kule)
        {
            Entity meta = MetaEntity();
            _em.SetComponentData(meta, new MetaProgress
            {
                HeroSkillPoints = hero,
                TowerSkillPoints = kule,
            });
        }

        private MetaProgress Meta()
        {
            return _em.GetComponentData<MetaProgress>(MetaEntity());
        }

        private void Ac(int nodeId)
        {
            _em.GetBuffer<SkillPurchaseRequest>(_agac).Add(
                new SkillPurchaseRequest { NodeId = nodeId });
        }

        private bool Acik(int nodeId)
        {
            var acilanlar = _em.GetBuffer<UnlockedSkillNode>(MetaEntity());
            for (int i = 0; i < acilanlar.Length; i++)
            {
                if (acilanlar[i].NodeId == nodeId)
                {
                    return true;
                }
            }

            return false;
        }

        private SkillModifiers Mod()
        {
            using var sorgu = _em.CreateEntityQuery(ComponentType.ReadOnly<SkillModifiers>());
            return sorgu.GetSingleton<SkillModifiers>();
        }

        // --- Açma kuralları ---

        [Test]
        public void YeterliPuanlaDugumAcilir()
        {
            Ilerlet(1);
            PuanVer(hero: 5, kule: 0);

            Ac(HeroHasar);
            Ilerlet(1);

            Assert.IsTrue(Acik(HeroHasar), "Düğüm açılmalıydı.");
            Assert.AreEqual(3, Meta().HeroSkillPoints, "Puan düşülmeliydi (5 - 2).");
        }

        [Test]
        public void PuanYetmezseAcilmaz()
        {
            Ilerlet(1);
            PuanVer(hero: 1, kule: 0);

            Ac(HeroHasar);
            Ilerlet(1);

            Assert.IsFalse(Acik(HeroHasar));
            Assert.AreEqual(1, Meta().HeroSkillPoints, "Puan harcanmamalı.");
        }

        [Test]
        public void OnkosulAcikDegilseAcilmaz()
        {
            Ilerlet(1);
            PuanVer(hero: 20, kule: 0);

            Ac(HeroHasar2);
            Ilerlet(1);

            Assert.IsFalse(Acik(HeroHasar2), "Önkoşulu açılmamış düğüm alınamamalı.");
            Assert.AreEqual(20, Meta().HeroSkillPoints);
        }

        [Test]
        public void OnkosulAcilincaZincirDevamEder()
        {
            Ilerlet(1);
            PuanVer(hero: 20, kule: 0);

            Ac(HeroHasar);
            Ilerlet(1);
            Ac(HeroHasar2);
            Ilerlet(1);

            Assert.IsTrue(Acik(HeroHasar2), "Önkoşul açıldıktan sonra alınabilmeli.");
            Assert.AreEqual(15, Meta().HeroSkillPoints, "20 - 2 - 3.");
        }

        [Test]
        public void AyniDugumIkiKezAlinamaz()
        {
            Ilerlet(1);
            PuanVer(hero: 20, kule: 0);

            Ac(HeroHasar);
            Ilerlet(1);
            Ac(HeroHasar);
            Ilerlet(1);

            Assert.AreEqual(18, Meta().HeroSkillPoints, "İkinci alım puan harcamamalı.");
        }

        [Test]
        public void HeroPuaniKuleAgacindaHarcanamaz()
        {
            // İki ayrı ilerleme hattı olmasının bütün anlamı bu — puanlar
            // birbirine dönüştürülemez.
            Ilerlet(1);
            PuanVer(hero: 20, kule: 0);

            Ac(KuleHasar);
            Ilerlet(1);

            Assert.IsFalse(Acik(KuleHasar), "Hero puanıyla kule düğümü alınamamalı.");
            Assert.AreEqual(20, Meta().HeroSkillPoints);
        }

        [Test]
        public void KulePuaniHeroAgacindaHarcanamaz()
        {
            Ilerlet(1);
            PuanVer(hero: 0, kule: 20);

            Ac(HeroHasar);
            Ilerlet(1);

            Assert.IsFalse(Acik(HeroHasar));
            Assert.AreEqual(20, Meta().TowerSkillPoints);
        }

        [Test]
        public void OlmayanDugumIstegiYokSayilir()
        {
            Ilerlet(1);
            PuanVer(hero: 20, kule: 20);

            Ac(9999);
            Ilerlet(1);

            Assert.AreEqual(20, Meta().HeroSkillPoints);
            Assert.AreEqual(20, Meta().TowerSkillPoints);
        }

        // --- Etkilerin toplanması ---

        [Test]
        public void AcilmamisAgacEtkisizdir()
        {
            Ilerlet(1);

            Assert.AreEqual(1f, Mod().HeroDamage, 0.001f);
            Assert.AreEqual(1f, Mod().TowerDamage, 0.001f);
            Assert.AreEqual(0, Mod().ArcherUnitBonus);
        }

        [Test]
        public void CarpanlarToplamsalBirlesir()
        {
            // İki düğüm %50 hasar veriyorsa sonuç 2.0 olmalı (1 + 0.5 + 0.5),
            // çarpımsal 2.25 değil. Okunabilirlik kararı.
            Ilerlet(1);
            PuanVer(hero: 20, kule: 0);

            Ac(HeroHasar);
            Ilerlet(1);
            Ac(HeroHasar2);
            Ilerlet(1);

            Assert.AreEqual(2f, Mod().HeroDamage, 0.001f);
        }

        [Test]
        public void AzaltmaEtkileriSifirinAltinaInmez()
        {
            // Sıfır atış aralığı bölme hatası ve sonsuz atış demek.
            Entity agac2 = _em.CreateEntity(
                typeof(SkillTreeTag), typeof(SkillNodeDefinition), typeof(SkillPurchaseRequest));
            _em.GetBuffer<SkillNodeDefinition>(agac2).Add(new SkillNodeDefinition
            {
                Id = 500, PrerequisiteId = 0, Tree = SkillTree.Tower,
                Effect = SkillEffect.TowerFireRate, Value = 5f, Cost = 1,
            });

            Ilerlet(1);
            PuanVer(hero: 0, kule: 20);

            _em.GetBuffer<SkillPurchaseRequest>(agac2).Add(
                new SkillPurchaseRequest { NodeId = 500 });
            Ilerlet(2);

            Assert.Greater(Mod().TowerFireInterval, 0f,
                "Atış aralığı sıfır ya da negatif olmamalı.");
        }

        // --- Etkilerin oyuna işlemesi ---

        [Test]
        public void HeroHasarDugumuVurusHasariniArtirir()
        {
            Entity hero = HeroOlustur();
            Entity dusman = DusmanOlustur(new float3(0f, 0f, 2f));

            Ilerlet(1);
            PuanVer(hero: 20, kule: 0);
            Ac(HeroHasar);
            Ilerlet(1);

            Saldir(hero);
            Ilerlet(5);

            var can = _em.GetComponentData<Health>(dusman);
            Assert.AreEqual(30f, can.Max - can.Current, 0.01f,
                "Temel 20 hasar + %50 düğüm = 30.");
        }

        [Test]
        public void HeroHizDugumuHareketiHizlandirir()
        {
            Entity hero = HeroOlustur();

            Ilerlet(1);
            var girdi = _em.GetComponentData<HeroInput>(hero);
            girdi.Move = new float2(1f, 0f);
            _em.SetComponentData(hero, girdi);

            Ilerlet(1, 0.1f);
            float normal = _em.GetComponentData<LocalTransform>(hero).Position.x;

            _em.SetComponentData(hero, LocalTransform.FromPositionRotation(
                float3.zero, quaternion.identity));
            PuanVer(hero: 20, kule: 0);
            Ac(HeroHiz);
            Ilerlet(1, 0.0001f);

            girdi = _em.GetComponentData<HeroInput>(hero);
            girdi.Move = new float2(1f, 0f);
            _em.SetComponentData(hero, girdi);

            Ilerlet(1, 0.1f);
            float hizli = _em.GetComponentData<LocalTransform>(hero).Position.x;

            Assert.Greater(hizli, normal * 1.4f, "Hız düğümü hareketi hızlandırmalı.");
        }

        [Test]
        public void OkcuBirimiDugumuKuleyeBirimEkler()
        {
            Ilerlet(1);
            PuanVer(hero: 0, kule: 20);
            Ac(OkcuBirimi);
            Ilerlet(1);

            OkcuKulesiOlustur(birimSayisi: 3);
            Ilerlet(1);

            using var sorgu = _em.CreateEntityQuery(ComponentType.ReadOnly<ArcherUnit>());
            Assert.AreEqual(5, sorgu.CalculateEntityCount(),
                "3 temel + 2 düğüm = 5 okçu birimi.");
        }

        [Test]
        public void KuleHasarDugumuOkcuHasariniArtirir()
        {
            Ilerlet(1);
            PuanVer(hero: 0, kule: 20);
            Ac(KuleHasar);
            Ilerlet(1);

            OkcuKulesiOlustur(birimSayisi: 1, hasar: 10f);
            Ilerlet(1);

            using var sorgu = _em.CreateEntityQuery(ComponentType.ReadOnly<ArcherUnit>());
            var birimler = sorgu.ToComponentDataArray<ArcherUnit>(Unity.Collections.Allocator.Temp);

            Assert.AreEqual(20f, birimler[0].Damage, 0.01f, "10 hasar + %100 düğüm = 20.");
        }

        [Test]
        public void KuleMenzilDugumuHedeflemeyiGenisletir()
        {
            // Menzil çarpanı ortak hedefleme sisteminde uygulanıyor — tek yerden
            // tüm kule tipleri faydalanıyor.
            OkcuKulesiOlustur(birimSayisi: 1, menzil: 10f);
            Entity dusman = DusmanOlustur(new float3(15f, 0f, 0f));

            Ilerlet(2);

            using var sorgu = _em.CreateEntityQuery(ComponentType.ReadOnly<TowerTarget>());
            Assert.AreEqual(Entity.Null,
                sorgu.ToComponentDataArray<TowerTarget>(Unity.Collections.Allocator.Temp)[0].Value,
                "15 m, 10 m menzilin dışında olmalı.");

            PuanVer(hero: 0, kule: 20);
            Ac(KuleMenzil);
            Ilerlet(2);

            Assert.AreEqual(dusman,
                sorgu.ToComponentDataArray<TowerTarget>(Unity.Collections.Allocator.Temp)[0].Value,
                "%100 menzil düğümüyle 20 m'ye çıkmalı, düşman hedeflenmeli.");
        }

        // --- Kalıcılık ---

        [Test]
        public void AcilanDugumlerDiskeYazilir()
        {
            Ilerlet(1);
            PuanVer(hero: 20, kule: 0);
            Ac(HeroHasar);
            Ilerlet(3);

            var kayit = _depo.Load();
            Assert.Contains(HeroHasar, kayit.UnlockedNodes,
                "Açılan düğüm kalıcı kayda yazılmalıydı.");
        }

        [Test]
        public void OncekiRunAcilanDugumleriKorur()
        {
            // Kalıcılığın asıl anlamı: yeni run eski skill'lerle başlar.
            _depo.Save(new MetaSaveData
            {
                HeroSkillPoints = 4,
                TowerSkillPoints = 0,
                UnlockedNodes = { HeroHasar },
            });

            using var yeniDunya = new World("YeniRunSkillDunyasi");
            yeniDunya.GetOrCreateSystemManaged<MetaPersistenceSystem>();

            using var sorgu = yeniDunya.EntityManager
                                       .CreateEntityQuery(ComponentType.ReadOnly<MetaProgress>());
            Entity meta = sorgu.GetSingletonEntity();

            var acilanlar = yeniDunya.EntityManager.GetBuffer<UnlockedSkillNode>(meta);
            Assert.AreEqual(1, acilanlar.Length, "Açılmış düğüm yüklenmeliydi.");
            Assert.AreEqual(HeroHasar, acilanlar[0].NodeId);
            Assert.AreEqual(4, sorgu.GetSingleton<MetaProgress>().HeroSkillPoints);
        }

        // --- Yardımcılar ---

        private Entity HeroOlustur()
        {
            Entity hero = _em.CreateEntity(
                typeof(HeroTag), typeof(HeroDeployedTag), typeof(HeroInput),
                typeof(HeroMovementConfig), typeof(HeroComboConfig), typeof(HeroComboState),
                typeof(Health), typeof(IncomingDamage), typeof(LocalTransform));

            _em.SetComponentEnabled<HeroDeployedTag>(hero, true);

            _em.SetComponentData(hero, LocalTransform.FromPositionRotation(
                float3.zero, quaternion.identity));
            _em.SetComponentData(hero, new HeroMovementConfig
            {
                MoveSpeed = 10f,
                TurnSpeed = 1000f,
                AttackMoveMultiplier = 1f,
            });
            _em.SetComponentData(hero, new HeroComboConfig
            {
                MaxSteps = 3,
                SwingDuration = 0.2f,
                HitTime = 0.05f,
                ArcRadius = 3f,
                ArcHalfAngleDegrees = 60f,
                Damage = 20f,
                FinisherMultiplier = 2f,
            });
            _em.SetComponentData(hero, new Health { Current = 200f, Max = 200f });
            return hero;
        }

        private void Saldir(Entity hero)
        {
            var girdi = _em.GetComponentData<HeroInput>(hero);
            girdi.AttackPressed = true;
            _em.SetComponentData(hero, girdi);
        }

        private Entity DusmanOlustur(float3 konum)
        {
            Entity dusman = _em.CreateEntity(
                typeof(EnemyTag), typeof(LocalTransform), typeof(Health), typeof(IncomingDamage));
            _em.SetComponentData(dusman, LocalTransform.FromPosition(konum));
            _em.SetComponentData(dusman, new Health { Current = 10000f, Max = 10000f });
            return dusman;
        }

        private Entity OkcuKulesiOlustur(int birimSayisi, float hasar = 10f, float menzil = 20f)
        {
            Entity kule = _em.CreateEntity(typeof(ArcherTowerConfig), typeof(LocalTransform));
            _em.SetComponentData(kule, LocalTransform.FromPosition(float3.zero));
            _em.SetComponentData(kule, new ArcherTowerConfig
            {
                UnitCount = birimSayisi,
                Range = menzil,
                Damage = hasar,
                FireInterval = 1f,
                ArrowSpeed = 30f,
                ArrowLifetime = 4f,
                ArrowHitRadius = 0.5f,
                ArrowPrefab = Entity.Null,
                UnitRingRadius = 0f,
                MuzzleHeight = 0f,
            });
            return kule;
        }
    }
}
