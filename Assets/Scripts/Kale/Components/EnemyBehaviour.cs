using Unity.Entities;
using Unity.Mathematics;

namespace SonDirenis.Kale
{
    /// <summary>Düşmanın hareket ayarları.</summary>
    public struct EnemyMovementConfig : IComponentData
    {
        public float MoveSpeed;

        /// <summary>
        /// Bir ara noktaya bu kadar yaklaşınca "vardım" sayılır (metre).
        /// Sıfır olamaz: kayan nokta aritmetiğinde tam eşitlik yakalanmaz, düşman
        /// noktanın etrafında titrer.
        /// </summary>
        public float WaypointTolerance;
    }

    /// <summary>Düşmanın saldırı ayarları.</summary>
    public struct EnemyAttackConfig : IComponentData
    {
        /// <summary>Bu mesafeye girince durup vurmaya başlar (metre).</summary>
        public float Range;

        /// <summary>İki vuruş arası süre (saniye).</summary>
        public float Interval;

        public float Damage;
    }

    /// <summary>Düşmanın saldırı durumu (denge verisinden ayrı).</summary>
    public struct EnemyAttackState : IComponentData
    {
        public float Cooldown;
    }

    /// <summary>
    /// Düşmanın kolidor üzerindeki ilerlemesi.
    ///
    /// Docs/Mekanikler.md: düşmanlar bir kolidordan Ana Kule'ye yürür. Ara noktalar
    /// (waypoint) tekil bir <see cref="LaneWaypoint"/> buffer'ında; her düşman sadece
    /// "kaçıncı noktadayım" bilgisini taşıyor — yol verisi düşman başına kopyalanmıyor.
    /// </summary>
    public struct EnemyPathProgress : IComponentData
    {
        /// <summary>Sıradaki ara noktanın indeksi. Yol bitince buffer uzunluğuna eşitlenir.</summary>
        public int NextWaypoint;
    }

    /// <summary>
    /// Kolidorun ara noktaları. Tekil bir entity'de buffer olarak durur.
    ///
    /// Gerçek bir pathfinding (NavMesh/A*) yerine elle konmuş ara noktalar seçildi:
    /// oyun tek lane'li bir kolidor üzerinde geçiyor (Mekanikler.md → demo kapsamı),
    /// dolayısıyla yol arama problemi yok — yol zaten sabit ve tasarımcının çizdiği şey.
    /// 100+ düşmanda her birine pathfinding koşturmak da saf israf olurdu.
    /// </summary>
    [InternalBufferCapacity(8)]
    public struct LaneWaypoint : IBufferElementData
    {
        public float3 Position;
    }

    /// <summary>Kolidoru taşıyan tekil entity'nin etiketi.</summary>
    public struct LanePathTag : IComponentData
    {
    }
}
