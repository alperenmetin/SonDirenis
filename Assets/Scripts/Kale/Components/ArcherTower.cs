using Unity.Entities;

namespace SonDirenis.Kale
{
    /// <summary>
    /// Okçu barındıran bir yapının denge verisi. Ana Kule ve Gerilim Okçuları kulesi
    /// AYNI component'i kullanır, sadece değerler farklıdır:
    ///   Ana Kule        → UnitCount 3, sıradan hasar/atış hızı
    ///   Gerilim Okçuları → UnitCount 2, yüksek hasar + hızlı atış
    ///
    /// Birimler bake sırasında DEĞİL, <see cref="Systems.ArcherTowerSpawnSystem"/> ile
    /// çalışma anında üretilir. Nedeni: yükseltme (Kule Parası ile 1→2→3 okçu) aynı yolu
    /// kullanabilsin — <see cref="ArcherTowerSpawned"/> kaldırılınca birimler yeni sayıyla
    /// yeniden kurulur, ayrı bir "yükseltme" kod yolu gerekmez.
    /// </summary>
    public struct ArcherTowerConfig : IComponentData
    {
        /// <summary>Bağımsız okçu birimi sayısı.</summary>
        public int UnitCount;

        public float Range;
        public float Damage;
        public float FireInterval;

        public float ArrowSpeed;
        public float ArrowLifetime;
        public float ArrowHitRadius;

        /// <summary>Ok prefab entity'si (bake edilmiş).</summary>
        public Entity ArrowPrefab;

        /// <summary>Birimlerin kule merkezine göre yerleştirildiği halka yarıçapı.</summary>
        public float UnitRingRadius;

        /// <summary>Namlu yüksekliği — oklar kule tabanından değil buradan çıkar.</summary>
        public float MuzzleHeight;
    }

    /// <summary>
    /// Bu kulenin okçu birimleri kuruldu. Kaldırılırsa birimler bir sonraki frame'de
    /// yeniden kurulur (okçu sayısı yükseltmesinin uygulanma yolu).
    /// </summary>
    public struct ArcherTowerSpawned : IComponentData
    {
    }

    /// <summary>
    /// Okçu biriminin hangi kuleye ait olduğu. Kule yıkılınca/yükseltilince birimleri
    /// bulmak için.
    /// </summary>
    public struct ArcherUnitOwner : IComponentData
    {
        public Entity Value;
    }
}
