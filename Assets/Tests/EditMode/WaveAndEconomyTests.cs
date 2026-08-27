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
    /// Dalga/Dinlenme durum makinesi, kart sistemi ve run-içi ekonomi testleri.
    ///
    /// Kritik kapı koşulu: kule inşası sadece Kale Modu VE Dinlenme Turu iken açık.
    /// İki ayrı reddetme testi bunu ayrı ayrı kilitliyor.
    /// </summary>
    public class WaveAndEconomyTests
    {
        private World _dunya;
        private EntityManager _em;
        private Entity _yonetici;

        [SetUp]
        public void Kur()
        {
            _dunya = new World("DalgaTestDunyasi");
            _em = _dunya.EntityManager;

            var grup = _dunya.GetOrCreateSystemManaged<SimulationSystemGroup>();
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<WavePhaseSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<TowerPurchaseSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<DamageResolveSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<EnemyRewardSystem>());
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

        private Entity YoneticiOlustur(float dinlenmeSuresi = 2f, int kartAdedi = 3,
                                       int kuleParasi = 100, int heroParasi = 0)
        {
            _yonetici = _em.CreateEntity(
                typeof(WaveState), typeof(WaveConfig), typeof(RunEconomy),
                typeof(RewardConfig), typeof(OfferedCard), typeof(PurchaseCardRequest));

            _em.SetComponentData(_yonetici, new WaveState
            {
                Phase = WavePhase.Wave,
                WaveIndex = 1,
                PhaseElapsed = 0f,
                SpawnedThisWave = 0,
                Rng = new Random(1234u),
            });
            _em.SetComponentData(_yonetici, new WaveConfig
            {
                RestDuration = dinlenmeSuresi,
                CardsPerRest = kartAdedi,
            });
            _em.SetComponentData(_yonetici, new RunEconomy
            {
                HeroCurrency = heroParasi,
                TowerCurrency = kuleParasi,
            });
            _em.SetComponentData(_yonetici, new RewardConfig
            {
                HeroKillReward = 5,
                TowerKillReward = 3,
            });
            return _yonetici;
        }

        private void DalgaBasladiIsaretle(int spawnAdedi = 5)
        {
            var durum = _em.GetComponentData<WaveState>(_yonetici);
            durum.SpawnedThisWave = spawnAdedi;
            _em.SetComponentData(_yonetici, durum);
        }

        private Entity DusmanOlustur()
        {
            Entity dusman = _em.CreateEntity(
                typeof(EnemyTag), typeof(LocalTransform), typeof(Health), typeof(IncomingDamage));
            _em.SetComponentData(dusman, new Health { Current = 10f, Max = 10f });
            return dusman;
        }

        private Entity SlotOlustur()
        {
            Entity slot = _em.CreateEntity(typeof(TowerSlot), typeof(LocalTransform));
            _em.SetComponentData(slot, new TowerSlot { Occupied = false });
            return slot;
        }

        private Entity SahadakiHeroOlustur()
        {
            Entity hero = _em.CreateEntity(typeof(HeroTag), typeof(HeroDeployedTag));
            _em.SetComponentEnabled<HeroDeployedTag>(hero, true);
            return hero;
        }

        private WavePhase Faz()
        {
            return _em.GetComponentData<WaveState>(_yonetici).Phase;
        }

        private int KartSayisi()
        {
            return _em.GetBuffer<OfferedCard>(_yonetici).Length;
        }

        private RunEconomy Ekonomi()
        {
            return _em.GetComponentData<RunEconomy>(_yonetici);
        }

        private void SatinAlmaIste(int kartIndeksi, Entity slot)
        {
            _em.GetBuffer<PurchaseCardRequest>(_yonetici).Add(new PurchaseCardRequest
            {
                CardIndex = kartIndeksi,
                Slot = slot,
            });
        }

        /// <summary>Dinlenme Turu'na geçir ve kartların çıkmasını sağla.</summary>
        private void DinlenmeyeGec()
        {
            DalgaBasladiIsaretle();
            Ilerlet(1);
            Assert.AreEqual(WavePhase.Rest, Faz(), "Test kurulumu: Dinlenme'ye geçilmeliydi.");
        }

        // --- Durum makinesi ---

        [Test]
        public void DalgaBaslamadiysa_DinlenmeyeGecilmez()
        {
            // Sahada düşman yok ama dalga da hiç başlamadı — bu, dalganın bittiği
            // anlamına gelmez.
            YoneticiOlustur();

            Ilerlet(10);

            Assert.AreEqual(WavePhase.Wave, Faz(),
                "Hiç düşman spawn edilmediyse dalga bitmiş sayılmamalı.");
        }

        [Test]
        public void TumDusmanlarOlunce_DinlenmeTuruBaslar()
        {
            YoneticiOlustur();
            DalgaBasladiIsaretle();
            Entity dusman = DusmanOlustur();

            Ilerlet(1);
            Assert.AreEqual(WavePhase.Wave, Faz(), "Canlı düşman varken dalga sürmeli.");

            _em.DestroyEntity(dusman);
            Ilerlet(1);

            Assert.AreEqual(WavePhase.Rest, Faz(), "Düşman kalmayınca Dinlenme başlamalı.");
        }

        [Test]
        public void DinlenmeTurundaKartlarCikar()
        {
            YoneticiOlustur(kartAdedi: 3);
            DinlenmeyeGec();

            Assert.AreEqual(3, KartSayisi(), "Her Dinlenme Turu'nda garantili kart çıkmalı.");
        }

        [Test]
        public void DalgaFazindaKartYok()
        {
            YoneticiOlustur();

            Ilerlet(5);

            Assert.AreEqual(0, KartSayisi(), "Dalga sürerken kart olmamalı.");
        }

        [Test]
        public void DinlenmeBitince_SonrakiDalgayaGecilirVeKartlarSilinir()
        {
            YoneticiOlustur(dinlenmeSuresi: 1f);
            DinlenmeyeGec();
            Assert.AreEqual(3, KartSayisi());

            Ilerlet(15, 0.1f);

            Assert.AreEqual(WavePhase.Wave, Faz(), "Dinlenme bitince dalgaya dönmeli.");
            Assert.AreEqual(2, _em.GetComponentData<WaveState>(_yonetici).WaveIndex,
                "Dalga sayacı artmalı.");
            Assert.AreEqual(0, KartSayisi(),
                "Alınmayan kartlar kaybolmalı — el, mağaza değil.");
        }

        // --- Satın alma ---

        [Test]
        public void DinlenmeTurunda_KartSatinAlinipSlotaYerlestirilir()
        {
            YoneticiOlustur(kuleParasi: 500);
            DinlenmeyeGec();
            Entity slot = SlotOlustur();

            var kart = _em.GetBuffer<OfferedCard>(_yonetici)[0];
            int oncekiPara = Ekonomi().TowerCurrency;

            SatinAlmaIste(0, slot);
            Ilerlet(1);

            Assert.AreEqual(oncekiPara - kart.Cost, Ekonomi().TowerCurrency,
                "Kule Parası düşülmeliydi.");

            var slotDurumu = _em.GetComponentData<TowerSlot>(slot);
            Assert.IsTrue(slotDurumu.Occupied, "Slot dolmalıydı.");
            Assert.AreEqual(kart.Type, slotDurumu.Built);
            Assert.IsTrue(_em.HasComponent<TowerBuildPending>(slot),
                "Kule dikilmeyi bekliyor olarak işaretlenmeliydi.");
        }

        [Test]
        public void DalgaFazinda_SatinAlinamaz()
        {
            // Sadece "Kale Modu" yetmiyor — dalga sürerken de kapalı.
            YoneticiOlustur(kuleParasi: 500);
            Entity slot = SlotOlustur();

            // Dalga fazında elle kart koy (normalde çıkmaz).
            _em.GetBuffer<OfferedCard>(_yonetici).Add(new OfferedCard
            {
                Type = TowerCardType.Archer,
                Cost = 60,
                Purchased = false,
            });

            SatinAlmaIste(0, slot);
            Ilerlet(1);

            Assert.AreEqual(500, Ekonomi().TowerCurrency, "Dalga fazında para harcanmamalı.");
            Assert.IsFalse(_em.GetComponentData<TowerSlot>(slot).Occupied);
        }

        [Test]
        public void HeroSahadayken_SatinAlinamaz()
        {
            // Sadece "Dinlenme Turu" da yetmiyor — Hero sahadayken kale yönetimi kilitli.
            YoneticiOlustur(kuleParasi: 500);
            DinlenmeyeGec();
            Entity slot = SlotOlustur();
            SahadakiHeroOlustur();

            SatinAlmaIste(0, slot);
            Ilerlet(1);

            Assert.AreEqual(500, Ekonomi().TowerCurrency,
                "Hero sahadayken kule dikilememeli.");
            Assert.IsFalse(_em.GetComponentData<TowerSlot>(slot).Occupied);
        }

        [Test]
        public void ParaYetmezse_SatinAlinamaz()
        {
            YoneticiOlustur(kuleParasi: 10);
            DinlenmeyeGec();
            Entity slot = SlotOlustur();

            SatinAlmaIste(0, slot);
            Ilerlet(1);

            Assert.AreEqual(10, Ekonomi().TowerCurrency, "Yetersiz parayla harcama olmamalı.");
            Assert.IsFalse(_em.GetComponentData<TowerSlot>(slot).Occupied);
        }

        [Test]
        public void DoluSlota_YerlestirilemezVeParaHarcanmaz()
        {
            YoneticiOlustur(kuleParasi: 500);
            DinlenmeyeGec();
            Entity slot = SlotOlustur();

            SatinAlmaIste(0, slot);
            Ilerlet(1);
            int ilkAlimSonrasi = Ekonomi().TowerCurrency;

            SatinAlmaIste(1, slot);
            Ilerlet(1);

            Assert.AreEqual(ilkAlimSonrasi, Ekonomi().TowerCurrency,
                "Dolu slota yerleştirme parayı harcamamalı.");
        }

        [Test]
        public void AyniKartIkiKezAlinamaz()
        {
            YoneticiOlustur(kuleParasi: 500);
            DinlenmeyeGec();
            Entity slot1 = SlotOlustur();
            Entity slot2 = SlotOlustur();

            SatinAlmaIste(0, slot1);
            Ilerlet(1);
            int ilkAlimSonrasi = Ekonomi().TowerCurrency;

            SatinAlmaIste(0, slot2);
            Ilerlet(1);

            Assert.AreEqual(ilkAlimSonrasi, Ekonomi().TowerCurrency,
                "Satın alınmış kart tekrar kullanılamamalı.");
            Assert.IsFalse(_em.GetComponentData<TowerSlot>(slot2).Occupied);
        }

        // --- Ekonomi ---

        [Test]
        public void KuleninOldurduguDusman_KuleParasiVerir()
        {
            YoneticiOlustur(kuleParasi: 0);
            Entity dusman = DusmanOlustur();

            _em.GetBuffer<IncomingDamage>(dusman).Add(new IncomingDamage
            {
                Amount = 50f,
                Origin = Entity.Null,
                Kind = DamageSource.Tower,
            });

            Ilerlet(2);

            Assert.AreEqual(3, Ekonomi().TowerCurrency, "Kule öldürmesi Kule Parası vermeli.");
            Assert.AreEqual(0, Ekonomi().HeroCurrency);
            Assert.IsFalse(_em.Exists(dusman), "Ölen düşman sahadan kaldırılmalı.");
        }

        [Test]
        public void HeronunOldurduguDusman_HeroParasiVerir()
        {
            YoneticiOlustur(kuleParasi: 0);
            Entity dusman = DusmanOlustur();

            _em.GetBuffer<IncomingDamage>(dusman).Add(new IncomingDamage
            {
                Amount = 50f,
                Origin = Entity.Null,
                Kind = DamageSource.Hero,
            });

            Ilerlet(2);

            Assert.AreEqual(5, Ekonomi().HeroCurrency, "Hero öldürmesi Hero Parası vermeli.");
            Assert.AreEqual(0, Ekonomi().TowerCurrency);
        }

        [Test]
        public void OdulYalnizcaBirKezVerilir()
        {
            YoneticiOlustur(kuleParasi: 0);
            Entity dusman = DusmanOlustur();

            _em.GetBuffer<IncomingDamage>(dusman).Add(new IncomingDamage
            {
                Amount = 50f,
                Origin = Entity.Null,
                Kind = DamageSource.Tower,
            });

            Ilerlet(10);

            Assert.AreEqual(3, Ekonomi().TowerCurrency,
                "Ödül birikmemeli — ölen düşman despawn ediliyor.");
        }
    }
}
