using Unity.Entities;

namespace SonDirenis.Shared
{
    /// <summary>
    /// Düşman etiketi. Kale (kule hedefleme) ve Hero (yakın dövüş) tarafının İKİSİ de
    /// sorguladığı için Kale'de değil Shared'da duruyor.
    /// </summary>
    public struct EnemyTag : IComponentData
    {
    }
}
