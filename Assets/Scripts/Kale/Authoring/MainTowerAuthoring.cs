using SonDirenis.Shared;
using Unity.Entities;
using UnityEngine;

namespace SonDirenis.Kale.Authoring
{
    /// <summary>
    /// Ana Kule'nin Inspector tarafı.
    ///
    /// Yerleştirilebilir kulelerden iki farkı var ve ikisi de bilinçli:
    /// Health VAR (düşmanlar buraya saldırır) ve <see cref="MainTowerTag"/> VAR
    /// (hedef adayı). Okçularını ayrıca <see cref="ArcherTowerAuthoring"/> ile alır —
    /// okçu alt sistemi ortak, Ana Kule'ye özel bir kod yolu yok.
    /// </summary>
    [DisallowMultipleComponent]
    public class MainTowerAuthoring : MonoBehaviour
    {
        [Tooltip("Ana Kule düşerse run biter. TODO(denge): placeholder.")]
        [Min(1f)] public float MaxHealth = 1000f;
    }

    public class MainTowerBaker : Baker<MainTowerAuthoring>
    {
        public override void Bake(MainTowerAuthoring authoring)
        {
            Entity kule = GetEntity(TransformUsageFlags.Dynamic);

            AddComponent<MainTowerTag>(kule);
            AddComponent(kule, new Health
            {
                Current = authoring.MaxHealth,
                Max = authoring.MaxHealth,
            });
            AddBuffer<IncomingDamage>(kule);
        }
    }
}
