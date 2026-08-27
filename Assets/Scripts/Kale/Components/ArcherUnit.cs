using Unity.Entities;
using Unity.Mathematics;

namespace SonDirenis.Kale
{
    /// <summary>
    /// Tek bir bağımsız okçu birimi. Ana Kule'nin okçuları VE Gerilim Okçuları kulesi
    /// aynı component + aynı sistemi kullanır, sadece değerler farklıdır
    /// (Ana Kule: çok ama sıradan / Gerilim Okçuları: az ama güçlü-hızlı).
    /// Bkz. Docs/Mimari.md → "Kule Tipi Mimarisi".
    ///
    /// Her birim KENDİ hedefini seçer: birim entity'sinin kendi <see cref="TowerRange"/>
    /// ve <see cref="TowerTarget"/> component'leri vardır, kulenin değil.
    /// </summary>
    public struct ArcherUnit : IComponentData
    {
        public float Damage;

        /// <summary>İki atış arası süre (saniye).</summary>
        public float FireInterval;
    }

    /// <summary>
    /// Okçu biriminin çalışma anı durumu. <see cref="ArcherUnit"/>'ten ayrı tutuluyor:
    /// biri denge verisi (bake edilir, değişmez), diğeri her frame yazılan durum —
    /// "Tanrı component" olmasın (Docs/Mimari.md → ECS Temel İlkeleri).
    /// </summary>
    public struct ArcherUnitState : IComponentData
    {
        /// <summary>Sıfıra inince ateş edebilir.</summary>
        public float Cooldown;
    }

    /// <summary>
    /// Okçu biriminin ok üretme parametreleri.
    /// </summary>
    public struct ArrowSpawner : IComponentData
    {
        /// <summary>Ok prefab entity'si (bake edilmiş).</summary>
        public Entity Prefab;

        public float Speed;

        /// <summary>Ok bu süre sonunda ıskalamış sayılır ve yok edilir (saniye).</summary>
        public float Lifetime;

        /// <summary>Okun temas yarıçapı — bundan yakına giren düşmana isabet eder.</summary>
        public float HitRadius;

        /// <summary>Namlu ofseti — ok birim merkezinden değil, buradan çıkar.</summary>
        public float3 MuzzleOffset;
    }
}
