using SonDirenis.Shared;
using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace SonDirenis.Hero.Systems
{
    /// <summary>
    /// Hero'nun hareketi ve bakış yönü.
    ///
    /// NEDEN ELLE YAZILDI: Mimari <c>com.unity.charactercontroller</c>'ı başlangıç noktası
    /// olarak öneriyordu (paket kurulu, artık deneysel de değil — 1.4.5). Ama o paket
    /// Unity Physics dünyası + collider'lı prefab authoring gerektiriyor; bunlar Editor
    /// işi ve henüz yok, dolayısıyla EditMode'da doğrulanamazdı. Gece planı bu durumda
    /// "IJobEntity tabanlı elle kontrolcüye geç ve raporla, saatlerce debug etme" diyor.
    ///
    /// Sadece Hero SAHADAYKEN çalışır (HeroDeployedTag etkin). Kale Modu'nda oyuncu
    /// kaleyi yönetiyor, Hero'yu değil — Docs/Mekanikler.md: "Hero Modu: Oyuncu = Hero".
    ///
    /// Şu an: çarpışmasız, saf kinematik hareket. Zemin/duvar çarpışması prefab'lar
    /// authoring edilince <c>KinematicCharacterAspect</c>'e geçilerek eklenecek — bu
    /// sistemin girdi→istenen hız dönüşümü o zaman da aynen kullanılabilir.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial struct HeroMovementSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<HeroTag>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            float dt = SystemAPI.Time.DeltaTime;

            if (!SystemAPI.TryGetSingleton(out SkillModifiers skill))
            {
                skill = SkillModifiers.Identity;
            }

            foreach (var (transform, girdi, ayar, hero) in
                     SystemAPI.Query<RefRW<LocalTransform>, RefRO<HeroInput>,
                                     RefRO<HeroMovementConfig>>()
                              .WithAll<HeroTag, HeroDeployedTag>()
                              .WithEntityAccess())
            {
                float2 giris = girdi.ValueRO.Move;
                float girisUzunlukKare = math.lengthsq(giris);

                if (girisUzunlukKare > 1f)
                {
                    giris = math.normalize(giris);
                    girisUzunlukKare = 1f;
                }

                if (girisUzunlukKare < 1e-6f)
                {
                    continue;
                }

                float hiz = ayar.ValueRO.MoveSpeed * skill.HeroMoveSpeed;

                // Saldırı sırasında hareket kısıtlı ama sıfır değil.
                if (SystemAPI.HasComponent<HeroComboState>(hero) &&
                    SystemAPI.GetComponent<HeroComboState>(hero).Step > 0)
                {
                    hiz *= ayar.ValueRO.AttackMoveMultiplier;
                }

                // Önsezi Sıçraması penceresi: hızlanma. Saldırı kısıtlamasından SONRA
                // uygulanıyor ki sıçrama vuruş ortasında da kaçış aracı olarak işe yarasın —
                // "acil durum butonu" ancak böyle gerçek bir kaçış olur.
                if (SystemAPI.HasComponent<PremonitionDashConfig>(hero) &&
                    SystemAPI.HasComponent<PremonitionDashState>(hero) &&
                    SystemAPI.GetComponent<PremonitionDashState>(hero).ActiveRemaining > 0f)
                {
                    hiz *= SystemAPI.GetComponent<PremonitionDashConfig>(hero).SpeedMultiplier;
                }

                // Yankı Kulesi vb. yavaşlatmaları Hero'ya da işler.
                if (SystemAPI.HasComponent<Slowed>(hero))
                {
                    hiz *= SystemAPI.GetComponent<Slowed>(hero).Factor;
                }

                float3 yon = new float3(giris.x, 0f, giris.y);

                transform.ValueRW.Position += yon * (hiz * dt);

                // Gittiği yöne dönsün — 3. şahıs aksiyonda bakış yönü = vuruş yönü.
                quaternion hedefDonus = quaternion.LookRotationSafe(yon, math.up());
                transform.ValueRW.Rotation = math.slerp(
                    transform.ValueRO.Rotation,
                    hedefDonus,
                    math.saturate(ayar.ValueRO.TurnSpeed * dt));
            }
        }
    }
}
