using Unity.Entities;
using Unity.Mathematics;

namespace SonDirenis.Kale
{
    /// <summary>
    /// Dalga döngüsünün fazı. Docs/Mekanikler.md → Dalga &amp; Dinlenme Yapısı.
    ///
    /// DİKKAT: Bu, Kale Modu / Hero Modu ile AYNI ŞEY DEĞİL. İkisi dik eksenler:
    /// oyuncu Hero'yla sahadayken de dalga fazı sürebilir. Kule inşası ikisinin
    /// KESİŞİMİNİ gerektiriyor (Kale Modu VE Dinlenme Turu).
    /// </summary>
    public enum WavePhase : byte
    {
        /// <summary>Düşmanlar geliyor, gerçek zamanlı baskı.</summary>
        Wave = 0,

        /// <summary>Dalga bitti; kart çıkar, kule kurulabilir, baskı yok.</summary>
        Rest = 1,
    }

    /// <summary>
    /// Dalga döngüsünün tekil (singleton) durumu.
    /// </summary>
    public struct WaveState : IComponentData
    {
        public WavePhase Phase;

        /// <summary>Kaçıncı dalga (1-tabanlı).</summary>
        public int WaveIndex;

        /// <summary>İçinde bulunulan fazda geçen süre (saniye).</summary>
        public float PhaseElapsed;

        /// <summary>
        /// Bu dalgada spawn edilmiş düşman sayısı. Dalganın BİTTİĞİNE karar vermek için
        /// gerekli: sadece "sahada düşman yok" yeterli değil, dalga daha başlamamış da
        /// olabilir. Spawn sistemi (henüz yazılmadı) bunu artırır.
        /// </summary>
        public int SpawnedThisWave;

        /// <summary>Kart çekilişinin rastgelelik durumu — tekrarlanabilir olsun diye burada.</summary>
        public Random Rng;
    }

    /// <summary>Dalga döngüsünün denge ayarları.</summary>
    public struct WaveConfig : IComponentData
    {
        /// <summary>Dinlenme Turu süresi (saniye).</summary>
        public float RestDuration;

        /// <summary>Her Dinlenme Turu'nda çıkan kart sayısı (3-4).</summary>
        public int CardsPerRest;
    }
}
