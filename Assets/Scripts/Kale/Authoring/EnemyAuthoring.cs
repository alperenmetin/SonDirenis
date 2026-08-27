using SonDirenis.Shared;
using Unity.Entities;
using UnityEngine;

namespace SonDirenis.Kale.Authoring
{
    /// <summary>
    /// Düşmanın Inspector tarafı.
    /// TODO(denge): tüm sayılar placeholder; demo kapsamı tek düşman tipi (chaff).
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyAuthoring : MonoBehaviour
    {
        [Min(1f)] public float MaxHealth = 40f;

        [Tooltip("Hero bu mesafeden yakınsa düşman Ana Kule yerine Hero'ya yönelir.")]
        [Min(0f)] public float HeroPriorityRange = 12f;

        [Tooltip("Gizli düşman mı? Yankı Kulesi açığa çıkarana kadar hedeflenemez.")]
        public bool StartsHidden = false;
    }

    public class EnemyBaker : Baker<EnemyAuthoring>
    {
        public override void Bake(EnemyAuthoring authoring)
        {
            Entity dusman = GetEntity(TransformUsageFlags.Dynamic);

            AddComponent<EnemyTag>(dusman);
            AddComponent(dusman, new Health
            {
                Current = authoring.MaxHealth,
                Max = authoring.MaxHealth,
            });
            AddBuffer<IncomingDamage>(dusman);

            AddComponent(dusman, new EnemyTarget { Value = Entity.Null });
            AddComponent(dusman, new EnemyAggroConfig
            {
                HeroPriorityRange = authoring.HeroPriorityRange,
            });

            if (authoring.StartsHidden)
            {
                AddComponent<HiddenTag>(dusman);
                SetComponentEnabled<HiddenTag>(dusman, true);
            }
        }
    }
}
