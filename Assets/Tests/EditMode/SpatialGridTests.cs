using System.Diagnostics;
using NUnit.Framework;
using SonDirenis.Kale;
using SonDirenis.Kale.Systems;
using SonDirenis.Shared;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace SonDirenis.Tests.EditMode
{
    /// <summary>
    /// Uzamsal ızgara ve ızgara tabanlı hedefleme.
    ///
    /// En değerli test <see cref="IzgaraKabaTaramaylaAyniSonucuVerir"/>: rastgele
    /// düzenlerde ızgara sonucu ile kaba taramayı karşılaştırıyor. Optimizasyonun
    /// tek kabul kriteri budur — hızlı ama yanlış bir hedefleme, yavaş ve doğru
    /// olandan kötüdür.
    /// </summary>
    public class SpatialGridTests
    {
        private World _dunya;
        private EntityManager _em;

        [SetUp]
        public void Kur()
        {
            _dunya = new World("IzgaraTestDunyasi");
            _em = _dunya.EntityManager;

            var grup = _dunya.GetOrCreateSystemManaged<SimulationSystemGroup>();
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<EnemySpatialGridSystem>());
            grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<TowerTargetingSystem>());
            grup.SortSystems();
        }

        [TearDown]
        public void Yikim()
        {
            _dunya.Dispose();
        }

        private void Ilerlet(int kare = 1, float dt = 0.05f)
        {
            var grup = _dunya.GetExistingSystemManaged<SimulationSystemGroup>();
            for (int i = 0; i < kare; i++)
            {
                _dunya.SetTime(new Unity.Core.TimeData(_dunya.Time.ElapsedTime + dt, dt));
                grup.Update();
            }
        }

        private Entity DusmanOlustur(float3 konum, bool gizli = false)
        {
            Entity dusman = _em.CreateEntity(
                typeof(EnemyTag), typeof(LocalTransform), typeof(Health));
            _em.SetComponentData(dusman, LocalTransform.FromPosition(konum));
            _em.SetComponentData(dusman, new Health { Current = 100f, Max = 100f });

            if (gizli)
            {
                _em.AddComponent<HiddenTag>(dusman);
                _em.SetComponentEnabled<HiddenTag>(dusman, true);
            }

            return dusman;
        }

        private Entity KuleOlustur(float3 konum, float menzil)
        {
            Entity kule = _em.CreateEntity(
                typeof(TowerRange), typeof(TowerTarget), typeof(LocalTransform));
            _em.SetComponentData(kule, LocalTransform.FromPosition(konum));
            _em.SetComponentData(kule, new TowerRange { Value = menzil });
            _em.SetComponentData(kule, new TowerTarget { Value = Entity.Null });
            return kule;
        }

        private Entity Hedef(Entity kule)
        {
            return _em.GetComponentData<TowerTarget>(kule).Value;
        }

        /// <summary>Karşılaştırma ölçütü: en yakın uygun düşmanı kaba taramayla bul.</summary>
        private Entity KabaTarama(float3 kuleKonum, float menzil)
        {
            using var sorgu = _em.CreateEntityQuery(
                new EntityQueryDesc
                {
                    All = new[]
                    {
                        ComponentType.ReadOnly<EnemyTag>(),
                        ComponentType.ReadOnly<LocalTransform>(),
                    },
                    None = new[]
                    {
                        ComponentType.ReadOnly<DeadTag>(),
                        ComponentType.ReadOnly<HiddenTag>(),
                    },
                });

            var dusmanlar = sorgu.ToEntityArray(Allocator.Temp);
            var konumlar = sorgu.ToComponentDataArray<LocalTransform>(Allocator.Temp);

            float enIyi = menzil * menzil;
            Entity sonuc = Entity.Null;

            for (int i = 0; i < dusmanlar.Length; i++)
            {
                float d = math.distancesq(kuleKonum, konumlar[i].Position);
                if (d <= enIyi)
                {
                    enIyi = d;
                    sonuc = dusmanlar[i];
                }
            }

            dusmanlar.Dispose();
            konumlar.Dispose();
            return sonuc;
        }

        // --- Izgara matematiği ---

        [Test]
        public void AyniHucredekiKonumlarAyniHashiVerir()
        {
            float boy = 6f;
            int a = SpatialGridMath.Hash(new float3(1f, 0f, 1f), boy);
            int b = SpatialGridMath.Hash(new float3(5.9f, 0f, 5.9f), boy);

            Assert.AreEqual(a, b, "Aynı hücrenin içindeki iki nokta aynı kovaya düşmeli.");
        }

        [Test]
        public void FarkliHucrelerFarkliHashVerir()
        {
            float boy = 6f;
            int a = SpatialGridMath.Hash(new float3(1f, 0f, 1f), boy);
            int b = SpatialGridMath.Hash(new float3(7f, 0f, 1f), boy);

            Assert.AreNotEqual(a, b);
        }

        [Test]
        public void NegatifKoordinatlarDogruHucreyeDuser()
        {
            // (int) dönüşümü sıfıra doğru kırpar; floor kullanılmazsa -0.5 ve +0.5
            // aynı hücreye düşer ve ızgara sıfır çevresinde bozulur.
            float boy = 6f;
            int2 negatif = SpatialGridMath.Cell(new float3(-1f, 0f, -1f), boy);
            int2 pozitif = SpatialGridMath.Cell(new float3(1f, 0f, 1f), boy);

            Assert.AreEqual(new int2(-1, -1), negatif);
            Assert.AreEqual(new int2(0, 0), pozitif);
        }

        // --- Hedefleme doğruluğu ---

        [Test]
        public void MenzildekiDusmanaKilitlenir()
        {
            Entity kule = KuleOlustur(float3.zero, 20f);
            Entity dusman = DusmanOlustur(new float3(5f, 0f, 0f));

            Ilerlet();

            Assert.AreEqual(dusman, Hedef(kule));
        }

        [Test]
        public void MenzilDisindakiDusmanaKilitlenmez()
        {
            Entity kule = KuleOlustur(float3.zero, 10f);
            DusmanOlustur(new float3(50f, 0f, 0f));

            Ilerlet();

            Assert.AreEqual(Entity.Null, Hedef(kule));
        }

        [Test]
        public void HucreSinirindakiDusmanKacirilmaz()
        {
            // Izgaranın klasik hatası: sorgu yarıçapı komşu hücreye taşıyor ama o hücre
            // taranmıyor. Kule hücre sınırında, düşman komşu hücrede.
            Entity kule = KuleOlustur(new float3(5.9f, 0f, 5.9f), 5f);
            Entity dusman = DusmanOlustur(new float3(7f, 0f, 7f));

            Ilerlet();

            Assert.AreEqual(dusman, Hedef(kule), "Komşu hücredeki düşman kaçırılmamalı.");
        }

        [Test]
        public void UzakHucrelerdekiDusmanlarKarismaz()
        {
            Entity kule = KuleOlustur(float3.zero, 8f);
            Entity yakin = DusmanOlustur(new float3(3f, 0f, 0f));
            DusmanOlustur(new float3(200f, 0f, 200f));
            DusmanOlustur(new float3(-200f, 0f, -200f));

            Ilerlet();

            Assert.AreEqual(yakin, Hedef(kule));
        }

        [Test]
        public void GizliDusmanHedeflenmez()
        {
            Entity kule = KuleOlustur(float3.zero, 20f);
            Entity gizli = DusmanOlustur(new float3(2f, 0f, 0f), gizli: true);
            Entity acik = DusmanOlustur(new float3(8f, 0f, 0f));

            Ilerlet();

            Assert.AreEqual(acik, Hedef(kule),
                "Daha yakın olsa bile gizli düşman hedeflenmemeli.");
            Assert.AreNotEqual(gizli, Hedef(kule));
        }

        [Test]
        public void AcigaCikanGizliDusmanHedeflenebilir()
        {
            Entity kule = KuleOlustur(float3.zero, 20f);
            Entity gizli = DusmanOlustur(new float3(2f, 0f, 0f), gizli: true);

            Ilerlet();
            Assert.AreEqual(Entity.Null, Hedef(kule));

            _em.SetComponentEnabled<HiddenTag>(gizli, false);
            Ilerlet();

            Assert.AreEqual(gizli, Hedef(kule));
        }

        [Test]
        public void OlenDusmanIzgaradanCikar()
        {
            Entity kule = KuleOlustur(float3.zero, 20f);
            Entity dusman = DusmanOlustur(new float3(5f, 0f, 0f));

            Ilerlet();
            Assert.AreEqual(dusman, Hedef(kule));

            _em.AddComponent<DeadTag>(dusman);
            Ilerlet();

            Assert.AreEqual(Entity.Null, Hedef(kule), "Ölü düşman hedeflenmemeli.");
        }

        [Test]
        public void HareketEdenDusmanIzgaradaGuncellenir()
        {
            // Izgara her frame yeniden kuruluyor — bayat konum kalmamalı.
            Entity kule = KuleOlustur(float3.zero, 10f);
            Entity dusman = DusmanOlustur(new float3(5f, 0f, 0f));

            Ilerlet();
            Assert.AreEqual(dusman, Hedef(kule));

            _em.SetComponentData(dusman, LocalTransform.FromPosition(new float3(100f, 0f, 100f)));
            Ilerlet();

            Assert.AreEqual(Entity.Null, Hedef(kule), "Uzaklaşan düşman bırakılmalı.");
        }

        // --- Kaba taramayla denklik ---

        [Test]
        public void IzgaraKabaTaramaylaAyniSonucuVerir()
        {
            // Optimizasyonun tek kabul kriteri: hızlı ama yanlış bir hedefleme,
            // yavaş ve doğru olandan kötüdür. Rastgele düzenlerde karşılaştır.
            var rng = new Unity.Mathematics.Random(20260828u);

            for (int tur = 0; tur < 25; tur++)
            {
                // Her tur temiz bir dünya: önceki turun düşmanları karışmasın.
                _dunya.Dispose();
                _dunya = new World($"Denklik{tur}");
                _em = _dunya.EntityManager;

                var grup = _dunya.GetOrCreateSystemManaged<SimulationSystemGroup>();
                grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<EnemySpatialGridSystem>());
                grup.AddSystemToUpdateList(_dunya.GetOrCreateSystem<TowerTargetingSystem>());
                grup.SortSystems();

                int dusmanAdedi = rng.NextInt(1, 60);
                for (int i = 0; i < dusmanAdedi; i++)
                {
                    float3 konum = new float3(
                        rng.NextFloat(-60f, 60f), 0f, rng.NextFloat(-60f, 60f));
                    DusmanOlustur(konum, gizli: rng.NextFloat() < 0.2f);
                }

                float menzil = rng.NextFloat(4f, 30f);
                float3 kuleKonum = new float3(
                    rng.NextFloat(-60f, 60f), 0f, rng.NextFloat(-60f, 60f));
                Entity kule = KuleOlustur(kuleKonum, menzil);

                Ilerlet();

                Assert.AreEqual(KabaTarama(kuleKonum, menzil), Hedef(kule),
                    $"Tur {tur}: ızgara ve kaba tarama aynı hedefi vermeliydi.");
            }
        }

        // --- Ölçek ---

        [Test]
        public void YuzlerceDusmanVeCokKuleMakulSurede()
        {
            // Docs/Mekanikler.md'nin "EN BÜYÜK TEKNİK RİSK" dediği ölçek.
            // Eşik bilerek çok gevşek: amaç kesin bir hız ölçmek değil, bir
            // regresyonun (ör. yanlışlıkla kaba taramaya dönmek) fark edilmesi.
            const int dusmanAdedi = 300;
            const int kuleAdedi = 60;

            var rng = new Unity.Mathematics.Random(1234u);

            for (int i = 0; i < dusmanAdedi; i++)
            {
                DusmanOlustur(new float3(
                    rng.NextFloat(-80f, 80f), 0f, rng.NextFloat(-80f, 80f)));
            }

            for (int i = 0; i < kuleAdedi; i++)
            {
                KuleOlustur(
                    new float3(rng.NextFloat(-80f, 80f), 0f, rng.NextFloat(-80f, 80f)),
                    18f);
            }

            // Isınma (ilk kare sorgu/arketip kurulumu içeriyor).
            Ilerlet(2);

            var kronometre = Stopwatch.StartNew();
            Ilerlet(60);
            kronometre.Stop();

            double kareBasina = kronometre.Elapsed.TotalMilliseconds / 60.0;
            UnityEngine.Debug.Log(
                $"Izgara hedefleme: {dusmanAdedi} düşman × {kuleAdedi} kule → " +
                $"kare başına {kareBasina:F3} ms");

            Assert.Less(kareBasina, 8.0,
                "300 düşman + 60 kule hedeflemesi kare başına 8 ms'yi aşmamalı.");
        }
    }
}
