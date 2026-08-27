using Unity.Entities;

namespace SonDirenis.Shared
{
    /// <summary>
    /// Hasarın kimden geldiği.
    ///
    /// Önce bir <c>bool FromTower</c> vardı; düşmanlar hasar vermeye başlayınca yetmedi.
    /// "Kule değil" artık "Hero" demek olmuyor (düşman da olabilir) ve öldürme kredisi
    /// yanlış hesaplanırdı — düşmanın vurduğu bir hedefin ölümü Hero'ya yazılırdı.
    /// </summary>
    public enum DamageSource : byte
    {
        /// <summary>Kule ya da kule mermisi. Dost ateşi kontrolüne takılan tek tür.</summary>
        Tower = 0,

        /// <summary>Hero'nun kendi saldırısı. Öldürme kredisi Hero'ya yazılır.</summary>
        Hero = 1,

        /// <summary>Düşman saldırısı.</summary>
        Enemy = 2,
    }

    /// <summary>
    /// Bir frame içinde hedefte biriken hasar. Hasar üreten sistemler (ok, ses dalgası,
    /// alev patlaması, iplik kırbacı, hero vuruşu, düşman saldırısı) buraya yazar;
    /// <see cref="DamageResolveSystem"/> uygular ve temizler.
    ///
    /// Mimari'deki "event/komut deseni"nin hasar tarafındaki karşılığı: hasar üreten sistem
    /// canı doğrudan değiştirmiyor, veriyi hedefin buffer'ına bırakıyor. Böylece sistemler
    /// birbirine referans vermiyor ve dost ateşi/dokunulmazlık gibi kurallar tek bir yerde
    /// uygulanıyor.
    /// </summary>
    [InternalBufferCapacity(4)]
    public struct IncomingDamage : IBufferElementData
    {
        public float Amount;

        /// <summary>Hasarı üreten entity (ok, kule, hero, düşman).</summary>
        public Entity Origin;

        public DamageSource Kind;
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
