using Unity.Entities;

namespace SonDirenis.Kale
{
    /// <summary>Kart olarak çıkabilen kule tipleri — okul başına bir tane.</summary>
    public enum TowerCardType : byte
    {
        /// <summary>Gerilim Okçuları (Aşkın Dokuyucular).</summary>
        Archer = 0,

        /// <summary>Yankı Kulesi (Dinleyiciler).</summary>
        Echo = 1,

        /// <summary>İplik Kırbacı (Dokutekçiler).</summary>
        Whip = 2,

        /// <summary>Alev Kulesi (Doğa Dokumacıları).</summary>
        Flame = 3,
    }

    /// <summary>
    /// Dinlenme Turu'nda çıkan bir kart. Tekil durum entity'sinde buffer olarak durur.
    ///
    /// Oyuncu istediği kuleyi doğrudan seçemez, sadece gelen kartlardan alır
    /// (Docs/Mekanikler.md) — kart listesi bu yüzden bir "mağaza" değil, faz başında
    /// çekilip faz sonunda atılan geçici bir el.
    /// </summary>
    [InternalBufferCapacity(4)]
    public struct OfferedCard : IBufferElementData
    {
        public TowerCardType Type;
        public int Cost;

        /// <summary>Satın alındı mı — aynı kart iki kez kullanılamaz.</summary>
        public bool Purchased;
    }

    /// <summary>
    /// Satın alma isteği. UI yazar, <see cref="Systems.TowerPurchaseSystem"/> işler ve
    /// temizler.
    ///
    /// Doğrudan çağrı yerine kuyruk kullanılması bilinçli (Docs/Mimari.md → event/komut
    /// deseni): UI ekonomi kurallarını bilmek zorunda kalmıyor, tek doğrulama noktası
    /// satın alma sisteminde kalıyor.
    /// </summary>
    [InternalBufferCapacity(2)]
    public struct PurchaseCardRequest : IBufferElementData
    {
        /// <summary>Kaçıncı kart (teklif buffer'ındaki indeks).</summary>
        public int CardIndex;

        /// <summary>Kulenin dikileceği boş slot.</summary>
        public Entity Slot;
    }

    /// <summary>
    /// Kule dikilebilecek sabit bir yer. Sahada önceden yerleştirilir.
    /// </summary>
    public struct TowerSlot : IComponentData
    {
        public bool Occupied;

        /// <summary>Doluysa hangi kule dikildi.</summary>
        public TowerCardType Built;
    }

    /// <summary>
    /// Slotta kule dikilmesi gerektiğini bildirir. Gerçek kule entity'sini üretecek sistem
    /// henüz yok (kule prefab'ları Editor'de authoring edilmeli) — bu etiket satın alma
    /// mantığı ile görselleştirme arasındaki dikişi şimdiden ayırıyor.
    /// </summary>
    public struct TowerBuildPending : IComponentData
    {
        public TowerCardType Type;
    }
}
