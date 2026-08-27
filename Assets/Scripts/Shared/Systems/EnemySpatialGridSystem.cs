using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace SonDirenis.Shared
{
    /// <summary>
    /// Düşmanların uzamsal ızgarasını her frame yeniden kurar.
    ///
    /// Her frame sıfırdan kurmak, artımlı güncellemeye tercih edildi: düşmanlar zaten her
    /// frame hareket ediyor, "değişeni bul" maliyeti hepsini yeniden yazmaktan ucuz
    /// değil — üstelik artımlı yol, spawn/ölüm/gizlilik değişimlerinde senkron kalmayan
    /// bir durum daha yaratırdı.
    ///
    /// Simülasyonun EN BAŞINDA çalışır: onu okuyan tüm sistemler (hedefleme, ok teması,
    /// kırbaç, dalga, hero vuruşu) aynı frame'in verisini görsün.
    ///
    /// Izgara GİZLİ düşmanları da içerir; filtreleme okuyan tarafın işi. Yankı Kulesi'nin
    /// gizlileri görmesi gerekiyor, hedeflemenin görmemesi — tek bir ızgara ikisine de
    /// hizmet edebilsin diye.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup), OrderFirst = true)]
    public partial struct EnemySpatialGridSystem : ISystem
    {
        private EntityQuery _dusmanSorgusu;

        /// <summary>
        /// Hücre boyu. Tipik kule menzillerinin (12-25 m) altında ama düşman çapından
        /// belirgin büyük: çok küçük hücre = çok kova ve çok komşu taraması, çok büyük
        /// hücre = ızgaranın kaba taramaya dönüşmesi.
        /// TODO(denge): stres testinden sonra ölçüp ayarla.
        /// </summary>
        public const float VarsayilanHucreBoyu = 6f;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _dusmanSorgusu = SystemAPI.QueryBuilder()
                                      .WithAll<EnemyTag, LocalTransform>()
                                      .WithNone<DeadTag>()
                                      .Build();

            Entity izgara = state.EntityManager.CreateEntity(typeof(EnemySpatialGrid));
            state.EntityManager.SetComponentData(izgara, new EnemySpatialGrid
            {
                Map = new NativeParallelMultiHashMap<int, EnemyGridEntry>(
                    256, Allocator.Persistent),
                CellSize = VarsayilanHucreBoyu,
            });
        }

        [BurstCompile]
        public void OnDestroy(ref SystemState state)
        {
            if (!SystemAPI.TryGetSingleton(out EnemySpatialGrid izgara))
            {
                return;
            }

            if (izgara.Map.IsCreated)
            {
                izgara.Map.Dispose();
            }
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var izgara = SystemAPI.GetSingletonRW<EnemySpatialGrid>();

            // Okuyan işler bitmeden haritayı yeniden yazmak veri yarışı.
            izgara.ValueRO.ReaderDependency.Complete();
            izgara.ValueRW.ReaderDependency = default;

            var dusmanlar = _dusmanSorgusu.ToEntityArray(Allocator.Temp);
            var konumlar = _dusmanSorgusu.ToComponentDataArray<LocalTransform>(Allocator.Temp);

            var map = izgara.ValueRO.Map;
            map.Clear();

            // Kapasiteyi önden büyüt: dolarken büyümek yeniden hash'leme demek.
            if (map.Capacity < dusmanlar.Length)
            {
                map.Capacity = math.max(dusmanlar.Length * 2, 256);
            }

            float hucreBoyu = izgara.ValueRO.CellSize;

            for (int i = 0; i < dusmanlar.Length; i++)
            {
                float3 konum = konumlar[i].Position;
                map.Add(SpatialGridMath.Hash(konum, hucreBoyu), new EnemyGridEntry
                {
                    Entity = dusmanlar[i],
                    Position = konum,
                });
            }

            izgara.ValueRW.Map = map;

            dusmanlar.Dispose();
            konumlar.Dispose();
        }
    }
}
