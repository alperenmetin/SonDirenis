using NUnit.Framework;
using SonDirenis.Core;
using SonDirenis.Kale;
using SonDirenis.Kale.Systems;
using SonDirenis.Shared;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace SonDirenis.Tests.EditMode
{
    /// <summary>
    /// Run bitişi (permadeath) ve satın alınan kartın sahaya kule olarak dikilmesi.
    /// </summary>
    public class RunEndAndBuildTests
    {
        private World _dunya;
        private EntityManager _em;
        private InMemoryMetaSaveStore _depo;
        private IMetaSaveStore _oncekiDepo;

        [SetUp]
        public void Kur()
        {
            _depo = new InMemoryMetaSaveStore();
            _oncekiDepo = MetaSave.Store;
            MetaSave.Store = _depo;

            _dunya = new World("RunBitisTestDunyasi");
            _em = _dunya.EntityManager;

            var baslangic = _dunya.GetOrCreateSystemManaged<InitializationSystemGroup>();
            baslangic.AddSystemToUpdateList(
                _dunya.GetOrCreateSystemManaged<MetaPersistenceSystem>());
            baslangic.SortSystems();

            var grup = _dunya.GetOrCreateSystemManaged<SimulationSystemGroup>();
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<DamageResolveSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<RunEndSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<TowerBuildSystem>());
            grup.SortSystems();
        }

        [TearDown]
        public void Yikim()
        {
            _dunya.Dispose();
            MetaSave.Store = _oncekiDepo;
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

        private RunState Durum()
        {
            using var sorgu = _em.CreateEntityQuery(ComponentType.ReadOnly<RunState>());
            return sorgu.GetSingleton<RunState>();
        }

        private Entity AnaKuleOlustur(float can = 100f)
        {
            Entity kule = _em.CreateEntity(
                typeof(MainTowerTag), typeof(LocalTransform), typeof(Health), typeof(IncomingDamage));
            _em.SetComponentData(kule, new Health { Current = can, Max = can });
            return kule;
        }

        private Entity HeroOlustur(float can = 100f)
        {
            Entity hero = _em.CreateEntity(
                typeof(HeroTag), typeof(LocalTransform), typeof(Health), typeof(IncomingDamage));
            _em.SetComponentData(hero, new Health { Current = can, Max = can });
            return hero;
        }

        private void Oldur(Entity hedef)
        {
            _em.GetBuffer<IncomingDamage>(hedef).Add(new IncomingDamage
            {
                Amount = 99999f,
                Origin = Entity.Null,
                Kind = DamageSource.Enemy,
            });
        }

        // --- Run bitişi ---

        [Test]
        public void BaslangictaRunSurmekte()
        {
            AnaKuleOlustur();
            Ilerlet(2);

            Assert.IsFalse(Durum().IsOver);
            Assert.AreEqual(RunEndReason.None, Durum().Reason);
        }

        [Test]
        public void AnaKuleDusunceRunBiter()
        {
            Entity kule = AnaKuleOlustur();
            Oldur(kule);

            Ilerlet(3);

            Assert.IsTrue(Durum().IsOver);
            Assert.AreEqual(RunEndReason.MainTowerFallen, Durum().Reason);
        }

        [Test]
        public void HeroDusunceRunBiter()
        {
            // Permadeath: Docs/Mekanikler.md "Hero düşerse, direniş de düşer".
            AnaKuleOlustur();
            Entity hero = HeroOlustur();
            Oldur(hero);

            Ilerlet(3);

            Assert.IsTrue(Durum().IsOver);
            Assert.AreEqual(RunEndReason.HeroFallen, Durum().Reason);
        }

        [Test]
        public void SebepBirKezYazilir()
        {
            // İkinci bir ölüm ilk sebebi ezmemeli — "neden kaybettim" cevabı değişmesin.
            Entity kule = AnaKuleOlustur();
            Entity hero = HeroOlustur();

            Oldur(kule);
            Ilerlet(3);
            Assert.AreEqual(RunEndReason.MainTowerFallen, Durum().Reason);

            Oldur(hero);
            Ilerlet(3);

            Assert.AreEqual(RunEndReason.MainTowerFallen, Durum().Reason,
                "İlk bitiş sebebi korunmalı.");
        }

        [Test]
        public void RunBitisindePuanlarDiskeYazilir()
        {
            // Ekonomi ayrımının pratik karşılığı: para kaybolur, puanlar kalır.
            AnaKuleOlustur();
            Ilerlet(1);

            using var metaSorgu = _em.CreateEntityQuery(ComponentType.ReadOnly<MetaProgress>());
            Entity meta = metaSorgu.GetSingletonEntity();
            _em.SetComponentData(meta, new MetaProgress
            {
                HeroSkillPoints = 9,
                TowerSkillPoints = 4,
            });

            Entity kule = AnaKuleOlustur();
            Oldur(kule);
            Ilerlet(5);

            var kayit = _depo.Load();
            Assert.AreEqual(9, kayit.HeroSkillPoints,
                "Run bitse de kazanılan puanlar kalıcı olmalı.");
            Assert.AreEqual(4, kayit.TowerSkillPoints);
        }

        // --- Kule dikme ---

        private Entity KulePrefabiOlustur()
        {
            return _em.CreateEntity(
                typeof(EchoPulseConfig), typeof(EchoPulseState),
                typeof(LocalTransform), typeof(Prefab));
        }

        private Entity PrefabSetiOlustur(Entity echoPrefabi)
        {
            Entity yonetici = _em.CreateEntity(typeof(TowerPrefabSet));
            _em.SetComponentData(yonetici, new TowerPrefabSet
            {
                Archer = Entity.Null,
                Echo = echoPrefabi,
                Whip = Entity.Null,
                Flame = Entity.Null,
            });
            return yonetici;
        }

        private Entity BekleyenSlotOlustur(TowerCardType tip, float3 konum)
        {
            Entity slot = _em.CreateEntity(
                typeof(TowerSlot), typeof(LocalTransform), typeof(TowerBuildPending));
            _em.SetComponentData(slot, LocalTransform.FromPosition(konum));
            _em.SetComponentData(slot, new TowerSlot { Occupied = true, Built = tip });
            _em.SetComponentData(slot, new TowerBuildPending { Type = tip });
            return slot;
        }

        [Test]
        public void BekleyenSlotaKuleDikilir()
        {
            PrefabSetiOlustur(KulePrefabiOlustur());
            Entity slot = BekleyenSlotOlustur(TowerCardType.Echo, new float3(5f, 0f, 3f));

            Ilerlet(2);

            using var sorgu = _em.CreateEntityQuery(
                new EntityQueryDesc
                {
                    All = new[] { ComponentType.ReadOnly<EchoPulseConfig>() },
                    None = new[] { ComponentType.ReadOnly<Prefab>() },
                });

            Assert.AreEqual(1, sorgu.CalculateEntityCount(), "Kule dikilmeliydi.");

            var kuleler = sorgu.ToEntityArray(Unity.Collections.Allocator.Temp);
            float3 konum = _em.GetComponentData<LocalTransform>(kuleler[0]).Position;

            Assert.AreEqual(5f, konum.x, 0.001f, "Kule slotun konumunda olmalı.");
            Assert.AreEqual(3f, konum.z, 0.001f);
            Assert.AreEqual(slot, _em.GetComponentData<BuiltOnSlot>(kuleler[0]).Value,
                "Kule hangi slotta durduğunu bilmeli.");
        }

        [Test]
        public void KuleYalnizcaBirKezDikilir()
        {
            PrefabSetiOlustur(KulePrefabiOlustur());
            BekleyenSlotOlustur(TowerCardType.Echo, float3.zero);

            Ilerlet(20);

            using var sorgu = _em.CreateEntityQuery(
                new EntityQueryDesc
                {
                    All = new[] { ComponentType.ReadOnly<EchoPulseConfig>() },
                    None = new[] { ComponentType.ReadOnly<Prefab>() },
                });

            Assert.AreEqual(1, sorgu.CalculateEntityCount(),
                "Bekleyen etiket kaldırılmalı, her frame yeni kule dikilmemeli.");
        }

        [Test]
        public void PrefabAtanmamissaSessizDonguOlusmaz()
        {
            // Prefab yoksa kule dikilmez ama bekleyen etiket yine de kaldırılmalı —
            // her frame yeniden denenen sessiz bir döngü en kötü hata türü.
            PrefabSetiOlustur(KulePrefabiOlustur());
            Entity slot = BekleyenSlotOlustur(TowerCardType.Whip, float3.zero);

            Ilerlet(3);

            Assert.IsFalse(_em.HasComponent<TowerBuildPending>(slot),
                "Bekleyen etiket kaldırılmalıydı.");
        }
    }
}
