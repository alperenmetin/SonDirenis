using Unity.Entities;

namespace SonDirenis.Shared
{
    /// <summary>
    /// Bir frame içinde hedefte biriken hasar. Hasar üreten sistemler (ok, alev patlaması,
    /// iplik kırbacı, hero vuruşu) buraya yazar; <see cref="DamageResolveSystem"/> uygular
    /// ve temizler.
    ///
    /// Mimari'deki "event/komut deseni"nin hasar tarafındaki karşılığı: hasar üreten sistem
    /// canı doğrudan değiştirmiyor, veriyi hedefin buffer'ına bırakıyor. Böylece sistemler
    /// birbirine referans vermiyor ve dost ateşi/zırh gibi kurallar tek bir yerde uygulanıyor.
    /// </summary>
    [InternalBufferCapacity(4)]
    public struct IncomingDamage : IBufferElementData
    {
        public float Amount;

        /// <summary>Hasarı üreten entity (ok, kule, hero). Şimdilik sadece teşhis/log için.</summary>
        public Entity Source;

        /// <summary>
        /// Kaynak bir kule/kule mermisi mi? Hero'ya dost ateşi geçirmemek için gerekli
        /// (bkz. Docs/Mimari.md → "Mod Mimarisi", dost ateşine bağışıklık).
        /// </summary>
        public bool FromTower;
    }

    /// <summary>
    /// Bu entity kule kaynaklı hasardan etkilenmez. Hero'da bulunur.
    ///
    /// VARSAYIM (Docs/Mekanikler.md'de açık soru olarak duruyor: "Hero kendi kulesinin ok
    /// hattına girerse friendly fire olur mu?"): hayır, olmaz. Mekanikler dokümanının kendi
    /// varsayımı da bu yönde. Değişirse tek yapılacak bu etiketi Hero'dan kaldırmak.
    /// </summary>
    public struct ImmuneToTowerDamage : IComponentData
    {
    }
}
