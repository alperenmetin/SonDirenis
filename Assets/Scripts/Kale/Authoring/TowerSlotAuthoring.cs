using Unity.Entities;
using UnityEngine;

namespace SonDirenis.Kale.Authoring
{
    /// <summary>
    /// Kule dikilebilecek sabit bir yer. Sahaya elle yerleştirilir; oyuncu Dinlenme
    /// Turu'nda satın aldığı kartı boş bir slota koyar.
    /// </summary>
    [DisallowMultipleComponent]
    public class TowerSlotAuthoring : MonoBehaviour
    {
    }

    public class TowerSlotBaker : Baker<TowerSlotAuthoring>
    {
        public override void Bake(TowerSlotAuthoring authoring)
        {
            Entity slot = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent(slot, new TowerSlot { Occupied = false });
        }
    }
}
