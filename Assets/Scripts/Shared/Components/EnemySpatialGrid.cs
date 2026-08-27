using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

namespace SonDirenis.Shared
{
    /// <summary>Izgaraya konmuş tek bir düşman.</summary>
    public struct EnemyGridEntry
    {
        public Entity Entity;
        public float3 Position;
    }

    /// <summary>
    /// Düşmanların uzamsal ızgarası — her frame yeniden kurulur.
    ///
    /// NEDEN VAR: Docs/Mekanikler.md 100+ eşzamanlı düşman hedefliyor ve bunu "EN BÜYÜK
    /// TEKNİK RİSK" diye işaretliyor. Kaba tarama O(kule × düşman): 50 kule × 200 düşman
    /// = frame başına 10.000 mesafe hesabı, üstelik her sistem (hedefleme, ok, kırbaç,
    /// dalga, hero vuruşu) bunu ayrı ayrı yapıyordu. Izgara ile her sorgu sadece
    /// yarıçapının değdiği hücrelere bakıyor.
    ///
    /// İKİ BOYUTLU (XZ), yükseklik yok sayılıyor: oyun düz bir kolidor üzerinde geçiyor,
    /// üçüncü eksende bölmek boş hücre üretmekten başka işe yaramazdı.
    ///
    /// Native container'ı IComponentData içinde taşımak Unity'nin kendi deseni
    /// (bkz. <c>PhysicsWorldSingleton</c>). Ömrü <see cref="EnemySpatialGridSystem"/>'e ait.
    /// </summary>
    public struct EnemySpatialGrid : IComponentData
    {
        public NativeParallelMultiHashMap<int, EnemyGridEntry> Map;

        /// <summary>Hücre kenar uzunluğu (metre).</summary>
        public float CellSize;

        /// <summary>
        /// Izgarayı OKUYAN işlerin biriktirilmiş bağımlılığı.
        ///
        /// ECS'in otomatik bağımlılık takibi component'leri izler, component'in İÇİNDEKİ
        /// native container'ı değil. Yani bu handle olmadan ızgara bir sonraki frame
        /// hâlâ okunurken temizlenebilir — gerçek bir veri yarışı (ilk yazımda tam olarak
        /// bu oldu, Unity'nin güvenlik denetimi yakaladı).
        ///
        /// Okuyan sistemler iş planladıktan sonra kendi handle'larını buraya ekliyor;
        /// <see cref="EnemySpatialGridSystem"/> haritayı yeniden yazmadan önce bekliyor.
        /// </summary>
        public JobHandle ReaderDependency;

        public bool IsCreated => Map.IsCreated;
    }

    /// <summary>
    /// Izgara hesabının saf matematiği. Hem sistem hem testler aynı fonksiyonları
    /// kullansın diye ayrı — "test kendi hash'ini yazarsa" testin değeri kalmaz.
    /// </summary>
    public static class SpatialGridMath
    {
        /// <summary>Bir dünya konumunun düştüğü hücre (XZ).</summary>
        public static int2 Cell(float3 position, float cellSize)
        {
            return new int2(
                (int)math.floor(position.x / cellSize),
                (int)math.floor(position.z / cellSize));
        }

        /// <summary>
        /// Hücre koordinatını hash'e çevirir.
        ///
        /// Büyük asal çarpanlar bilinçli: komşu hücreler (x, x+1) hash tablosunda
        /// birbirine yakın kovalara düşerse çakışma zinciri uzar ve ızgaranın bütün
        /// faydası kaybolur.
        /// </summary>
        public static int Hash(int2 cell)
        {
            unchecked
            {
                return (cell.x * 73856093) ^ (cell.y * 19349663);
            }
        }

        public static int Hash(float3 position, float cellSize)
        {
            return Hash(Cell(position, cellSize));
        }
    }
}
