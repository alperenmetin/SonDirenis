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
    /// Kamera duruşu ve Kale Modu ⟷ Hero Modu geçişi.
    ///
    /// Kamera sisteminin kendisi Unity'nin <c>Camera</c> nesnesine dokunduğu için burada
    /// koşulmuyor; test edilen şey duruşu belirleyen saf matematik
    /// (<see cref="CameraRigMath"/>) ve mod bayrağının davranışı.
    /// </summary>
    public class CameraAndModeTests
    {
        private World _dunya;
        private EntityManager _em;
        private Entity _hero;

        [SetUp]
        public void Kur()
        {
            _dunya = new World("KameraTestDunyasi");
            _em = _dunya.EntityManager;

            var grup = _dunya.GetOrCreateSystemManaged<SimulationSystemGroup>();
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<ModeToggleSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<HeroMovementSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<HeroComboSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<PremonitionDashSystem>());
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
                GirdiyiTemizle();
            }
        }

        private Entity HeroOlustur(bool sahada)
        {
            _hero = _em.CreateEntity(
                typeof(HeroTag), typeof(HeroDeployedTag), typeof(HeroInput),
                typeof(HeroMovementConfig), typeof(HeroComboConfig), typeof(HeroComboState),
                typeof(PremonitionDashConfig), typeof(PremonitionDashState),
                typeof(Invulnerable), typeof(Health), typeof(IncomingDamage),
                typeof(LocalTransform));

            _em.SetComponentData(_hero, LocalTransform.FromPositionRotation(
                float3.zero, quaternion.identity));
            _em.SetComponentData(_hero, new HeroMovementConfig
            {
                MoveSpeed = 10f,
                TurnSpeed = 1000f,
                AttackMoveMultiplier = 1f,
            });
            _em.SetComponentData(_hero, new HeroComboConfig
            {
                MaxSteps = 3,
                SwingDuration = 0.2f,
                HitTime = 0.05f,
                ArcRadius = 3f,
                ArcHalfAngleDegrees = 60f,
                Damage = 20f,
                FinisherMultiplier = 2f,
            });
            _em.SetComponentData(_hero, new PremonitionDashConfig
            {
                Duration = 1f,
                Cooldown = 5f,
                SpeedMultiplier = 2f,
            });
            _em.SetComponentData(_hero, new Health { Current = 200f, Max = 200f });
            _em.SetComponentEnabled<Invulnerable>(_hero, false);
            _em.SetComponentEnabled<HeroDeployedTag>(_hero, sahada);
            return _hero;
        }

        private void Bas(bool modDegis = false, bool saldiri = false, bool sicrama = false,
                         float2 hareket = default)
        {
            var girdi = _em.GetComponentData<HeroInput>(_hero);
            girdi.ToggleModePressed = modDegis;
            girdi.AttackPressed = saldiri;
            girdi.DashPressed = sicrama;
            girdi.Move = hareket;
            _em.SetComponentData(_hero, girdi);
        }

        private void GirdiyiTemizle()
        {
            if (!_em.Exists(_hero))
            {
                return;
            }

            var girdi = _em.GetComponentData<HeroInput>(_hero);
            girdi.ToggleModePressed = false;
            girdi.AttackPressed = false;
            girdi.DashPressed = false;
            _em.SetComponentData(_hero, girdi);
        }

        private bool Sahada()
        {
            return _em.IsComponentEnabled<HeroDeployedTag>(_hero);
        }

        // --- Mod geçişi ---

        [Test]
        public void GirdiHeroyuSahayaIndirir()
        {
            HeroOlustur(sahada: false);

            Bas(modDegis: true);
            Ilerlet(1);

            Assert.IsTrue(Sahada(), "Mod tuşu Hero'yu sahaya indirmeli.");
        }

        [Test]
        public void GirdiHeroyuGeriCagirir()
        {
            HeroOlustur(sahada: true);

            Bas(modDegis: true);
            Ilerlet(1);

            Assert.IsFalse(Sahada(), "Mod tuşu Hero'yu geri çağırmalı.");
        }

        [Test]
        public void GeriCagirmaSonrasiTekrarSahayaInilebilir()
        {
            // TUZAK: HeroDeployedTag enableable. Mod sistemi RequireForUpdate ile o
            // etikete bağlansaydı, Hero geri çağrılınca sistem durur ve bir daha
            // sahaya inemezdi. Bu test o tuzağı kilitliyor.
            HeroOlustur(sahada: true);

            Bas(modDegis: true);
            Ilerlet(1);
            Assert.IsFalse(Sahada());

            Bas(modDegis: true);
            Ilerlet(1);

            Assert.IsTrue(Sahada(), "Geri çağrılan Hero tekrar sahaya inebilmeli.");
        }

        [Test]
        public void OluHeroSahayaInemez()
        {
            // Permadeath'in anlamı bu.
            HeroOlustur(sahada: false);
            _em.AddComponent<DeadTag>(_hero);

            Bas(modDegis: true);
            Ilerlet(1);

            Assert.IsFalse(Sahada(), "Ölü Hero geri gelmemeli.");
        }

        // --- Kale Modu'nda hero kontrolü kapalı ---

        [Test]
        public void KaleModundaHeroHareketEtmez()
        {
            HeroOlustur(sahada: false);

            Bas(hareket: new float2(1f, 0f));
            Ilerlet(5, 0.1f);

            Assert.AreEqual(0f,
                math.length(_em.GetComponentData<LocalTransform>(_hero).Position), 0.001f,
                "Kale Modu'nda oyuncu kaleyi yönetiyor, Hero'yu değil.");
        }

        [Test]
        public void SahadaykenHeroHareketEder()
        {
            HeroOlustur(sahada: true);

            Bas(hareket: new float2(1f, 0f));
            Ilerlet(5, 0.1f);

            Assert.Greater(_em.GetComponentData<LocalTransform>(_hero).Position.x, 0f);
        }

        [Test]
        public void KaleModundaKomboBaslamaz()
        {
            HeroOlustur(sahada: false);

            Bas(saldiri: true);
            Ilerlet(3);

            Assert.AreEqual(0, _em.GetComponentData<HeroComboState>(_hero).Step,
                "Kale Modu'nda saldırı girdisi hero'ya gitmemeli.");
        }

        [Test]
        public void KaleModundaSicramaCalismaz()
        {
            HeroOlustur(sahada: false);

            Bas(sicrama: true);
            Ilerlet(3);

            Assert.AreEqual(0f,
                _em.GetComponentData<PremonitionDashState>(_hero).ActiveRemaining, 0.001f,
                "Kale Modu'nda sıçrama kullanılamamalı.");
        }

        // --- Kamera matematiği ---

        private static CameraRigConfig Ayar()
        {
            return new CameraRigConfig
            {
                CastleOffset = new float3(0f, 28f, -18f),
                CastlePitchDegrees = 55f,
                HeroOffset = new float3(0.8f, 2.2f, -4.5f),
                HeroPitchDegrees = 12f,
                BlendSpeed = 4f,
            };
        }

        [Test]
        public void BlendSifirdaKaleDurusu()
        {
            float3 kale = new float3(10f, 0f, 5f);

            CameraRigMath.DesiredPose(Ayar(), 0f, kale, new float3(50f, 0f, 50f),
                                      quaternion.identity, out float3 konum, out _);

            Assert.AreEqual(kale.x + 0f, konum.x, 0.001f);
            Assert.AreEqual(kale.y + 28f, konum.y, 0.001f);
            Assert.AreEqual(kale.z - 18f, konum.z, 0.001f);
        }

        [Test]
        public void BlendBirdeHeroDurusu()
        {
            float3 hero = new float3(3f, 0f, 7f);

            CameraRigMath.DesiredPose(Ayar(), 1f, new float3(100f, 0f, 100f), hero,
                                      quaternion.identity, out float3 konum, out _);

            // Hero kimlik dönüşünde: ofset doğrudan eklenir.
            Assert.AreEqual(hero.x + 0.8f, konum.x, 0.001f);
            Assert.AreEqual(hero.y + 2.2f, konum.y, 0.001f);
            Assert.AreEqual(hero.z - 4.5f, konum.z, 0.001f);
        }

        [Test]
        public void HeroKamerasiHeronunArkasindaKalir()
        {
            // Ofset HERO'NUN yerel uzayında: Hero dönünce kamera da onunla dönmeli,
            // dünya eksenine sabitlenmiş bir arkadan-bakış olmamalı.
            float3 hero = float3.zero;
            quaternion doksanDerece = quaternion.RotateY(math.radians(90f));

            CameraRigMath.DesiredPose(Ayar(), 1f, float3.zero, hero, doksanDerece,
                                      out float3 konum, out _);

            // Hero +X'e bakıyorsa kamera -X tarafında olmalı.
            Assert.Less(konum.x, 0f, "Kamera Hero'nun arkasında kalmalı.");
        }

        [Test]
        public void BlendAradaIkiDurusunArasinda()
        {
            float3 kale = float3.zero;
            float3 hero = new float3(0f, 0f, 40f);

            CameraRigMath.DesiredPose(Ayar(), 0f, kale, hero, quaternion.identity,
                                      out float3 kaleKonum, out _);
            CameraRigMath.DesiredPose(Ayar(), 1f, kale, hero, quaternion.identity,
                                      out float3 heroKonum, out _);
            CameraRigMath.DesiredPose(Ayar(), 0.5f, kale, hero, quaternion.identity,
                                      out float3 ortaKonum, out _);

            Assert.Greater(ortaKonum.z, kaleKonum.z);
            Assert.Less(ortaKonum.z, heroKonum.z);
        }

        [Test]
        public void BlendHedefeYaklasirAmaAsmaz()
        {
            float blend = 0f;

            for (int i = 0; i < 200; i++)
            {
                blend = CameraRigMath.AdvanceBlend(blend, 1f, 4f, 0.05f);
            }

            Assert.AreEqual(1f, blend, 0.01f, "Geçiş hedefe ulaşmalı.");
            Assert.LessOrEqual(blend, 1.0001f, "Hedefi aşmamalı.");
        }

        [Test]
        public void BlendKareHizindanBagimsiz()
        {
            // Üstel yumuşatma seçilmesinin sebebi: his kare hızına göre değişmemeli.
            float yuksekKareHizi = 0f;
            for (int i = 0; i < 120; i++)
            {
                yuksekKareHizi = CameraRigMath.AdvanceBlend(yuksekKareHizi, 1f, 4f, 1f / 120f);
            }

            float dusukKareHizi = 0f;
            for (int i = 0; i < 30; i++)
            {
                dusukKareHizi = CameraRigMath.AdvanceBlend(dusukKareHizi, 1f, 4f, 1f / 30f);
            }

            Assert.AreEqual(yuksekKareHizi, dusukKareHizi, 0.02f,
                "Aynı gerçek süre, aynı geçiş oranı vermeli.");
        }
    }
}
