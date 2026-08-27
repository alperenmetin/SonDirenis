using Unity.Entities;
using Unity.Mathematics;

namespace SonDirenis.Kale
{
    /// <summary>
    /// Uçmakta olan gerçek bir ok. Docs/Mekanikler.md'deki kule tasarım felsefesi gereği
    /// hasar soyut bir "menzildeyse vur" hesabı değil — ok fiilen yol alır, ıskalayabilir.
    /// </summary>
    public struct Arrow : IComponentData
    {
        public float Damage;

        /// <summary>Temas yarıçapı. Bu mesafeye giren ilk düşmana isabet eder.</summary>
        public float HitRadius;

        /// <summary>Kalan ömür (saniye). Sıfırlanınca ok ıskalamış sayılır.</summary>
        public float LifeRemaining;

        /// <summary>Oku atan okçu birimi — hasar kaydında kaynak olarak taşınır.</summary>
        public Entity Source;
    }

    /// <summary>
    /// Okun hızı. <see cref="Arrow"/>'dan ayrı: biri okun kimliği/hasarı, diğeri her frame
    /// entegre edilen hareket durumu.
    ///
    /// VARSAYIM: düz hat, yerçekimsiz uçuş. Mimari "Unity Physics yörünge" diyor; balistik
    /// yay + gerçek collider, ok/düşman prefab'ları Editor'de authoring edilince eklenecek
    /// (bkz. Docs/Sabah-Raporu.md → elle yapılacaklar). Düz hat şu an EditMode'da test
    /// edilebilir olmanın bedeli, ıskalama davranışını da koruyor.
    /// </summary>
    public struct ArrowFlight : IComponentData
    {
        public float3 Velocity;
    }
}
