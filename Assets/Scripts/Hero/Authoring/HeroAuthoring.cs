using SonDirenis.Shared;
using Unity.Entities;
using UnityEngine;

namespace SonDirenis.Hero.Authoring
{
    /// <summary>
    /// Hero'nun (Mete Han) Inspector tarafı.
    /// TODO(denge): tüm sayılar placeholder; kombo zamanlamaları özellikle his testine bağlı
    /// (Docs/Mimari.md → elle Play-mode doğrulaması bunun için var).
    /// </summary>
    [DisallowMultipleComponent]
    public class HeroAuthoring : MonoBehaviour
    {
        [Header("Can")]
        [Min(1f)] public float MaxHealth = 200f;

        [Header("Hareket")]
        [Min(0.1f)] public float MoveSpeed = 7f;

        [Tooltip("Dönüş hızı. Yüksek = daha keskin/duyarlı.")]
        [Min(0.1f)] public float TurnSpeed = 12f;

        [Tooltip("Saldırı sırasındaki hız çarpanı. 0 olsa her vuruş oyuncuyu çivilerdi.")]
        [Range(0f, 1f)] public float AttackMoveMultiplier = 0.35f;

        [Header("Kombo")]
        [Tooltip("Kombodaki vuruş sayısı (2-3).")]
        [Range(1, 5)] public int ComboSteps = 3;

        [Min(0.05f)] public float SwingDuration = 0.45f;

        [Tooltip("Vuruşun temas anı. Hazırlık penceresi okunabilirlik için şart.")]
        [Min(0f)] public float HitTime = 0.18f;

        [Min(0.1f)] public float ArcRadius = 3f;

        [Tooltip("Yayın yarı açısı (derece). 60 → önde 120 derecelik alan.")]
        [Range(5f, 180f)] public float ArcHalfAngleDegrees = 60f;

        [Min(0f)] public float Damage = 30f;

        [Tooltip("Son vuruşun hasar çarpanı — bitiriciyi ödüllendirir.")]
        [Min(1f)] public float FinisherMultiplier = 1.8f;

        [Header("Önsezi Sıçraması")]
        [Tooltip("Aktif pencere süresi (saniye). Mekanikler.md: 1-2 sn.")]
        [Min(0.05f)] public float DashDuration = 1.2f;

        [Tooltip("Bekleme süresi (saniye). Pencere BAŞLADIĞI anda işlemeye başlar.")]
        [Min(0f)] public float DashCooldown = 6f;

        [Tooltip("Pencere boyunca hız çarpanı.")]
        [Min(1f)] public float DashSpeedMultiplier = 2.2f;

        [Header("Başlangıç durumu")]
        [Tooltip("Hero oyuna sahada mı başlasın? Varsayılan Kale Modu olduğu için hayır.")]
        public bool StartDeployed = false;
    }

    public class HeroBaker : Baker<HeroAuthoring>
    {
        public override void Bake(HeroAuthoring authoring)
        {
            Entity hero = GetEntity(TransformUsageFlags.Dynamic);

            AddComponent<HeroTag>(hero);
            AddComponent(hero, new HeroInput());

            AddComponent(hero, new HeroMovementConfig
            {
                MoveSpeed = authoring.MoveSpeed,
                TurnSpeed = authoring.TurnSpeed,
                AttackMoveMultiplier = authoring.AttackMoveMultiplier,
            });

            AddComponent(hero, new HeroComboConfig
            {
                MaxSteps = authoring.ComboSteps,
                SwingDuration = authoring.SwingDuration,
                HitTime = authoring.HitTime,
                ArcRadius = authoring.ArcRadius,
                ArcHalfAngleDegrees = authoring.ArcHalfAngleDegrees,
                Damage = authoring.Damage,
                FinisherMultiplier = authoring.FinisherMultiplier,
            });

            AddComponent(hero, new HeroComboState());

            AddComponent(hero, new Health
            {
                Current = authoring.MaxHealth,
                Max = authoring.MaxHealth,
            });
            AddBuffer<IncomingDamage>(hero);

            AddComponent(hero, new PremonitionDashConfig
            {
                Duration = authoring.DashDuration,
                Cooldown = authoring.DashCooldown,
                SpeedMultiplier = authoring.DashSpeedMultiplier,
            });
            AddComponent(hero, new PremonitionDashState());

            // Dokunulmazlık penceresi kapalı başlar; Önsezi Sıçraması açıp kapatır.
            AddComponent<Invulnerable>(hero);
            SetComponentEnabled<Invulnerable>(hero, false);

            // Kendi kulelerinin ateşi Hero'ya işlemez (Docs/Mimari.md → Mod Mimarisi).
            AddComponent<ImmuneToTowerDamage>(hero);

            AddComponent<HeroDeployedTag>(hero);
            SetComponentEnabled<HeroDeployedTag>(hero, authoring.StartDeployed);
        }
    }
}
