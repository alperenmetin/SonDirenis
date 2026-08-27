using Unity.Entities;
using UnityEngine;

namespace SonDirenis.Kale.Authoring
{
    /// <summary>
    /// Ok prefab'ının Inspector tarafı. Buradaki değerler sadece PLACEHOLDER — okun gerçek
    /// hasarı/ömrü/temas yarıçapı atış anında onu atan okçu biriminden yazılır
    /// (<see cref="Systems.ArcherUnitFireSystem"/>). Bu bileşenin işi component'lerin
    /// prefab üzerinde VAR OLMASINI sağlamak, çünkü ECB ile Instantiate edilen entity'ye
    /// sonradan component eklenemez, sadece set edilebilir.
    /// </summary>
    [DisallowMultipleComponent]
    public class ArrowAuthoring : MonoBehaviour
    {
    }

    public class ArrowBaker : Baker<ArrowAuthoring>
    {
        public override void Bake(ArrowAuthoring authoring)
        {
            Entity ok = GetEntity(TransformUsageFlags.Dynamic);

            AddComponent(ok, new Arrow());
            AddComponent(ok, new ArrowFlight());
        }
    }
}
