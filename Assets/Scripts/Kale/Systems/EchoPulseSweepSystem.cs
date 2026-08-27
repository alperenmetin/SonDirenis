using SonDirenis.Shared;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace SonDirenis.Kale.Systems
{
    /// <summary>
    /// Ses dalgalarını genişletir ve ön kenarının süpürdüğü düşmanlara hasar +
    /// yavaşlatma + açığa çıkarma uygular. Yarıçapı en büyük değere ulaşan dalga söner.
    ///
    /// REVİZYON (28 Ağustos 2026, Tosbaga): Bu kule artık HASAR DA VERİYOR. Önceki
    /// tasarımda saf SUP'tu. Yavaşlatma ve açığa çıkarma aynen duruyor, üstüne hasar
    /// eklendi — ön kenar bandı mantığı sayesinde hasar da dalga başına düşman başına
    /// tam bir kez uygulanıyor.
    ///
    /// Gizli düşmanlar bilerek DAHİL: dalganın asıl işlerinden biri onları açığa
    /// çıkarmak, dolayısıyla hedefleme sorgularının aksine burada <see cref="HiddenTag"/>
    /// filtrelenmez.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(EchoPulseEmitSystem))]
    [UpdateBefore(typeof(DamageResolveSystem))]
    public partial struct EchoPulseSweepSystem : ISystem
    {
        private EntityQuery _dusmanSorgusu;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _dusmanSorgusu = SystemAPI.QueryBuilder()
                                      .WithAll<EnemyTag, LocalTransform>()
                                      .WithNone<DeadTag>()
                                      .Build();

            state.RequireForUpdate<EchoPulse>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var dusmanlar = _dusmanSorgusu.ToEntityArray(Allocator.Temp);
            var konumlar = _dusmanSorgusu.ToComponentDataArray<LocalTransform>(Allocator.Temp);

            float dt = SystemAPI.Time.DeltaTime;
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (transform, dalga, dalgaEntity) in
                     SystemAPI.Query<RefRO<LocalTransform>, RefRW<EchoPulse>>()
                              .WithEntityAccess())
            {
                float oncekiYaricap = dalga.ValueRO.Radius;
                float yeniYaricap = oncekiYaricap + (dalga.ValueRO.ExpandSpeed * dt);

                dalga.ValueRW.PreviousRadius = oncekiYaricap;
                dalga.ValueRW.Radius = yeniYaricap;

                float3 merkez = transform.ValueRO.Position;
                float icKare = oncekiYaricap * oncekiYaricap;
                float disKare = yeniYaricap * yeniYaricap;

                for (int i = 0; i < dusmanlar.Length; i++)
                {
                    float uzaklikKare = math.distancesq(merkez, konumlar[i].Position);

                    // Ön kenarın bu frame'de süpürdüğü bant: (önceki, yeni].
                    // Bandın dışındaki düşman ya henüz dalgaya değmedi ya da dalga
                    // çoktan üzerinden geçti — ikisinde de tekrar etkilenmemeli.
                    if (uzaklikKare <= icKare || uzaklikKare > disKare)
                    {
                        continue;
                    }

                    Entity dusman = dusmanlar[i];

                    if (dalga.ValueRO.Damage > 0f)
                    {
                        ecb.AppendToBuffer(dusman, new IncomingDamage
                        {
                            Amount = dalga.ValueRO.Damage,
                            Origin = dalga.ValueRO.Source,
                            Kind = DamageSource.Tower,
                        });
                    }

                    ecb.AddComponent(dusman, new Slowed
                    {
                        Factor = dalga.ValueRO.SlowFactor,
                        Remaining = dalga.ValueRO.SlowDuration,
                    });

                    if (SystemAPI.HasComponent<HiddenTag>(dusman))
                    {
                        ecb.SetComponentEnabled<HiddenTag>(dusman, false);
                        ecb.AddComponent(dusman, new RevealTimer
                        {
                            Remaining = dalga.ValueRO.RevealDuration,
                        });
                    }
                }

                if (yeniYaricap >= dalga.ValueRO.MaxRadius)
                {
                    ecb.DestroyEntity(dalgaEntity);
                }
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
            dusmanlar.Dispose();
            konumlar.Dispose();
        }
    }
}
