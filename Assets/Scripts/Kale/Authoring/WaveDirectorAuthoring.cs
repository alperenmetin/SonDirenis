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

            AddBuffer<OfferedCard>(yonetici);
            AddBuffer<PurchaseCardRequest>(yonetici);
        }
    }
}
