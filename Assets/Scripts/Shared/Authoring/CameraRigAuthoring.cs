using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace SonDirenis.Shared.Authoring
{
    /// <summary>
    /// Kamera ayarları. Sahnede TEK bir GameObject'te bulunmalı.
    ///
    /// Kameranın KENDİSİ burada değil — sistem <c>Camera.main</c>'i sürüyor. Yani sahnede
    /// MainCamera etiketli normal bir kamera olması yeterli, ona ayrıca bir bileşen
    /// eklemeye gerek yok.
    ///
    /// TODO(denge): açılar/mesafeler placeholder, his testi gerekiyor.
    /// </summary>
    [DisallowMultipleComponent]
    public class CameraRigAuthoring : MonoBehaviour
    {
        [Header("Kale Modu (yukarıdan bakış)")]
        [Tooltip("Ana Kule'ye göre kamera ofseti (dünya uzayı).")]
        public Vector3 CastleOffset = new Vector3(0f, 28f, -18f);

        [Tooltip("Aşağı bakma açısı (derece).")]
        [Range(0f, 89f)] public float CastlePitch = 55f;

        [Header("Hero Modu (3. şahıs omuz)")]
        [Tooltip("Hero'ya göre ofset, HERO'NUN yerel uzayında. Z negatif = arkada.")]
        public Vector3 HeroOffset = new Vector3(0.8f, 2.2f, -4.5f);

        [Range(-30f, 60f)] public float HeroPitch = 12f;

        [Header("Mod geçişi")]
        [Tooltip("Geçiş hızı (1/saniye). Mekanikler.md: geçiş 'sadece basit bir animasyon'.")]
        [Min(0.1f)] public float BlendSpeed = 4f;
    }

    public class CameraRigBaker : Baker<CameraRigAuthoring>
    {
        public override void Bake(CameraRigAuthoring authoring)
        {
            Entity rig = GetEntity(TransformUsageFlags.None);

            AddComponent(rig, new CameraRigConfig
            {
                CastleOffset = (float3)authoring.CastleOffset,
                CastlePitchDegrees = authoring.CastlePitch,
                HeroOffset = (float3)authoring.HeroOffset,
                HeroPitchDegrees = authoring.HeroPitch,
                BlendSpeed = authoring.BlendSpeed,
            });

            AddComponent(rig, new CameraRigState
            {
                Blend = 0f,
                Initialized = false,
            });
        }
    }
}
