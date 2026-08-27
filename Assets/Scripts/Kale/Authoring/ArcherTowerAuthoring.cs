using Unity.Entities;
using UnityEngine;

namespace SonDirenis.Kale.Authoring
{
    /// <summary>
    /// Okçu barındıran yapıların Inspector tarafı. Ana Kule ve Gerilim Okçuları AYNI
    /// bileşeni kullanır — fark sadece buraya girilen değerlerde
    /// (Docs/Mimari.md → "Veri Odaklı Denge": denge Inspector'dan girilir, Codex'e her
    /// seferinde iş düşmez).
    ///
    /// Varsayılan değerler Ana Kule içindir. Gerilim Okçuları için önerilen başlangıç:
    /// UnitCount 2, Damage ~2.5x, FireInterval ~0.6x (Mekanikler.md → "az ama güçlendirilmiş").
    /// TODO(denge): tüm sayılar placeholder, gerçek dengeleme yapılmadı.
    /// </summary>
    [DisallowMultipleComponent]
    public class ArcherTowerAuthoring : MonoBehaviour
    {
        [Header("Okçu birimleri")]
        [Tooltip("Bağımsız okçu sayısı. Ana Kule 3 (Kule Parası ile 1→2→3), Gerilim Okçuları 2.")]
        [Min(0)] public int UnitCount = 3;

        [Tooltip("Birimlerin kule merkezine göre dizildiği halka yarıçapı (metre).")]
        [Min(0f)] public float UnitRingRadius = 1.5f;

        [Tooltip("Okların çıktığı yükseklik (metre).")]
        public float MuzzleHeight = 2f;

        [Header("Savaş değerleri")]
        [Min(0f)] public float Range = 20f;
        [Min(0f)] public float Damage = 10f;

        [Tooltip("Bir birimin iki atışı arası süre (saniye).")]
        [Min(0.01f)] public float FireInterval = 1.2f;

        [Header("Ok")]
        [Tooltip("Ok prefab'ı. Üzerinde ArrowAuthoring olmalı.")]
        public GameObject ArrowPrefab;

        [Min(0.01f)] public float ArrowSpeed = 30f;

        [Tooltip("Ok bu süre sonunda ıskalamış sayılır (saniye).")]
        [Min(0.01f)] public float ArrowLifetime = 4f;

        [Tooltip("Okun temas yarıçapı (metre). Büyütmek ıskalamayı zorlaştırır.")]
        [Min(0.01f)] public float ArrowHitRadius = 0.4f;
    }

    public class ArcherTowerBaker : Baker<ArcherTowerAuthoring>
    {
        public override void Bake(ArcherTowerAuthoring authoring)
        {
            Entity kule = GetEntity(TransformUsageFlags.Dynamic);

            if (authoring.ArrowPrefab == null)
            {
                // Çalışma anında sessizce ateş etmemektense burada söylensin —
                // Inspector'da unutulması çok kolay bir alan.
                Debug.LogWarning(
                    $"[{authoring.name}] ArcherTowerAuthoring.ArrowPrefab atanmamış; " +
                    "bu kule ok üretmeyecek.", authoring);
            }

            AddComponent(kule, new ArcherTowerConfig
            {
                UnitCount = authoring.UnitCount,
                Range = authoring.Range,
                Damage = authoring.Damage,
                FireInterval = authoring.FireInterval,
                ArrowSpeed = authoring.ArrowSpeed,
                ArrowLifetime = authoring.ArrowLifetime,
                ArrowHitRadius = authoring.ArrowHitRadius,
                ArrowPrefab = GetEntity(authoring.ArrowPrefab, TransformUsageFlags.Dynamic),
                UnitRingRadius = authoring.UnitRingRadius,
                MuzzleHeight = authoring.MuzzleHeight,
            });

            // DİKKAT: Health BİLEREK eklenmiyor. Yerleştirilebilir kuleler hiç hasar almaz
            // (Docs/Mimari.md → "Hedefleme / Kolidor Modeli"). Ana Kule'nin canı ayrı bir
            // authoring bileşeninden gelir, buradan değil.
        }
    }
}
