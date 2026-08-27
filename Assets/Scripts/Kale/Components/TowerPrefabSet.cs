using Unity.Entities;

namespace SonDirenis.Kale
{
    /// <summary>
    /// Kart tipinden kule prefab'ına eşleme. Tekil.
    ///
    /// Sözlük yerine dört alan: kart tipi sayısı sabit ve küçük (okul başına bir kule),
    /// hash tablosu kurmak bu boyutta saf külfet olurdu. Beşinci bir kule tipi gelirse
    /// buraya bir alan ve <see cref="Al"/>'a bir satır eklenir.
    /// </summary>
    public struct TowerPrefabSet : IComponentData
    {
        public Entity Archer;
        public Entity Echo;
        public Entity Whip;
        public Entity Flame;

        public Entity Al(TowerCardType tip)
        {
            switch (tip)
            {
                case TowerCardType.Archer: return Archer;
                case TowerCardType.Echo: return Echo;
                case TowerCardType.Whip: return Whip;
                case TowerCardType.Flame: return Flame;
                default: return Entity.Null;
            }
        }
    }

    /// <summary>Dikilmiş kulenin hangi slotta durduğu — sökme/yükseltme için.</summary>
    public struct BuiltOnSlot : IComponentData
    {
        public Entity Value;
    }
}
