using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace SonDirenis.Shared
{
    /// <summary>
    /// Kamerayı süren sistem. Hero sahadaysa 3. şahıs omuz, değilse yukarıdan kale bakışı;
    /// arada yumuşak geçiş.
    ///
    /// Yönetilen (<c>SystemBase</c>) olmak zorunda: Unity'nin <c>Camera</c> nesnesi ECS
    /// dışında. Mimari'nin kuralına uygun — hesabın kendisi saf
    /// (<see cref="CameraRigMath"/>), burada sadece sonucu Transform'a yazmak var.
    ///
    /// Docs/Mimari.md → "Mod Mimarisi": mod ayrı bir SystemGroup değil, okunacak bir
    /// bayrak. Bu sistem <see cref="HeroDeployedTag"/>'i okuyan tarafın somut örneği —
    /// kamera değişiyor, simülasyonda hiçbir şey durmuyor.
    /// </summary>
    [UpdateInGroup(typeof(PresentationSystemGroup))]
    public partial class CameraRigSystem : SystemBase
    {
        private Camera _kamera;

        protected override void OnCreate()
        {
            RequireForUpdate<CameraRigConfig>();
            RequireForUpdate<CameraRigState>();
        }

        protected override void OnUpdate()
        {
            if (_kamera == null)
            {
                _kamera = Camera.main;

                if (_kamera == null)
                {
                    // Sahnede MainCamera etiketli kamera yoksa sessizce hiçbir şey yapma.
                    // Her frame uyarı basmak Console'u kullanılamaz hâle getirirdi.
                    return;
                }
            }

            var ayar = SystemAPI.GetSingleton<CameraRigConfig>();
            var durum = SystemAPI.GetSingletonRW<CameraRigState>();

            float3 kaleOdak = float3.zero;
            foreach (var transform in SystemAPI.Query<RefRO<LocalTransform>>()
                                               .WithAll<MainTowerTag>())
            {
                kaleOdak = transform.ValueRO.Position;
                break;
            }

            float3 heroKonum = kaleOdak;
            quaternion heroDonus = quaternion.identity;
            bool heroSahada = false;

            foreach (var transform in SystemAPI.Query<RefRO<LocalTransform>>()
                                               .WithAll<HeroTag, HeroDeployedTag>())
            {
                heroKonum = transform.ValueRO.Position;
                heroDonus = transform.ValueRO.Rotation;
                heroSahada = true;
                break;
            }

            // Hero sahada değilken de son bilinen konumu kullanılabilsin diye ayrı sorgu:
            // geçiş sırasında Hero'nun konumu hâlâ gerekli, yoksa kamera kaleye ışınlanır.
            if (!heroSahada)
            {
                foreach (var transform in SystemAPI.Query<RefRO<LocalTransform>>()
                                                   .WithAll<HeroTag>())
                {
                    heroKonum = transform.ValueRO.Position;
                    heroDonus = transform.ValueRO.Rotation;
                    break;
                }
            }

            float dt = SystemAPI.Time.DeltaTime;
            float hedefBlend = heroSahada ? 1f : 0f;

            durum.ValueRW.Blend = durum.ValueRO.Initialized
                ? CameraRigMath.AdvanceBlend(durum.ValueRO.Blend, hedefBlend,
                                             ayar.BlendSpeed, dt)
                : hedefBlend;

            CameraRigMath.DesiredPose(ayar, durum.ValueRO.Blend, kaleOdak,
                                      heroKonum, heroDonus,
                                      out float3 konum, out quaternion donus);

            durum.ValueRW.Position = konum;
            durum.ValueRW.Rotation = donus;
            durum.ValueRW.Initialized = true;

            _kamera.transform.SetPositionAndRotation(konum, donus);
        }
    }
}
