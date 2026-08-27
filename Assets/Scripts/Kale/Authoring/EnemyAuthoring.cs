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
        [Header("Can")]
        [Min(1f)] public float MaxHealth = 40f;

        [Header("Hareket")]
        [Min(0.01f)] public float MoveSpeed = 3f;

        [Tooltip("Ara noktaya bu kadar yaklaşınca 'vardım' sayılır (metre).")]
        [Min(0.01f)] public float WaypointTolerance = 0.5f;

        [Header("Saldırı")]
        [Tooltip("Bu mesafeye girince durup vurmaya başlar (metre).")]
        [Min(0.01f)] public float AttackRange = 1.8f;

        [Tooltip("İki vuruş arası süre (saniye).")]
        [Min(0.01f)] public float AttackInterval = 1.2f;

        [Min(0f)] public float AttackDamage = 8f;

        [Header("Hedefleme")]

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

            AddComponent(dusman, new EnemyMovementConfig
            {
                MoveSpeed = authoring.MoveSpeed,
                WaypointTolerance = authoring.WaypointTolerance,
            });
            AddComponent(dusman, new EnemyPathProgress { NextWaypoint = 0 });

            AddComponent(dusman, new EnemyAttackConfig
            {
                Range = authoring.AttackRange,
                Interval = authoring.AttackInterval,
                Damage = authoring.AttackDamage,
            });
            AddComponent(dusman, new EnemyAttackState { Cooldown = 0f });

            if (authoring.StartsHidden)
            {
                AddComponent<HiddenTag>(dusman);
                SetComponentEnabled<HiddenTag>(dusman, true);
            }
        }
    }
}
