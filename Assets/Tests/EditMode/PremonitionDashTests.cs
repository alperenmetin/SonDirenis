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
    /// Önsezi Sıçraması testleri. Mekanikler.md bunu "permadeath riskini yönetmenin ana
    /// aracı" diye tanımlıyor — i-frame penceresinin gerçekten koruması ve cooldown'ın
    /// gerçekten kısıtlaması bu yüzden kritik.
    /// </summary>
    public class PremonitionDashTests
    {
        private World _dunya;
        private EntityManager _em;
        private Entity _hero;

        [SetUp]
        public void Kur()
        {
            _dunya = new World("SicramaTestDunyasi");
            _em = _dunya.EntityManager;

            var grup = _dunya.GetOrCreateSystemManaged<SimulationSystemGroup>();
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<PremonitionDashSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<HeroMovementSystem>());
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
                TemizleSicramaGirdisi();
            }
        }

        private Entity HeroOlustur(float sure = 1f, float bekleme = 5f, float hizCarpani = 2f)
        {
            _hero = _em.CreateEntity(
                typeof(HeroTag), typeof(HeroDeployedTag), typeof(HeroInput),
                typeof(HeroMovementConfig),
                typeof(PremonitionDashConfig), typeof(PremonitionDashState),
                typeof(Invulnerable), typeof(Health), typeof(IncomingDamage),
                typeof(LocalTransform));

            _em.SetComponentEnabled<HeroDeployedTag>(_hero, true);

            _em.SetComponentData(_hero, LocalTransform.FromPositionRotation(
                float3.zero, quaternion.identity));
            _em.SetComponentData(_hero, new HeroMovementConfig
            {
                MoveSpeed = 10f,
                TurnSpeed = 1000f,
                AttackMoveMultiplier = 0.35f,
            });
            _em.SetComponentData(_hero, new PremonitionDashConfig
            {
                Duration = sure,
                Cooldown = bekleme,
                SpeedMultiplier = hizCarpani,
            });
            _em.SetComponentData(_hero, new Health { Current = 200f, Max = 200f });
            _em.SetComponentEnabled<Invulnerable>(_hero, false);
            return _hero;
        }

        private void Bas(bool sicrama = false, float2 hareket = default)
        {
            var girdi = _em.GetComponentData<HeroInput>(_hero);
            girdi.DashPressed = sicrama;
            girdi.Move = hareket;
            _em.SetComponentData(_hero, girdi);
        }

        private void TemizleSicramaGirdisi()
        {
            var girdi = _em.GetComponentData<HeroInput>(_hero);
            girdi.DashPressed = false;
            _em.SetComponentData(_hero, girdi);
        }

        private void HasarVer(float miktar, bool kuleden = false)
        {
            _em.GetBuffer<IncomingDamage>(_hero).Add(new IncomingDamage
            {
                Amount = miktar,
                Origin = Entity.Null,
                Kind = kuleden ? DamageSource.Tower : DamageSource.Hero,
            });
        }

        private float Can()
        {
            return _em.GetComponentData<Health>(_hero).Current;
        }

        private bool SicramaAktif()
        {
            return _em.GetComponentData<PremonitionDashState>(_hero).ActiveRemaining > 0f;
        }

        [Test]
        public void GirdiSicramayiBaslatir()
        {
            HeroOlustur(sure: 1f);

            Assert.IsFalse(SicramaAktif(), "Başlangıçta aktif olmamalı.");

            Bas(sicrama: true);
            Ilerlet(1, 0.05f);

            Assert.IsTrue(SicramaAktif(), "Sıçrama başlamalıydı.");
        }

        [Test]
        public void PencereBoyuncaDokunulmaz()
        {
            HeroOlustur(sure: 1f);

            Bas(sicrama: true);
            Ilerlet(1, 0.05f);

            Assert.IsTrue(_em.IsComponentEnabled<Invulnerable>(_hero),
                "Pencere boyunca dokunulmazlık etkin olmalı.");

            HasarVer(50f);
            Ilerlet(1, 0.05f);

            Assert.AreEqual(200f, Can(), 0.001f, "Pencere boyunca hasar almamalı.");
        }

        [Test]
        public void BirikenHasarPencereBitinceInmez()
        {
            // i-frame'in anlamı kaçmak, ertelemek değil. Buffer pencere içinde
            // temizlenmezse pencere kapanınca hepsi topluca inerdi.
            HeroOlustur(sure: 0.5f);

            Bas(sicrama: true);
            Ilerlet(1, 0.05f);

            HasarVer(50f);
            HasarVer(50f);

            Ilerlet(20, 0.05f);

            Assert.IsFalse(SicramaAktif(), "Pencere kapanmış olmalı.");
            Assert.AreEqual(200f, Can(), 0.001f,
                "Pencere içinde gelen hasar sonradan da inmemeli.");
        }

        [Test]
        public void PencereBitinceTekrarHasarAlir()
        {
            HeroOlustur(sure: 0.3f);

            Bas(sicrama: true);
            Ilerlet(10, 0.05f);

            Assert.IsFalse(SicramaAktif(), "Pencere kapanmış olmalı.");
            Assert.IsFalse(_em.IsComponentEnabled<Invulnerable>(_hero));

            HasarVer(50f);
            Ilerlet(1, 0.05f);

            Assert.AreEqual(150f, Can(), 0.001f, "Pencere bitince hasar almalı.");
        }

        [Test]
        public void PencereBoyuncaDahaHizliGider()
        {
            HeroOlustur(sure: 1f, hizCarpani: 2f);

            Bas(hareket: new float2(1f, 0f));
            Ilerlet(1, 0.1f);
            float normalMesafe = _em.GetComponentData<LocalTransform>(_hero).Position.x;

            _em.SetComponentData(_hero, LocalTransform.FromPositionRotation(
                float3.zero, quaternion.identity));

            Bas(sicrama: true, hareket: new float2(1f, 0f));
            Ilerlet(1, 0.1f);
            float sicramaMesafesi = _em.GetComponentData<LocalTransform>(_hero).Position.x;

            Assert.Greater(sicramaMesafesi, normalMesafe * 1.5f,
                "Sıçrama penceresinde belirgin şekilde hızlanmalı.");
        }

        [Test]
        public void BeklemeSuresindeTekrarKullanilamaz()
        {
            HeroOlustur(sure: 0.3f, bekleme: 5f);

            Bas(sicrama: true);
            Ilerlet(10, 0.05f);
            Assert.IsFalse(SicramaAktif(), "İlk pencere kapanmış olmalı.");

            Bas(sicrama: true);
            Ilerlet(1, 0.05f);

            Assert.IsFalse(SicramaAktif(), "Bekleme sürerken tekrar kullanılamamalı.");
        }

        [Test]
        public void BeklemeBitinceTekrarKullanilabilir()
        {
            HeroOlustur(sure: 0.3f, bekleme: 1f);

            Bas(sicrama: true);
            Ilerlet(30, 0.05f);

            Bas(sicrama: true);
            Ilerlet(1, 0.05f);

            Assert.IsTrue(SicramaAktif(), "Bekleme bitince tekrar kullanılabilmeli.");
        }

        [Test]
        public void BeklemePencereSirasindaDaIsler()
        {
            // Bilinçli seçim: bekleme, pencere BAŞLARKEN işlemeye başlar, pencere
            // bitince değil. Yani oyuncunun gerçek bekleme süresi Cooldown olmalı,
            // Cooldown + Duration değil.
            HeroOlustur(sure: 1f, bekleme: 2f);

            Bas(sicrama: true);

            // Pencere (1 sn) kapanana kadar ilerlet.
            Ilerlet(25, 0.05f);
            Assert.IsFalse(SicramaAktif(), "Pencere kapanmış olmalı.");

            float kalan = _em.GetComponentData<PremonitionDashState>(_hero).CooldownRemaining;

            // Pencere boyunca da saydıysa ~1 sn kalmalı; pencere bitince başlasaydı 2 olurdu.
            Assert.Less(kalan, 1.2f,
                "Bekleme pencere süresince de saymalıydı (aksi halde toplam bekleme " +
                "Cooldown + Duration olurdu).");
            Assert.Greater(kalan, 0.8f);
        }

        [Test]
        public void SicramaPenceresiKuleHasarindanDaKorur()
        {
            HeroOlustur(sure: 1f);

            Bas(sicrama: true);
            Ilerlet(1, 0.05f);

            HasarVer(50f, kuleden: false);
            HasarVer(50f, kuleden: true);
            Ilerlet(1, 0.05f);

            Assert.AreEqual(200f, Can(), 0.001f, "Kaynağı ne olursa olsun hasar geçmemeli.");
        }
    }
}
