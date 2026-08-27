using Unity.Entities;
using UnityEngine;

namespace SonDirenis.Kale.Authoring
{
    /// <summary>
    /// İplik Kırbacı'nın Inspector tarafı (Dokutekçiler okulu, ATTACK).
    /// TODO(denge): tüm sayılar placeholder.
    /// </summary>
    [DisallowMultipleComponent]
    public class ThreadWhipTowerAuthoring : MonoBehaviour
    {
        [Header("Hedefleme")]
        [Tooltip("Ortak TowerTargetingSystem bu menzili kullanır.")]
        [Min(0.1f)] public float Range = 14f;

        [Header("Savuruş")]
        [Min(0.01f)] public float LashInterval = 1.6f;

        [Tooltip("Kırbacın uzayabildiği azami boy (metre). Menzilden bağımsız tutuldu: " +
                 "hedef seçimi menzile, fiziksel erişim bu boya bakar.")]
        [Min(0.1f)] public float MaxLength = 14f;

        [Min(0.1f)] public float ExtendSpeed = 40f;
        [Min(0.1f)] public float RetractSpeed = 25f;

        [Header("Hasar")]
        [Min(0f)] public float Damage = 18f;

        [Tooltip("Hattın kalınlığı (metre). Büyütmek hattaki düşmanları yakalamayı kolaylaştırır.")]
        [Min(0.01f)] public float HitRadius = 0.6f;
    }

    public class ThreadWhipTowerBaker : Baker<ThreadWhipTowerAuthoring>
    {
        public override void Bake(ThreadWhipTowerAuthoring authoring)
        {
            Entity kule = GetEntity(TransformUsageFlags.Dynamic);

            AddComponent(kule, new ThreadWhipConfig
            {
                LashInterval = authoring.LashInterval,
                MaxLength = authoring.MaxLength,
                ExtendSpeed = authoring.ExtendSpeed,
                RetractSpeed = authoring.RetractSpeed,
                Damage = authoring.Damage,
                HitRadius = authoring.HitRadius,
            });

            AddComponent(kule, new ThreadWhipState { Cooldown = 0f });

            // Ortak hedefleme bileşenleri — kule tipine özel hedefleme kodu yok.
            AddComponent(kule, new TowerRange { Value = authoring.Range });
            AddComponent(kule, new TowerTarget { Value = Entity.Null });

            // Health BİLEREK yok — yerleştirilebilir kuleler hasar almaz.
        }
    }
}
