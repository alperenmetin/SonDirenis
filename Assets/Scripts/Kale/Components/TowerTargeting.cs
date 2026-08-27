using Unity.Entities;

namespace SonDirenis.Kale
{
    /// <summary>
    /// Menzil. Ortak <see cref="Systems.TowerTargetingSystem"/> bunu okur — TÜM kule
    /// tipleri (ve Ana Kule'nin okçu birimleri) aynı component'i paylaşır.
    /// </summary>
    public struct TowerRange : IComponentData
    {
        public float Value;
    }

    /// <summary>
    /// O an kilitlenilmiş hedef. <see cref="Systems.TowerTargetingSystem"/> yazar,
    /// kule tipine özel saldırı sistemleri (okçu, alev, kırbaç, yankı) okur.
    ///
    /// Hedef yoksa <see cref="Entity.Null"/>. Okuyan sistem hedefin HÂLÂ var olduğunu
    /// doğrulamak zorunda — hedef aynı frame içinde ölmüş olabilir.
    /// </summary>
    public struct TowerTarget : IComponentData
    {
        public Entity Value;
    }
}
