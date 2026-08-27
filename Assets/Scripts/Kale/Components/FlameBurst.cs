using Unity.Entities;
using Unity.Mathematics;

namespace SonDirenis.Kale
{
    /// <summary>
    /// Alev Kulesi (Doğa Dokumacıları okulu) — ATTACK tipi.
    ///
    /// Mermi DEĞİL, doğrudan büyü: hedef bölgede telegraflı (kısa gecikmeli) tek seferlik
    /// patlama. Gecikme sırasında bölgeden kaçan düşman hasar ALMAZ
    /// (Docs/Mekanikler.md). Bu kulenin bütün oynanış değeri o kaçma penceresinde.
    /// </summary>
    public struct FlameBurstConfig : IComponentData
    {
        /// <summary>İki büyü arası süre (saniye).</summary>
        public float CastInterval;

        /// <summary>Patlamadan önceki uyarı süresi (saniye). Kaçma penceresi bu.</summary>
        public float TelegraphDuration;

        /// <summary>Patlamanın etki yarıçapı (metre).</summary>
        public float BurstRadius;

        public float Damage;
    }

    /// <summary>Alev Kulesi'nin çalışma anı durumu.</summary>
    public struct FlameBurstState : IComponentData
    {
        public float Cooldown;
    }

    /// <summary>
    /// Patlamayı bekleyen, işaretlenmiş bölge.
    ///
    /// <see cref="Center"/> büyü ANINDA kilitlenir ve bir daha güncellenmez — hedefi takip
    /// etseydi kaçmak imkânsız olurdu ve kulenin tasarım fikri yok olurdu.
    /// </summary>
    public struct FlameTelegraph : IComponentData
    {
        public float3 Center;
        public float Radius;

        /// <summary>Patlamaya kalan süre (saniye).</summary>
        public float TimeRemaining;

        /// <summary>Uyarı süresinin tamamı — görsel doluluk göstergesi için.</summary>
        public float TotalDuration;

        public float Damage;

        public Entity Source;
    }
}
