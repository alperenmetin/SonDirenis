using Unity.Entities;

namespace SonDirenis.Shared
{
    /// <summary>
    /// KALICI ilerleme — run'lar arası birikir, Hero ölse bile kaybolmaz.
    ///
    /// Tosbaga'nın 28 Ağustos 2026 tarihli ekonomi netleştirmesi:
    ///   PARA (run-içi, tek)  → sadece kule satın almaya yarar, run bitince gider
    ///   HERO PUANI (kalıcı)  → hero skill ağacında harcanır
    ///   KULE PUANI (kalıcı)  → kule skill ağacında harcanır
    ///
    /// Bu, Docs/Mimari.md'deki eski "Hero Parası + Kule Parası, ikisi de run-içi"
    /// modelinin yerini aldı.
    /// </summary>
    public struct MetaProgress : IComponentData
    {
        public int HeroSkillPoints;
        public int TowerSkillPoints;
    }

    /// <summary>
    /// Kalıcı ilerleme değişti, diske yazılması gerekiyor.
    ///
    /// Her değişiklikte anında dosyaya yazmak yerine bayrak kullanılıyor: bir frame'de
    /// on düşman ölürse on kez dosya açılıp kapanmasın, frame sonunda tek yazma olsun.
    /// </summary>
    public struct MetaDirty : IComponentData, IEnableableComponent
    {
    }

    /// <summary>
    /// Açılmış skill düğümü. Kalıcı ilerlemenin parçası, diske yazılır.
    /// İki ağaç (hero/kule) ortak listede tutuluyor — düğüm id'leri zaten benzersiz ve
    /// düğümün hangi ağaca ait olduğu tanım tablosunda yazıyor, kopyalamaya gerek yok.
    /// </summary>
    [InternalBufferCapacity(16)]
    public struct UnlockedSkillNode : IBufferElementData
    {
        public int NodeId;
    }
}
