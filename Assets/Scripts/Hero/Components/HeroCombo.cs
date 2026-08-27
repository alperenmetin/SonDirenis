using Unity.Entities;

namespace SonDirenis.Hero
{
    /// <summary>
    /// Yakın dövüş kombosu — Mete Han'ın temel saldırısı.
    ///
    /// Her vuruş, önündeki TÜM düşmanlara temas eden bir yay/alan (horde ölçeği için
    /// çoklu hedef şart, Docs/Mekanikler.md). Tek hedefli bir vuruş bu oyunda anlamsız.
    /// </summary>
    public struct HeroComboConfig : IComponentData
    {
        /// <summary>Kombodaki vuruş sayısı (2-3).</summary>
        public int MaxSteps;

        /// <summary>Bir vuruşun toplam süresi (saniye).</summary>
        public float SwingDuration;

        /// <summary>
        /// Vuruşun temas ANI (saniye, vuruşun başından itibaren). Sıfır değil: hazırlık
        /// (windup) penceresi olmalı ki vuruş okunabilir olsun ve düşman kaçabilsin.
        /// </summary>
        public float HitTime;

        /// <summary>Yayın yarıçapı (metre).</summary>
        public float ArcRadius;

        /// <summary>Yayın yarı açısı (derece). 60 → önde toplam 120 derecelik alan.</summary>
        public float ArcHalfAngleDegrees;

        public float Damage;

        /// <summary>Kombonun son vuruşunun hasar çarpanı — bitiriciyi ödüllendirir.</summary>
        public float FinisherMultiplier;
    }

    /// <summary>Kombonun çalışma anı durumu.</summary>
    public struct HeroComboState : IComponentData
    {
        /// <summary>0 = boşta, 1..MaxSteps = kaçıncı vuruş.</summary>
        public int Step;

        /// <summary>Bu vuruşun başından beri geçen süre (saniye).</summary>
        public float SwingElapsed;

        /// <summary>Bu vuruşun teması uygulandı mı (vuruş başına bir kez).</summary>
        public bool HitApplied;

        /// <summary>
        /// Vuruş sürerken basılan saldırı girdisi tamponlandı mı.
        ///
        /// Tamponlama olmadan oyuncunun tam vuruş bitiminde basması gerekirdi — kombo
        /// hissini bozan, "girdi yendi" şikâyeti üreten klasik hata.
        /// </summary>
        public bool QueuedNext;
    }
}
