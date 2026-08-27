using Unity.Entities;

namespace SonDirenis.Hero
{
    /// <summary>
    /// Önsezi Sıçraması — Mete Han'ın özel yeteneği.
    ///
    /// Kısa süreli aktif pencere: hızlanır + gelen saldırılardan otomatik kaçınır
    /// (i-frame). Cooldown'lu. Docs/Mekanikler.md bunu "permadeath riskini yönetmenin
    /// ANA aracı, acil durum paniği butonu" olarak tanımlıyor — yani cooldown ve süre
    /// dengesi bu oyunun ölüm hissini doğrudan belirliyor.
    ///
    /// Hero Parası ile geliştirilebilir (süre uzatma, cooldown azaltma) — o yüzden ikisi
    /// de config'te ayrı alan, sabit sayı değil.
    /// </summary>
    public struct PremonitionDashConfig : IComponentData
    {
        /// <summary>Aktif pencere süresi (saniye). Mekanikler.md: 1-2 sn.</summary>
        public float Duration;

        /// <summary>Bekleme süresi (saniye), pencere BAŞLADIĞI anda işlemeye başlar.</summary>
        public float Cooldown;

        /// <summary>Pencere boyunca hız çarpanı.</summary>
        public float SpeedMultiplier;
    }

    /// <summary>Önsezi Sıçraması'nın çalışma anı durumu.</summary>
    public struct PremonitionDashState : IComponentData
    {
        /// <summary>Aktif pencerede kalan süre. &gt; 0 ise sıçrama sürüyor.</summary>
        public float ActiveRemaining;

        /// <summary>Yeniden kullanılabilir olmaya kalan süre.</summary>
        public float CooldownRemaining;
    }
}
