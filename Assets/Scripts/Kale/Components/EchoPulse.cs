using Unity.Entities;

namespace SonDirenis.Kale
{
    /// <summary>
    /// Yankı Kulesi (Dinleyiciler okulu) — SUP tipi.
    ///
    /// HASAR VERMEZ. Bu satır bilerek büyük yazıldı: Mimari dokümanının ilk taslağında
    /// yanlış yazılmıştı, sonra düzeltildi. Etkisi sadece yavaşlatma + gizli düşmanı
    /// açığa çıkarma (Docs/Mekanikler.md → Yerleştirilebilir Kuleler tablosu).
    /// </summary>
    public struct EchoPulseConfig : IComponentData
    {
        /// <summary>İki dalga arası süre (saniye).</summary>
        public float PulseInterval;

        /// <summary>Dalganın söndüğü yarıçap (metre).</summary>
        public float MaxRadius;

        /// <summary>Dalganın genişleme hızı (m/s). Kaçmayı mümkün kılan şey bu.</summary>
        public float ExpandSpeed;

        /// <summary>Uygulanan hız çarpanı, 0..1.</summary>
        public float SlowFactor;

        public float SlowDuration;

        /// <summary>Gizli düşmanın ne kadar süre açıkta kalacağı (saniye).</summary>
        public float RevealDuration;
    }

    /// <summary>Yankı Kulesi'nin çalışma anı durumu (denge verisinden ayrı).</summary>
    public struct EchoPulseState : IComponentData
    {
        public float Cooldown;
    }

    /// <summary>
    /// Yayılmakta olan tek bir ses dalgası — gerçek, genişleyen bir halka.
    ///
    /// <see cref="PreviousRadius"/> kritik: etki, halkanın ÖN KENARININ o frame'de
    /// süpürdüğü (PreviousRadius, Radius] bandına giren düşmanlara uygulanır. Böylece
    /// her düşman dalga başına TAM BİR KEZ etkilenir — "dolu disk içindeki herkese her
    /// frame uygula" değil. Docs/Mekanikler.md: "Önden kenarı temas ettiği HER düşmana
    /// etki eder."
    /// </summary>
    public struct EchoPulse : IComponentData
    {
        public float Radius;
        public float PreviousRadius;
        public float MaxRadius;
        public float ExpandSpeed;

        public float SlowFactor;
        public float SlowDuration;
        public float RevealDuration;

        /// <summary>Dalgayı çıkaran kule.</summary>
        public Entity Source;
    }
}
