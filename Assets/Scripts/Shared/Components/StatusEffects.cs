using Unity.Entities;

namespace SonDirenis.Shared
{
    /// <summary>
    /// Yavaşlatma. Hareket sistemleri hızı bu çarpanla ölçekler.
    /// Kale (Yankı Kulesi) uygular, düşman hareketi okur — ikisi de kullandığı için Shared'da.
    /// </summary>
    public struct Slowed : IComponentData
    {
        /// <summary>Hız çarpanı, 0..1. 0.4 → normalin %40'ı hızla gider.</summary>
        public float Factor;

        /// <summary>Kalan süre (saniye). Bitince <see cref="StatusExpirySystem"/> kaldırır.</summary>
        public float Remaining;
    }

    /// <summary>
    /// Gizli düşman. ETKİN (enabled) olduğu sürece düşman gizlidir: kule hedefleme
    /// sorgularına girmez, oklar içinden geçer.
    ///
    /// Enableable seçilmesi bilinçli: Yankı Kulesi düşmanı "açığa çıkardığında" component
    /// KALDIRILMIYOR, sadece devre dışı bırakılıyor. Böylece açığa çıkma süresi bitince
    /// tekrar etkinleştirmek yapısal değişiklik gerektirmiyor (arketip değişmiyor) ve
    /// hedefleme sorgusundaki WithNone bunu zaten doğru yorumluyor.
    /// </summary>
    public struct HiddenTag : IComponentData, IEnableableComponent
    {
    }

    /// <summary>
    /// Açığa çıkarılmış gizli düşmanın geri saymadığı süre. Sıfırlanınca
    /// <see cref="HiddenTag"/> yeniden etkinleşir, düşman tekrar gizlenir.
    /// </summary>
    public struct RevealTimer : IComponentData
    {
        public float Remaining;
    }
}
