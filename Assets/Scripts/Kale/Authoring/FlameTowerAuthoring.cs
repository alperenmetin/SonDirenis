using Unity.Entities;
using UnityEngine;

namespace SonDirenis.Kale.Authoring
{
    /// <summary>
    /// Alev Kulesi'nin Inspector tarafı (Doğa Dokumacıları okulu, ATTACK).
    /// TODO(denge): tüm sayılar placeholder. Özellikle TelegraphDuration oynanışın
    /// kalbinde — çok kısası kaçmayı imkânsız, çok uzunu kuleyi işe yaramaz yapar.
    /// </summary>
    [DisallowMultipleComponent]
    public class FlameTowerAuthoring : MonoBehaviour
    {
        [Header("Hedefleme")]
        [Min(0.1f)] public float Range = 16f;

        [Header("Büyü")]
        [Min(0.01f)] public float CastInterval = 2.5f;

        [Tooltip("Patlamadan önceki uyarı süresi (saniye). Düşmanın kaçma penceresi.")]
        [Min(0.05f)] public float TelegraphDuration = 0.8f;

        [Header("Patlama")]
        [Min(0.1f)] public float BurstRadius = 3.5f;

        [Tooltip("Tek seferlik, yüksek hasar — ıskalama riskinin karşılığı.")]
        [Min(0f)] public float Damage = 45f;
    }

    public class FlameTowerBaker : Baker<FlameTowerAuthoring>
    {
        public override void Bake(FlameTowerAuthoring authoring)
        {
            Entity kule = GetEntity(TransformUsageFlags.Dynamic);

            AddComponent(kule, new FlameBurstConfig
            {
                CastInterval = authoring.CastInterval,
                TelegraphDuration = authoring.TelegraphDuration,
                BurstRadius = authoring.BurstRadius,
                Damage = authoring.Damage,
            });

            AddComponent(kule, new FlameBurstState { Cooldown = 0f });

            AddComponent(kule, new TowerRange { Value = authoring.Range });
            AddComponent(kule, new TowerTarget { Value = Entity.Null });

            // Health BİLEREK yok — yerleştirilebilir kuleler hasar almaz.
        }
    }
}
