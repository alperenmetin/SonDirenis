using Unity.Entities;
using UnityEngine;

namespace SonDirenis.Kale.Authoring
{
    /// <summary>
    /// Yankı Kulesi'nin Inspector tarafı (Dinleyiciler okulu, SUP).
    /// TODO(denge): tüm sayılar placeholder.
    /// </summary>
    [DisallowMultipleComponent]
    public class EchoTowerAuthoring : MonoBehaviour
    {
        [Header("Dalga")]
        [Tooltip("İki dalga arası süre (saniye).")]
        [Min(0.01f)] public float PulseInterval = 3f;

        [Tooltip("Dalganın söndüğü yarıçap (metre).")]
        [Min(0.1f)] public float MaxRadius = 12f;

        [Tooltip("Genişleme hızı (m/s). Düşük olması düşmanın kaçabilmesini sağlar.")]
        [Min(0.1f)] public float ExpandSpeed = 8f;

        [Header("Hasar")]
        [Tooltip("Dalganın ön kenarının temas ettiği düşmana verdiği hasar. " +
                 "Dalga başına düşman başına bir kez uygulanır.")]
        [Min(0f)] public float Damage = 12f;

        [Header("Destek etkileri")]
        [Tooltip("Hız çarpanı. 0.4 → düşman normalin %40'ı hızla gider.")]
        [Range(0.05f, 1f)] public float SlowFactor = 0.4f;

        [Min(0f)] public float SlowDuration = 2.5f;

        [Tooltip("Gizli düşmanın ne kadar süre açıkta kalacağı (saniye).")]
        [Min(0f)] public float RevealDuration = 4f;
    }

    public class EchoTowerBaker : Baker<EchoTowerAuthoring>
    {
        public override void Bake(EchoTowerAuthoring authoring)
        {
            Entity kule = GetEntity(TransformUsageFlags.Dynamic);

            AddComponent(kule, new EchoPulseConfig
            {
                PulseInterval = authoring.PulseInterval,
                MaxRadius = authoring.MaxRadius,
                ExpandSpeed = authoring.ExpandSpeed,
                Damage = authoring.Damage,
                SlowFactor = authoring.SlowFactor,
                SlowDuration = authoring.SlowDuration,
                RevealDuration = authoring.RevealDuration,
            });

            // İlk dalga hemen çıksın.
            AddComponent(kule, new EchoPulseState { Cooldown = 0f });

            // Health BİLEREK yok — yerleştirilebilir kuleler hasar almaz.
        }
    }
}
