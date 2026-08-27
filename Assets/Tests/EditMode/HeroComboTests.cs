using NUnit.Framework;
using SonDirenis.Hero;
using SonDirenis.Hero.Systems;
using SonDirenis.Shared;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace SonDirenis.Tests.EditMode
{
    /// <summary>
    /// Hero hareket + kombo testleri.
    ///
    /// Girdi doğrudan <see cref="HeroInput"/>'a yazılıyor; yönetilen HeroInputSystem
    /// test dünyasına hiç eklenmiyor. Girdi okumanın ayrı bir sistemde tutulmasının
    /// pratik faydası tam olarak bu — kombo mantığı gerçek cihaz olmadan test edilebiliyor.
    /// </summary>
    public class HeroComboTests
    {
        private World _dunya;
        private EntityManager _em;

        [SetUp]
        public void Kur()
        {
            _dunya = new World("HeroTestDunyasi");
            _em = _dunya.EntityManager;

            var grup = _dunya.GetOrCreateSystemManaged<SimulationSystemGroup>();
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<HeroMovementSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<HeroComboSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<StatusExpirySystem>());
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

                // Saldırı girdisi kenar tetikli: yönetilen girdi sistemi her frame
                // yeniden yazardı, testte elle temizliyoruz.
                TemizleSaldiriGirdisi();
            }
        }

        private Entity _hero;

        private Entity HeroOlustur(int komboAdimi = 3, float vurusSuresi = 0.2f,
                                   float temasAni = 0.1f, float hasar = 30f,
                                   float bitiriciCarpani = 2f, float yaricap = 3f,
                                   float yariAci = 60f)
        {
            _hero = _em.CreateEntity(
                typeof(HeroTag), typeof(HeroDeployedTag), typeof(HeroInput),
                typeof(HeroMovementConfig), typeof(HeroComboConfig), typeof(HeroComboState),
                typeof(Health), typeof(IncomingDamage), typeof(LocalTransform));

            // Hero kontrolü sadece SAHADAYKEN açık (Kale Modu'nda kaleyi yönetiyorsun).
            _em.SetComponentEnabled<HeroDeployedTag>(_hero, true);

            _em.SetComponentData(_hero, LocalTransform.FromPositionRotation(
                float3.zero, quaternion.identity));

            _em.SetComponentData(_hero, new HeroMovementConfig
            {
                MoveSpeed = 10f,
                TurnSpeed = 1000f,
                AttackMoveMultiplier = 0.35f,
            });

            _em.SetComponentData(_hero, new HeroComboConfig
            {
                MaxSteps = komboAdimi,
                SwingDuration = vurusSuresi,
                HitTime = temasAni,
                ArcRadius = yaricap,
                ArcHalfAngleDegrees = yariAci,
                Damage = hasar,
                FinisherMultiplier = bitiriciCarpani,
            });

            _em.SetComponentData(_hero, new Health { Current = 200f, Max = 200f });
            return _hero;
        }

        private Entity DusmanOlustur(float3 konum, float can = 10000f)
        {
            Entity dusman = _em.CreateEntity(
                typeof(EnemyTag), typeof(LocalTransform), typeof(Health), typeof(IncomingDamage));
            _em.SetComponentData(dusman, LocalTransform.FromPosition(konum));
            _em.SetComponentData(dusman, new Health { Current = can, Max = can });
            return dusman;
        }

        private void Bas(bool saldiri = false, float2 hareket = default)
        {
            var girdi = _em.GetComponentData<HeroInput>(_hero);
            girdi.AttackPressed = saldiri;
            girdi.Move = hareket;
            _em.SetComponentData(_hero, girdi);
        }

        private void TemizleSaldiriGirdisi()
        {
            if (!_em.Exists(_hero))
            {
                return;
            }

            var girdi = _em.GetComponentData<HeroInput>(_hero);
            girdi.AttackPressed = false;
            _em.SetComponentData(_hero, girdi);
        }

        private float AlinanHasar(Entity dusman)
        {
            var can = _em.GetComponentData<Health>(dusman);
            return can.Max - can.Current;
        }

        private int KomboAdimi()
        {
            return _em.GetComponentData<HeroComboState>(_hero).Step;
        }

        // --- Hareket ---

        [Test]
        public void GirdiYonundeHareketEder()
        {
            HeroOlustur();
            Bas(hareket: new float2(1f, 0f));

            Ilerlet(1, 0.1f);

            float3 konum = _em.GetComponentData<LocalTransform>(_hero).Position;
            Assert.Greater(konum.x, 0f, "Hero +X yönünde ilerlemeliydi.");
            Assert.AreEqual(0f, konum.y, 0.001f, "Dikey eksende hareket olmamalı.");
        }

        [Test]
        public void GirdiYoksaHareketEtmez()
        {
            HeroOlustur();

            Ilerlet(5, 0.1f);

            float3 konum = _em.GetComponentData<LocalTransform>(_hero).Position;
            Assert.AreEqual(0f, math.length(konum), 0.001f, "Girdisiz hareket olmamalı.");
        }

        [Test]
        public void YavaslatilmisHeroDahaYavasGider()
        {
            HeroOlustur();
            Bas(hareket: new float2(1f, 0f));
            Ilerlet(1, 0.1f);
            float normalMesafe = _em.GetComponentData<LocalTransform>(_hero).Position.x;

            _em.SetComponentData(_hero, LocalTransform.FromPositionRotation(
                float3.zero, quaternion.identity));
            _em.AddComponentData(_hero, new Slowed { Factor = 0.4f, Remaining = 10f });

            Bas(hareket: new float2(1f, 0f));
            Ilerlet(1, 0.1f);
            float yavasMesafe = _em.GetComponentData<LocalTransform>(_hero).Position.x;

            Assert.Less(yavasMesafe, normalMesafe,
                "Yavaşlatma Hero'ya da işlemeli (Yankı Kulesi etkisi genel).");
        }

        // --- Kombo ---

        [Test]
        public void SaldiriGirdisiKomboyuBaslatir()
        {
            HeroOlustur();

            Assert.AreEqual(0, KomboAdimi(), "Başlangıçta boşta olmalı.");

            Bas(saldiri: true);
            Ilerlet(1, 0.01f);

            Assert.AreEqual(1, KomboAdimi(), "İlk vuruş başlamalıydı.");
        }

        [Test]
        public void VurusOnundekiTumDusmanlaraTemasEder()
        {
            // Horde ölçeği için çoklu hedef şart — tek hedefli vuruş bu oyunda anlamsız.
            HeroOlustur(yaricap: 3f, yariAci: 60f, hasar: 30f);

            Entity ondekiSol = DusmanOlustur(new float3(-1f, 0f, 2f));
            Entity ondekiOrta = DusmanOlustur(new float3(0f, 0f, 2f));
            Entity ondekiSag = DusmanOlustur(new float3(1f, 0f, 2f));

            Bas(saldiri: true);
            Ilerlet(6, 0.05f);

            Assert.Greater(AlinanHasar(ondekiSol), 0f, "Soldaki düşman vurulmalıydı.");
            Assert.Greater(AlinanHasar(ondekiOrta), 0f, "Ortadaki düşman vurulmalıydı.");
            Assert.Greater(AlinanHasar(ondekiSag), 0f, "Sağdaki düşman vurulmalıydı.");
        }

        [Test]
        public void ArkadakiDusmanVurulmaz()
        {
            // Yay, daire değil. Menzilde olmak yetmez, önde de olmalı.
            HeroOlustur(yaricap: 3f, yariAci: 60f);
            Entity arkadaki = DusmanOlustur(new float3(0f, 0f, -2f));

            Bas(saldiri: true);
            Ilerlet(6, 0.05f);

            Assert.AreEqual(0f, AlinanHasar(arkadaki), 0.001f,
                "Arkadaki düşman vurulmamalı — bu bir yay, daire değil.");
        }

        [Test]
        public void YaricapDisindakiDusmanVurulmaz()
        {
            HeroOlustur(yaricap: 3f);
            Entity uzaktaki = DusmanOlustur(new float3(0f, 0f, 12f));

            Bas(saldiri: true);
            Ilerlet(6, 0.05f);

            Assert.AreEqual(0f, AlinanHasar(uzaktaki), 0.001f);
        }

        [Test]
        public void VurusBasinaTamBirKezHasar()
        {
            HeroOlustur(vurusSuresi: 0.2f, temasAni: 0.05f, hasar: 30f);
            Entity dusman = DusmanOlustur(new float3(0f, 0f, 2f));

            Bas(saldiri: true);
            Ilerlet(3, 0.05f);

            Assert.AreEqual(30f, AlinanHasar(dusman), 0.001f,
                "Tek vuruş tek kez hasar vermeli, temas anında.");
        }

        [Test]
        public void TemasAnindanOnceHasarYok()
        {
            // Hazırlık (windup) penceresi gerçek olmalı — vuruş okunabilir olsun.
            HeroOlustur(vurusSuresi: 1f, temasAni: 0.5f);
            Entity dusman = DusmanOlustur(new float3(0f, 0f, 2f));

            Bas(saldiri: true);
            Ilerlet(3, 0.05f);

            Assert.AreEqual(0f, AlinanHasar(dusman), 0.001f,
                "Temas anından önce hasar uygulanmamalı.");
        }

        [Test]
        public void KomboUcAdimaKadarZincirlenir()
        {
            HeroOlustur(komboAdimi: 3, vurusSuresi: 0.2f, temasAni: 0.05f);
            DusmanOlustur(new float3(0f, 0f, 2f));

            Bas(saldiri: true);
            Ilerlet(1, 0.05f);
            Assert.AreEqual(1, KomboAdimi());

            // Vuruş sürerken bas — tamponlanmalı.
            Bas(saldiri: true);
            Ilerlet(4, 0.05f);
            Assert.AreEqual(2, KomboAdimi(), "İkinci vuruşa geçmeliydi.");

            Bas(saldiri: true);
            Ilerlet(4, 0.05f);
            Assert.AreEqual(3, KomboAdimi(), "Üçüncü vuruşa geçmeliydi.");
        }

        [Test]
        public void ZincirDoluncaKomboSifirlanir()
        {
            HeroOlustur(komboAdimi: 3, vurusSuresi: 0.2f, temasAni: 0.05f);

            for (int i = 0; i < 3; i++)
            {
                Bas(saldiri: true);
                Ilerlet(4, 0.05f);
            }

            // Son vuruş da bitsin.
            Ilerlet(6, 0.05f);

            Assert.AreEqual(0, KomboAdimi(), "Zincir dolunca boşta duruma dönmeli.");
        }

        [Test]
        public void GirdiTamponlanmazsaKomboDevamEtmez()
        {
            HeroOlustur(komboAdimi: 3, vurusSuresi: 0.2f, temasAni: 0.05f);

            Bas(saldiri: true);
            Ilerlet(1, 0.05f);
            Assert.AreEqual(1, KomboAdimi());

            // Bir daha basmadan bekle.
            Ilerlet(10, 0.05f);

            Assert.AreEqual(0, KomboAdimi(), "Girdi gelmezse kombo sürmemeli.");
        }

        [Test]
        public void SonVurusDahaFazlaHasarVerir()
        {
            HeroOlustur(komboAdimi: 2, vurusSuresi: 0.2f, temasAni: 0.05f,
                        hasar: 30f, bitiriciCarpani: 2f);
            Entity dusman = DusmanOlustur(new float3(0f, 0f, 2f));

            Bas(saldiri: true);
            Ilerlet(2, 0.05f);
            float ilkVurus = AlinanHasar(dusman);
            Assert.AreEqual(30f, ilkVurus, 0.001f);

            Bas(saldiri: true);
            Ilerlet(4, 0.05f);
            float toplam = AlinanHasar(dusman);

            Assert.AreEqual(30f + 60f, toplam, 0.001f,
                "Bitirici vuruş çarpanlı hasar vermeli.");
        }

        [Test]
        public void HeroHasariKuleHasariSayilmaz()
        {
            // Hero'nun vuruşu Kind=Hero olmalı, yoksa ImmuneToTowerDamage taşıyan
            // hedeflere hiç işlemezdi.
            HeroOlustur(vurusSuresi: 0.2f, temasAni: 0.05f, hasar: 30f);

            Entity dusman = DusmanOlustur(new float3(0f, 0f, 2f));
            _em.AddComponent<ImmuneToTowerDamage>(dusman);

            Bas(saldiri: true);
            Ilerlet(3, 0.05f);

            Assert.AreEqual(30f, AlinanHasar(dusman), 0.001f,
                "Kule hasarına bağışık hedef bile Hero'nun kılıcından etkilenmeli.");
        }
    }
}
