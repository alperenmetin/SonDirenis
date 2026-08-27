using Unity.Entities;

namespace SonDirenis.Kale
{
    /// <summary>
    /// Düşmanın saldırdığı tehdit hedefi: Ana Kule ya da (sahadaysa) Hero.
    ///
    /// Yerleştirilebilir kuleler bu hedefe ASLA aday olmaz — düşmanlar yanlarından geçip
    /// gider (Docs/Mekanikler.md → Hedefleme / Kolidor Modeli). Bu yüzden hedef adayı
    /// sorgusu iki etikete sabit: <see cref="Shared.MainTowerTag"/> ve
    /// <see cref="Shared.HeroTag"/>.
    /// </summary>
    public struct EnemyTarget : IComponentData
    {
        public Entity Value;
    }

    /// <summary>
    /// Düşmanın Hero'yu Ana Kule'ye tercih etme koşulu.
    /// </summary>
    public struct EnemyAggroConfig : IComponentData
    {
        /// <summary>
        /// Hero bu mesafeden yakınsa hedef Hero olur, yoksa Ana Kule.
        ///
        /// VARSAYIM: mesafe eşiği. Mimari "belirli bir öncelik/menzil içindeyse" diyor
        /// ama sayı vermiyor. Mesafe seçildi çünkü Temel Gerilim'i doğrudan üretiyor:
        /// Hero sahaya inip düşmanın yanına gitmek zorunda, uzaktan durup dikkat
        /// çekemiyor.
        /// </summary>
        public float HeroPriorityRange;
    }
}
