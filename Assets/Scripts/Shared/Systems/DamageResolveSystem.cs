using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace SonDirenis.Shared
{
    /// <summary>
    /// Hedeflerde biriken <see cref="IncomingDamage"/> girdilerini cana uygular, buffer'ı
    /// temizler, canı biten entity'ye <see cref="DeadTag"/> ekler.
    ///
    /// Tek sorumluluk: hasarı cana çevirmek. Ölümün SONUCU (ödül, despawn, run bitişi)
    /// burada değil — <see cref="DeadTag"/>'i okuyan ayrı sistemlerde.
    ///
    /// Hasar üreten tüm sistemler bundan ÖNCE çalışmalı. Sıralamayı üretici sistemler
    /// [UpdateBefore(typeof(DamageResolveSystem))] ile kendileri bildirir — Shared,
    /// Kale/Hero assembly'lerine referans veremez (mimari sınır derleyiciyle uygulanıyor).
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial struct DamageResolveSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<Health>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (health, damages, entity) in
                     SystemAPI.Query<RefRW<Health>, DynamicBuffer<IncomingDamage>>()
                              .WithEntityAccess())
            {
                if (damages.Length == 0)
                {
                    continue;
                }

                // Dokunulmazlık penceresi (Önsezi Sıçraması): hasar HİÇ uygulanmaz.
                // Buffer yine de temizlenir, yoksa pencere kapanınca birikmiş hasar
                // topluca inerdi — i-frame'in bütün anlamı kaçmak, ertelemek değil.
                if (SystemAPI.HasComponent<Invulnerable>(entity) &&
                    SystemAPI.IsComponentEnabled<Invulnerable>(entity))
                {
                    damages.Clear();
                    continue;
                }

                bool kuleHasarinaBagisik = SystemAPI.HasComponent<ImmuneToTowerDamage>(entity);

                float toplam = 0f;
                bool heroKatkisiVar = false;

                for (int i = 0; i < damages.Length; i++)
                {
                    if (damages[i].Kind == DamageSource.Tower && kuleHasarinaBagisik)
                    {
                        continue;
                    }

                    toplam += damages[i].Amount;

                    if (damages[i].Kind == DamageSource.Hero)
                    {
                        heroKatkisiVar = true;
                    }
                }

                damages.Clear();

                if (toplam <= 0f)
                {
                    continue;
                }

                float yeniCan = math.max(0f, health.ValueRO.Current - toplam);
                health.ValueRW.Current = yeniCan;

                if (yeniCan <= 0f && !SystemAPI.HasComponent<DeadTag>(entity))
                {
                    ecb.AddComponent<DeadTag>(entity);

                    // VARSAYIM: öldürücü karede Hero kaynaklı hasar varsa kredi
                    // Hero'nun, yoksa kulelerin. Son vuruşun kime ait olduğunu tam
                    // izlemek yerine bu seçildi. DamageSource.Enemy krediye hiç
                    // sayılmaz — düşman hasarı ne Hero Puanı ne Kule Puanı üretir.
                    ecb.AddComponent(entity, new KillCredit { ToHero = heroKatkisiVar });
                }
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
