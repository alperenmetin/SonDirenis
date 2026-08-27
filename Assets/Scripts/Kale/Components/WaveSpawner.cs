using Unity.Entities;
using Unity.Mathematics;

namespace SonDirenis.Kale
{
    /// <summary>
    /// Dalga spawn ayarları. Dalga yöneticisi entity'sinde durur.
    /// TODO(denge): tüm sayılar placeholder.
    /// </summary>
    public struct WaveSpawnerConfig : IComponentData
    {
        /// <summary>Üretilecek düşman prefab entity'si.</summary>
        public Entity EnemyPrefab;

        /// <summary>Birinci dalgadaki düşman sayısı.</summary>
        public int BaseCount;

        /// <summary>Her dalgada eklenen düşman sayısı — "sonraki dalga daha zor".</summary>
        public int CountGrowthPerWave;

        /// <summary>İki spawn arası süre (saniye).</summary>
        public float SpawnInterval;

        public float3 SpawnPoint;

        /// <summary>Spawn noktası etrafındaki saçılma yarıçapı (metre).</summary>
        public float SpawnScatter;
    }

    /// <summary>Spawn'ın çalışma anı durumu.</summary>
    public struct WaveSpawnerState : IComponentData
    {
        /// <summary>Bu dalgada şimdiye kadar üretilen düşman sayısı.</summary>
        public int SpawnedCount;

        /// <summary>Sıradaki spawn'a kalan süre.</summary>
        public float Timer;
    }
}
