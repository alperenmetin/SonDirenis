using Unity.Entities;

namespace SonDirenis.Kale
{
    /// <summary>
    /// Run-içi ekonomi: TEK para birimi.
    ///
    /// REVİZYON (28 Ağustos 2026, Tosbaga): Önceki modelde iki para vardı (Hero Parası +
    /// Kule Parası). Artık tek bir PARA var ve tek işi kule satın almak. Hero geliştirme
    /// para ile değil, kalıcı HERO PUANI ile yapılıyor
    /// (bkz. <see cref="Shared.MetaProgress"/>).
    ///
    /// Bu para run bitince kaybolur — kalıcı olan tek şey puanlar.
    /// </summary>
    public struct RunEconomy : IComponentData
    {
        /// <summary>Kule satın almak için kullanılan run-içi para.</summary>
        public int Money;
    }

    /// <summary>
    /// Öldürme ödülleri. Bir öldürme HEM para HEM puan verir; puanın hangi ağaca
    /// gideceğini öldürme kredisi belirler (Hero'nun öldürdüğü → hero puanı, kulelerin
    /// öldürdüğü → kule puanı).
    ///
    /// TODO(denge): miktarlar tamamen placeholder.
    /// </summary>
    public struct RewardConfig : IComponentData
    {
        /// <summary>Öldürme başına run-içi para (kim öldürürse öldürsün).</summary>
        public int MoneyPerKill;

        /// <summary>Hero'nun öldürdüğü düşman başına kalıcı hero puanı.</summary>
        public int HeroPointPerKill;

        /// <summary>Kulelerin öldürdüğü düşman başına kalıcı kule puanı.</summary>
        public int TowerPointPerKill;
    }
}
