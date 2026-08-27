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

        [Header("Başlangıç ekonomisi (run-içi)")]
        [Min(0)] public int StartingHeroCurrency = 0;
        [Min(0)] public int StartingTowerCurrency = 100;

        [Header("Öldürme ödülleri")]
        [Tooltip("Hero'nun bizzat öldürdüğü düşman başına Hero Parası.")]
        [Min(0)] public int HeroKillReward = 5;

        [Tooltip("Kule kaynaklı öldürme başına Kule Parası.")]
        [Min(0)] public int TowerKillReward = 3;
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
                HeroCurrency = authoring.StartingHeroCurrency,
                TowerCurrency = authoring.StartingTowerCurrency,
            });

            AddComponent(yonetici, new RewardConfig
            {
                HeroKillReward = authoring.HeroKillReward,
                TowerKillReward = authoring.TowerKillReward,
            });

            AddBuffer<OfferedCard>(yonetici);
            AddBuffer<PurchaseCardRequest>(yonetici);
        }
    }
}
