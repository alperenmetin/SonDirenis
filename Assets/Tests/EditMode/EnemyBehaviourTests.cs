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
    /// Düşman davranışı: kolidor hareketi, hedefe saldırı, dalga spawn'ı.
    ///
    /// En kritik olanı <see cref="HeroSahadaysaKolidorTerkEdilir"/> — Temel Gerilim'in
    /// mekanik karşılığı, Hero'nun fiilen bir aggro mıknatısı olması.
    /// </summary>
    public class EnemyBehaviourTests
    {
        private World _dunya;
        private EntityManager _em;

        [SetUp]
        public void Kur()
        {
            _dunya = new World("DusmanTestDunyasi");
            _em = _dunya.EntityManager;

            var grup = _dunya.GetOrCreateSystemManaged<SimulationSystemGroup>();
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<WaveSpawnSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<WavePhaseSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<EnemyTargetingSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<EnemyMovementSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<EnemyAttackSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<StatusExpirySystem>());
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

        private Entity AnaKuleOlustur(float3 konum, float can = 1000f)
        {
            Entity kule = _em.CreateEntity(
                typeof(MainTowerTag), typeof(LocalTransform), typeof(Health), typeof(IncomingDamage));
            _em.SetComponentData(kule, LocalTransform.FromPosition(konum));
            _em.SetComponentData(kule, new Health { Current = can, Max = can });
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

        private Entity DusmanOlustur(float3 konum, float hiz = 5f, float saldiriMenzili = 1.8f,
                                     float saldiriHasari = 8f, float saldiriAraligi = 1f,
                                     float heroOncelikMenzili = 12f)
        {
            Entity dusman = _em.CreateEntity(
                typeof(EnemyTag), typeof(LocalTransform), typeof(Health), typeof(IncomingDamage),
                typeof(EnemyTarget), typeof(EnemyAggroConfig),
                typeof(EnemyMovementConfig), typeof(EnemyPathProgress),
                typeof(EnemyAttackConfig), typeof(EnemyAttackState));

            _em.SetComponentData(dusman, LocalTransform.FromPosition(konum));
            _em.SetComponentData(dusman, new Health { Current = 40f, Max = 40f });
            _em.SetComponentData(dusman, new EnemyAggroConfig
            {
                HeroPriorityRange = heroOncelikMenzili,
            });
            _em.SetComponentData(dusman, new EnemyMovementConfig
            {
                MoveSpeed = hiz,
                WaypointTolerance = 0.5f,
            });
            _em.SetComponentData(dusman, new EnemyAttackConfig
            {
                Range = saldiriMenzili,
                Interval = saldiriAraligi,
                Damage = saldiriHasari,
            });
            return dusman;
        }

        private void KolidorOlustur(params float3[] noktalar)
        {
            Entity yol = _em.CreateEntity(typeof(LanePathTag), typeof(LaneWaypoint));
            var buffer = _em.GetBuffer<LaneWaypoint>(yol);
            foreach (float3 n in noktalar)
            {
                buffer.Add(new LaneWaypoint { Position = n });
            }
        }

        private float3 Konum(Entity e)
        {
            return _em.GetComponentData<LocalTransform>(e).Position;
        }

        // --- Hareket ---

        [Test]
        public void DusmanAnaKuleyeDogruYurur()
        {
            AnaKuleOlustur(float3.zero);
            Entity dusman = DusmanOlustur(new float3(0f, 0f, 20f));

            float oncekiUzaklik = math.distance(Konum(dusman), float3.zero);
            Ilerlet(5);
            float sonrakiUzaklik = math.distance(Konum(dusman), float3.zero);

            Assert.Less(sonrakiUzaklik, oncekiUzaklik, "Düşman Ana Kule'ye yaklaşmalıydı.");
        }

        [Test]
        public void KolidorAraNoktalariSirayilaTakipEdilir()
        {
            // Kolidor +X'ten dolanıyor; düşman doğrudan kuleye gitmemeli.
            AnaKuleOlustur(float3.zero);
            KolidorOlustur(new float3(20f, 0f, 20f), new float3(20f, 0f, 0f));
            Entity dusman = DusmanOlustur(new float3(0f, 0f, 20f), hiz: 5f);

            Ilerlet(5);

            Assert.Greater(Konum(dusman).x, 0.5f,
                "Düşman ilk ara noktaya (+X) yönelmeliydi, doğrudan kuleye değil.");
        }

        [Test]
        public void YolBitinceAnaKuleyeYonelir()
        {
            AnaKuleOlustur(float3.zero);
            KolidorOlustur(new float3(0f, 0f, 10f));
            Entity dusman = DusmanOlustur(new float3(0f, 0f, 12f), hiz: 10f);

            Ilerlet(40);

            Assert.AreEqual(1, _em.GetComponentData<EnemyPathProgress>(dusman).NextWaypoint,
                "Ara nokta geçilmiş olmalı.");
            Assert.Less(math.distance(Konum(dusman), float3.zero), 3f,
                "Yol bitince Ana Kule'ye ulaşmalıydı.");
        }

        [Test]
        public void HeroSahadaysaKolidorTerkEdilir()
        {
            // Temel Gerilim'in mekanik karşılığı: Hero sahaya inince düşmanlar
            // planlanmış yoldan sapıp ona yöneliyor.
            AnaKuleOlustur(float3.zero);
            KolidorOlustur(new float3(20f, 0f, 20f), new float3(20f, 0f, 0f));

            // Hero düşmanın -X tarafında, kolidorun tam ters yönünde.
            HeroOlustur(new float3(-10f, 0f, 20f), sahada: true);
            Entity dusman = DusmanOlustur(new float3(0f, 0f, 20f), hiz: 5f);

            Ilerlet(5);

            Assert.Less(Konum(dusman).x, -0.5f,
                "Hero sahadayken düşman kolidoru bırakıp Hero'ya yönelmeliydi.");
        }

        [Test]
        public void SaldiriMenzilineGirinceDurur()
        {
            AnaKuleOlustur(float3.zero);
            Entity dusman = DusmanOlustur(new float3(0f, 0f, 5f), hiz: 10f, saldiriMenzili: 2f);

            Ilerlet(30);
            float3 durduguYer = Konum(dusman);

            Ilerlet(20);

            Assert.AreEqual(0f, math.distance(durduguYer, Konum(dusman)), 0.01f,
                "Menzile giren düşman yürümeyi bırakmalı.");
            Assert.Greater(math.length(Konum(dusman)), 1.5f,
                "Düşman kulenin içine girmemeli.");
        }

        [Test]
        public void YavaslatilmisDusmanDahaYavasGider()
        {
            AnaKuleOlustur(float3.zero);
            Entity normal = DusmanOlustur(new float3(0f, 0f, 30f), hiz: 5f);
            Entity yavas = DusmanOlustur(new float3(10f, 0f, 30f), hiz: 5f);
            _em.AddComponentData(yavas, new Slowed { Factor = 0.4f, Remaining = 100f });

            float3 normalBaslangic = Konum(normal);
            float3 yavasBaslangic = Konum(yavas);

            Ilerlet(5);

            float normalYol = math.distance(normalBaslangic, Konum(normal));
            float yavasYol = math.distance(yavasBaslangic, Konum(yavas));

            Assert.Less(yavasYol, normalYol,
                "Yankı Kulesi yavaşlatması düşman hareketine işlemeli.");
        }

        // --- Saldırı ---

        [Test]
        public void MenzildekiDusmanAnaKuleyeHasarVerir()
        {
            Entity kule = AnaKuleOlustur(float3.zero, can: 1000f);
            DusmanOlustur(new float3(0f, 0f, 1f), saldiriMenzili: 2f, saldiriHasari: 8f);

            Ilerlet(3);

            Assert.Less(_em.GetComponentData<Health>(kule).Current, 1000f,
                "Menzildeki düşman Ana Kule'ye vurmalıydı.");
        }

        [Test]
        public void MenzilDisindakiDusmanVurmaz()
        {
            Entity kule = AnaKuleOlustur(float3.zero, can: 1000f);
            // Hızı sıfıra yakın ki menzile giremesin.
            DusmanOlustur(new float3(0f, 0f, 50f), hiz: 0.01f, saldiriMenzili: 2f);

            Ilerlet(3);

            Assert.AreEqual(1000f, _em.GetComponentData<Health>(kule).Current, 0.001f,
                "Menzil dışındaki düşman vurmamalı.");
        }

        [Test]
        public void SaldiriCooldownaTabi()
        {
            Entity kule = AnaKuleOlustur(float3.zero, can: 1000f);
            DusmanOlustur(new float3(0f, 0f, 1f), saldiriMenzili: 2f, saldiriHasari: 8f,
                          saldiriAraligi: 100f);

            Ilerlet(20);

            Assert.AreEqual(8f, 1000f - _em.GetComponentData<Health>(kule).Current, 0.001f,
                "Cooldown uzunken tek vuruş olmalı.");
        }

        [Test]
        public void DusmanHasariHeroyaIsler()
        {
            // Hero kule hasarına bağışık ama düşman hasarına DEĞİL — bağışıklık
            // yanlışlıkla düşmanları da kapsamamalı.
            AnaKuleOlustur(new float3(0f, 0f, -50f));
            Entity hero = HeroOlustur(new float3(0f, 0f, 0f), sahada: true);
            DusmanOlustur(new float3(0f, 0f, 1f), saldiriMenzili: 2f, saldiriHasari: 8f);

            Ilerlet(3);

            Assert.Less(_em.GetComponentData<Health>(hero).Current, 200f,
                "Düşman saldırısı Hero'ya işlemeli.");
        }

        [Test]
        public void OlenDusmanSaldirmaz()
        {
            Entity kule = AnaKuleOlustur(float3.zero, can: 1000f);
            Entity dusman = DusmanOlustur(new float3(0f, 0f, 1f), saldiriMenzili: 2f);
            _em.AddComponent<DeadTag>(dusman);

            Ilerlet(5);

            Assert.AreEqual(1000f, _em.GetComponentData<Health>(kule).Current, 0.001f);
        }

        // --- Spawn ---

        private Entity YoneticiOlustur(int temelAdet, int artis, float spawnAraligi,
                                       Entity dusmanPrefabi)
        {
            Entity yonetici = _em.CreateEntity(
                typeof(WaveState), typeof(WaveConfig), typeof(OfferedCard),
                typeof(WaveSpawnerConfig), typeof(WaveSpawnerState));

            _em.SetComponentData(yonetici, new WaveState
            {
                Phase = WavePhase.Wave,
                WaveIndex = 1,
                Rng = new Unity.Mathematics.Random(99u),
            });
            _em.SetComponentData(yonetici, new WaveConfig
            {
                RestDuration = 1000f,
                CardsPerRest = 3,
            });
            _em.SetComponentData(yonetici, new WaveSpawnerConfig
            {
                EnemyPrefab = dusmanPrefabi,
                BaseCount = temelAdet,
                CountGrowthPerWave = artis,
                SpawnInterval = spawnAraligi,
                SpawnPoint = new float3(0f, 0f, 30f),
                SpawnScatter = 1f,
            });
            return yonetici;
        }

        private Entity DusmanPrefabiOlustur()
        {
            return _em.CreateEntity(
                typeof(EnemyTag), typeof(LocalTransform), typeof(Health), typeof(IncomingDamage),
                typeof(EnemyTarget), typeof(EnemyAggroConfig),
                typeof(EnemyMovementConfig), typeof(EnemyPathProgress),
                typeof(EnemyAttackConfig), typeof(EnemyAttackState), typeof(Prefab));
        }

        private int CanliDusmanSayisi()
        {
            using var sorgu = _em.CreateEntityQuery(
                new EntityQueryDesc
                {
                    All = new[] { ComponentType.ReadOnly<EnemyTag>() },
                    None = new[] { ComponentType.ReadOnly<DeadTag>() },
                });
            return sorgu.CalculateEntityCount();
        }

        [Test]
        public void DalgaFazindaDusmanUretilir()
        {
            AnaKuleOlustur(float3.zero);
            YoneticiOlustur(temelAdet: 3, artis: 0, spawnAraligi: 0.1f, DusmanPrefabiOlustur());

            Ilerlet(10, 0.1f);

            Assert.AreEqual(3, CanliDusmanSayisi(), "Dalga adedi kadar düşman doğmalıydı.");
        }

        [Test]
        public void HedefAdedeUlasilincaUretimDurur()
        {
            AnaKuleOlustur(float3.zero);
            YoneticiOlustur(temelAdet: 2, artis: 0, spawnAraligi: 0.1f, DusmanPrefabiOlustur());

            Ilerlet(50, 0.1f);

            Assert.AreEqual(2, CanliDusmanSayisi(), "Adet dolunca üretim durmalı.");
        }

        [Test]
        public void SpawnSayaciDalgaFazMakinesineBaglanir()
        {
            // Spawner ile faz makinesi arasındaki tek bağ SpawnedThisWave alanı.
            AnaKuleOlustur(float3.zero);
            Entity yonetici = YoneticiOlustur(temelAdet: 2, artis: 0, spawnAraligi: 0.1f,
                                              DusmanPrefabiOlustur());

            Ilerlet(10, 0.1f);

            Assert.AreEqual(2, _em.GetComponentData<WaveState>(yonetici).SpawnedThisWave,
                "Faz makinesinin okuduğu sayaç artmalıydı.");
        }

        [Test]
        public void SonrakiDalgaDahaCokDusmanGetirir()
        {
            AnaKuleOlustur(float3.zero);
            Entity yonetici = YoneticiOlustur(temelAdet: 2, artis: 3, spawnAraligi: 0.1f,
                                              DusmanPrefabiOlustur());

            // Dalgayı 5'e al: 2 + 3*(5-1) = 14 düşman olmalı.
            var durum = _em.GetComponentData<WaveState>(yonetici);
            durum.WaveIndex = 5;
            _em.SetComponentData(yonetici, durum);

            Ilerlet(60, 0.1f);

            Assert.AreEqual(14, CanliDusmanSayisi(),
                "Dalga numarası arttıkça düşman sayısı artmalı.");
        }

        [Test]
        public void DinlenmeTurundaDusmanUretilmez()
        {
            AnaKuleOlustur(float3.zero);
            Entity yonetici = YoneticiOlustur(temelAdet: 5, artis: 0, spawnAraligi: 0.1f,
                                              DusmanPrefabiOlustur());

            var durum = _em.GetComponentData<WaveState>(yonetici);
            durum.Phase = WavePhase.Rest;
            _em.SetComponentData(yonetici, durum);

            Ilerlet(20, 0.1f);

            Assert.AreEqual(0, CanliDusmanSayisi(),
                "Dinlenme Turu'nun tanımı zaten 'düşman/baskı yok'.");
        }

        [Test]
        public void DusmanPrefabiYoksaCokmez()
        {
            // Inspector'da prefab atamayı unutmak oyunu düşürmemeli.
            AnaKuleOlustur(float3.zero);
            YoneticiOlustur(temelAdet: 5, artis: 0, spawnAraligi: 0.1f, Entity.Null);

            Ilerlet(20, 0.1f);

            Assert.AreEqual(0, CanliDusmanSayisi());
        }
    }
}
