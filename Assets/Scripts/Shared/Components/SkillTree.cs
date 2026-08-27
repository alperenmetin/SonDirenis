using Unity.Entities;

namespace SonDirenis.Shared
{
    /// <summary>Hangi ağaç — puanlar ayrı olduğu için düğümün ait olduğu ağaç şart.</summary>
    public enum SkillTree : byte
    {
        Hero = 0,
        Tower = 1,
    }

    /// <summary>
    /// Bir skill düğümünün ne yaptığı.
    ///
    /// Enum + tek bir <c>Value</c> alanı seçildi (düğüm başına özel kod değil): yeni bir
    /// düğüm eklemek yeni bir VERİ SATIRI olsun, yeni bir sistem/dallanma olmasın
    /// (Docs/Mimari.md → kompozisyon, veri odaklı denge). Yeni bir etki TÜRÜ gerekince
    /// buraya bir değer eklenir ve toplama sisteminde tek satır işlenir.
    /// </summary>
    public enum SkillEffect : byte
    {
        /// <summary>Hero vuruş hasarı çarpanı.</summary>
        HeroDamage = 0,

        /// <summary>Hero hareket hızı çarpanı.</summary>
        HeroMoveSpeed = 1,

        /// <summary>Hero azami canına DÜZ ekleme (çarpan değil).</summary>
        HeroMaxHealth = 2,

        /// <summary>Önsezi Sıçraması bekleme süresi AZALTMA oranı.</summary>
        DashCooldown = 3,

        /// <summary>Önsezi Sıçraması pencere süresine düz ekleme (saniye).</summary>
        DashDuration = 4,

        /// <summary>Tüm kule hasarları çarpanı.</summary>
        TowerDamage = 5,

        /// <summary>Tüm kule menzilleri çarpanı.</summary>
        TowerRange = 6,

        /// <summary>Kule atış aralığı AZALTMA oranı (yani atış hızı artışı).</summary>
        TowerFireRate = 7,

        /// <summary>Okçu kulelerine düz birim ekleme.</summary>
        ArcherUnitCount = 8,
    }

    /// <summary>
    /// Tek bir skill düğümünün tanımı. Tekil bir entity'de buffer olarak durur.
    /// </summary>
    [InternalBufferCapacity(16)]
    public struct SkillNodeDefinition : IBufferElementData
    {
        /// <summary>Benzersiz id. Kalıcı kayıtta bu id yazılıyor — SONRADAN DEĞİŞTİRME.</summary>
        public int Id;

        /// <summary>
        /// Önce açılması gereken düğümün id'si; 0 = kök düğüm (önkoşulsuz).
        /// Ağaç yapısını kuran tek alan bu — ayrı bir kenar listesi yok.
        /// </summary>
        public int PrerequisiteId;

        public SkillTree Tree;
        public SkillEffect Effect;

        /// <summary>Etkinin büyüklüğü. Çarpan etkilerinde ORAN (0.1 = %10).</summary>
        public float Value;

        /// <summary>Kaç puana mal olduğu.</summary>
        public int Cost;
    }

    /// <summary>Skill ağacı tanımlarını taşıyan tekil entity'nin etiketi.</summary>
    public struct SkillTreeTag : IComponentData
    {
    }

    /// <summary>
    /// Düğüm açma isteği. UI yazar, <see cref="SkillPurchaseSystem"/> işler ve temizler.
    /// Kule kartı satın almayla aynı desen: doğrulama tek yerde, UI kuralları bilmiyor.
    /// </summary>
    [InternalBufferCapacity(2)]
    public struct SkillPurchaseRequest : IBufferElementData
    {
        public int NodeId;
    }

    /// <summary>
    /// Açılmış tüm düğümlerin toplam etkisi — sistemlerin okuduğu tek yer.
    ///
    /// Her sistemin açılmış düğüm listesini gezip toplaması israf olurdu; toplama bir kez
    /// yapılıp burada tutuluyor (blackboard deseni, Docs/Mimari.md).
    ///
    /// ÇARPANLARIN BİRLEŞTİRİLMESİ: çarpımsal değil, TOPLAMSAL. Üç düğüm %10 hasar
    /// veriyorsa sonuç 1.30, 1.331 değil. Sebep okunabilirlik — oyuncu "üç düğüm aldım,
    /// %30 hasar" diyebilmeli; çarpımsal bileşim geç oyunda kontrolsüz patlar.
    /// </summary>
    public struct SkillModifiers : IComponentData
    {
        public float HeroDamage;
        public float HeroMoveSpeed;
        public float HeroMaxHealthBonus;

        /// <summary>Bekleme süresi çarpanı — küçüldükçe iyi.</summary>
        public float DashCooldown;

        public float DashDurationBonus;

        public float TowerDamage;
        public float TowerRange;

        /// <summary>Atış aralığı çarpanı — küçüldükçe iyi (hızlı atış).</summary>
        public float TowerFireInterval;

        public int ArcherUnitBonus;

        /// <summary>Hiçbir düğüm açılmamış hâl. Skill ağacı yoksa sistemler bunu kullanır.</summary>
        public static SkillModifiers Identity => new SkillModifiers
        {
            HeroDamage = 1f,
            HeroMoveSpeed = 1f,
            HeroMaxHealthBonus = 0f,
            DashCooldown = 1f,
            DashDurationBonus = 0f,
            TowerDamage = 1f,
            TowerRange = 1f,
            TowerFireInterval = 1f,
            ArcherUnitBonus = 0,
        };
    }
}
