using Unity.Entities;

namespace SonDirenis.Shared
{
    /// <summary>
    /// Can. SADECE Ana Kule, Hero ve düşmanlarda bulunur.
    /// Yerleştirilebilir kulelerde bilerek YOK — düşmanlar onlara hiç saldırmıyor,
    /// dolayısıyla can verisi gereksiz (bkz. Docs/Mimari.md → "Hedefleme / Kolidor Modeli").
    /// </summary>
    public struct Health : IComponentData
    {
        public float Current;
        public float Max;
    }

    /// <summary>
    /// Canı sıfıra düşen entity'ye <see cref="DamageResolveSystem"/> tarafından eklenir.
    /// Ölümün SONUCUNU (ödül, despawn, run bitişi) bu etiketi okuyan ayrı sistemler yapar —
    /// hasar çözümleme sistemi tek sorumluluğunda kalsın.
    /// </summary>
    public struct DeadTag : IComponentData
    {
    }

    /// <summary>
    /// Öldürme kredisi. <see cref="DamageResolveSystem"/> ölüm karesinde ekler; ekonomi
    /// sistemi bunu okuyup doğru para birimine yazar.
    ///
    /// <see cref="DeadTag"/>'den ayrı tutuldu: biri "öldü mü" sorusunun cevabı, diğeri
    /// "kim öldürdü" — farklı sorular, farklı tüketiciler.
    /// </summary>
    public struct KillCredit : IComponentData
    {
        /// <summary>Öldürücü darbede Hero kaynaklı (kule dışı) hasar var mıydı.</summary>
        public bool ToHero;
    }
}
