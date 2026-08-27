using Unity.Entities;

namespace SonDirenis.Kale
{
    /// <summary>
    /// Run-içi ekonomi. İKİSİ DE run-içi (Docs/Mimari.md → "Run-İçi Ekonomi vs. Kalıcı
    /// Meta-İlerleme" bölümündeki düzeltme: "kule kalıcı / hero geçici" YANLIŞTI).
    ///
    /// Bu yüzden ikisi de normal bir runtime singleton'da duruyor, kalıcı save yapısında
    /// değil. Meta-ilerleme katmanı ayrı ve henüz tasarlanmadı.
    /// </summary>
    public struct RunEconomy : IComponentData
    {
        /// <summary>Hero'yu geliştirmek/yeni hero açmak için. Hero ölürse kaybolur.</summary>
        public int HeroCurrency;

        /// <summary>Kule inşa/yükseltme için. Ölümden etkilenip etkilenmediği TBD.</summary>
        public int TowerCurrency;
    }

    /// <summary>
    /// Öldürme ödülleri.
    ///
    /// VARSAYIM (Docs/Mekanikler.md kazanım kaynağını TBD bırakıyor, placeholder olarak
    /// bunu öneriyor): Hero'nun bizzat öldürdükleri → Hero Parası, diğer her öldürme
    /// (kule kaynaklı) → Kule Parası. TODO(denge): miktarlar tamamen placeholder.
    /// </summary>
    public struct RewardConfig : IComponentData
    {
        public int HeroKillReward;
        public int TowerKillReward;
    }
}
