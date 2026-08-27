using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace SonDirenis.Kale.Authoring
{
    /// <summary>
    /// Dalga döngüsünün ve run-içi ekonominin tekil (singleton) sahibi. Sahnede TEK bir
    /// GameObject'te bulunmalı.
    /// TODO(denge): tüm sayılar placeholder.
    /// </summary>
    [DisallowMultipleComponent]
    public class WaveDirectorAuthoring : MonoBehaviour
    {
        [Header("Dalga döngüsü")]
        [Tooltip("Dinlenme Turu süresi (saniye).")]
        [Min(0.1f)] public float RestDuration = 20f;

        [Tooltip("Her Dinlenme Turu'nda çıkan kart sayısı.")]
        [Range(1, 4)] public int CardsPerRest = 3;

        [Tooltip("Kart çekilişinin tohumu. Sabit tutmak tekrarlanabilir test sağlar.")]
        public uint RandomSeed = 1;

        [Header("Dalga spawn'ı")]
        [Tooltip("Düşman prefab'ı. Üzerinde EnemyAuthoring olmalı.")]
        public GameObject EnemyPrefab;

        [Tooltip("Birinci dalgadaki düşman sayısı.")]
        [Min(0)] public int BaseEnemyCount = 8;

        [Tooltip("Her dalgada eklenen düşman sayısı — 'sonraki dalga daha zor'.")]
        [Min(0)] public int EnemyCountGrowthPerWave = 3;

        [Tooltip("İki spawn arası süre (saniye).")]
        [Min(0.01f)] public float SpawnInterval = 0.6f;

        [Tooltip("Düşmanların doğduğu nokta (dünya uzayı).")]
        public Vector3 SpawnPoint = new Vector3(0f, 0f, 40f);

        [Tooltip("Spawn noktası etrafındaki saçılma yarıçapı — üst üste doğmasınlar.")]
        [Min(0f)] public float SpawnScatter = 1.5f;

        [Header("Kule prefab'ları (kart tipinden kuleye eşleme)")]
        public GameObject ArcherTowerPrefab;
        public GameObject EchoTowerPrefab;
        public GameObject WhipTowerPrefab;
        public GameObject FlameTowerPrefab;

        [Header("Başlangıç parası (run-içi)")]
        [Tooltip("Run başında elde olan para. Sadece kule satın almaya yarar.")]
        [Min(0)] public int StartingMoney = 100;

        [Header("Öldürme ödülleri")]
        [Tooltip("Öldürme başına para (kim öldürürse öldürsün).")]
        [Min(0)] public int MoneyPerKill = 4;

        [Tooltip("Hero'nun öldürdüğü düşman başına KALICI hero puanı.")]
        [Min(0)] public int HeroPointPerKill = 1;

        [Tooltip("Kulelerin öldürdüğü düşman başına KALICI kule puanı.")]
        [Min(0)] public int TowerPointPerKill = 1;

        // NOT: Kalıcı puanların BAŞLANGIÇ değeri burada YOK ve olmamalı —
        // onların kaynağı sahne değil, disk (MetaPersistenceSystem yükler).
    }

    public class WaveDirectorBaker : Baker<WaveDirectorAuthoring>
    {
        public override void Bake(WaveDirectorAuthoring authoring)
        {
            Entity yonetici = GetEntity(TransformUsageFlags.None);

            AddComponent(yonetici, new WaveState
            {
                Phase = WavePhase.Wave,
                WaveIndex = 1,
                PhaseElapsed = 0f,
                SpawnedThisWave = 0,

                // Tam nitelenmiş: bu dosya UnityEngine'i de kullanıyor, "Random" iki
                // namespace'te birden var.
                // Tohum 0 geçersiz (Unity.Mathematics.Random bunu kabul etmez).
                Rng = new Unity.Mathematics.Random(math.max(1u, authoring.RandomSeed)),
            });

            AddComponent(yonetici, new WaveConfig
            {
                RestDuration = authoring.RestDuration,
                CardsPerRest = authoring.CardsPerRest,
            });

            AddComponent(yonetici, new RunEconomy
            {
                Money = authoring.StartingMoney,
            });

            AddComponent(yonetici, new RewardConfig
            {
                MoneyPerKill = authoring.MoneyPerKill,
                HeroPointPerKill = authoring.HeroPointPerKill,
                TowerPointPerKill = authoring.TowerPointPerKill,
            });

            AddComponent(yonetici, new WaveSpawnerConfig
            {
                EnemyPrefab = GetEntity(authoring.EnemyPrefab, TransformUsageFlags.Dynamic),
                BaseCount = authoring.BaseEnemyCount,
                CountGrowthPerWave = authoring.EnemyCountGrowthPerWave,
                SpawnInterval = authoring.SpawnInterval,
                SpawnPoint = authoring.SpawnPoint,
                SpawnScatter = authoring.SpawnScatter,
            });
            AddComponent(yonetici, new WaveSpawnerState());

            if (authoring.EnemyPrefab == null)
            {
                Debug.LogWarning(
                    $"[{authoring.name}] EnemyPrefab atanmamış; hiç düşman doğmayacak " +
                    "ve dalga hiç bitmeyecek.", authoring);
            }

            AddComponent(yonetici, new TowerPrefabSet
            {
                Archer = GetEntity(authoring.ArcherTowerPrefab, TransformUsageFlags.Dynamic),
                Echo = GetEntity(authoring.EchoTowerPrefab, TransformUsageFlags.Dynamic),
                Whip = GetEntity(authoring.WhipTowerPrefab, TransformUsageFlags.Dynamic),
                Flame = GetEntity(authoring.FlameTowerPrefab, TransformUsageFlags.Dynamic),
            });

            AddBuffer<OfferedCard>(yonetici);
            AddBuffer<PurchaseCardRequest>(yonetici);
        }
    }
}
