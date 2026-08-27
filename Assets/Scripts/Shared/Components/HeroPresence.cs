using Unity.Entities;

namespace SonDirenis.Shared
{
    /// <summary>
    /// Hero etiketi.
    ///
    /// NEDEN SHARED'DA: Kale tarafındaki düşman hedefleme sistemi Hero'nun sahada olup
    /// olmadığını bilmek zorunda, ama Kale assembly'si Hero assembly'sine referans
    /// VEREMEZ (mimari sınır derleyiciyle uygulanıyor — Docs/Mimari.md). İki tarafın da
    /// okuduğu bayraklar Shared'a ait; Hero'nun kendine özel şeyleri (girdi, kombo,
    /// sıçrama) Hero assembly'sinde kalıyor.
    /// </summary>
    public struct HeroTag : IComponentData
    {
    }

    /// <summary>
    /// Hero sahada mı?
    ///
    /// Docs/Mimari.md → "Mod Mimarisi": mod ayrı bir SystemGroup değil, sistemlerin
    /// okuduğu bir bayrak. Kale simülasyonu Hero sahadayken de aynen sürüyor; değişen
    /// tek şey oyuncunun kontrol ettiği şey ve düşmanların kimi hedeflediği.
    ///
    /// Enableable: Hero'yu geri çağırmak entity'yi yok etmek değil, bu bayrağı kapatmak.
    /// </summary>
    public struct HeroDeployedTag : IComponentData, IEnableableComponent
    {
    }

    /// <summary>
    /// Ana Kule. Düşmanların Hero sahada değilken saldırdığı sabit hedef.
    ///
    /// Yerleştirilebilir kulelerde bu etiket YOK — düşmanlar onları hiç hedeflemez,
    /// yanlarından geçip gider (Docs/Mekanikler.md → Hedefleme / Kolidor Modeli).
    /// </summary>
    public struct MainTowerTag : IComponentData
    {
    }
}
