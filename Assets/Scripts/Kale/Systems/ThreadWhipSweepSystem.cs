using SonDirenis.Shared;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace SonDirenis.Kale.Systems
{
    /// <summary>
    /// Kırbacı uzatır/geri çeker ve hattı boyunca temas eden HER düşmana hasar yazar.
    ///
    /// Çoklu vuruş bu kulenin karakteri: tek hedef seçilmez, hat üzerindeki herkes
    /// vurulur (Docs/Mekanikler.md). Aynı düşmanın her frame yeniden vurulmasını
    /// <see cref="WhipHitRecord"/> engeller — savuruş başına düşman başına bir vuruş.
    ///
    /// TODO(fizik): Mimari gerçek collider istiyor; şimdilik doğru-parçası mesafe testi.
    /// Ok sistemiyle aynı gerekçe (Editor'de prefab authoring edilince geçilecek).
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(ThreadWhipLashSystem))]
    [UpdateBefore(typeof(DamageResolveSystem))]
    public partial struct ThreadWhipSweepSystem : ISystem
    {
        private EntityQuery _dusmanSorgusu;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _dusmanSorgusu = SystemAPI.QueryBuilder()
                                      .WithAll<EnemyTag, LocalTransform>()
                                      .WithNone<DeadTag, HiddenTag>()
                                      .Build();

            state.RequireForUpdate<ThreadWhip>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var dusmanlar = _dusmanSorgusu.ToEntityArray(Allocator.Temp);
            var konumlar = _dusmanSorgusu.ToComponentDataArray<LocalTransform>(Allocator.Temp);

            float dt = SystemAPI.Time.DeltaTime;
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (kirbac, vurulanlar, kirbacEntity) in
                     SystemAPI.Query<RefRW<ThreadWhip>, DynamicBuffer<WhipHitRecord>>()
                              .WithEntityAccess())
            {
                if (kirbac.ValueRO.Extending)
                {
                    kirbac.ValueRW.Length += kirbac.ValueRO.ExtendSpeed * dt;

                    if (kirbac.ValueRO.Length >= kirbac.ValueRO.MaxLength)
                    {
                        kirbac.ValueRW.Length = kirbac.ValueRO.MaxLength;
                        kirbac.ValueRW.Extending = false;
                    }
                }
                else
                {
                    kirbac.ValueRW.Length -= kirbac.ValueRO.RetractSpeed * dt;

                    if (kirbac.ValueRO.Length <= 0f)
                    {
                        ecb.DestroyEntity(kirbacEntity);
                        continue;
                    }
                }

                float3 kok = kirbac.ValueRO.Origin;
                float3 uc = kok + (kirbac.ValueRO.Direction * kirbac.ValueRO.Length);
                float yaricapKare = kirbac.ValueRO.HitRadius * kirbac.ValueRO.HitRadius;

                for (int i = 0; i < dusmanlar.Length; i++)
                {
                    Entity dusman = dusmanlar[i];

                    if (ZatenVuruldu(vurulanlar, dusman))
                    {
                        continue;
                    }

                    if (NoktaDogruParcasinaUzaklikKare(konumlar[i].Position, kok, uc) > yaricapKare)
                    {
                        continue;
                    }

                    ecb.AppendToBuffer(dusman, new IncomingDamage
                    {
                        Amount = kirbac.ValueRO.Damage,
                        Origin = kirbac.ValueRO.Source,
                        Kind = DamageSource.Tower,
                    });

                    vurulanlar.Add(new WhipHitRecord { Value = dusman });
                }
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
            dusmanlar.Dispose();
            konumlar.Dispose();
        }

        private static bool ZatenVuruldu(in DynamicBuffer<WhipHitRecord> kayit, Entity dusman)
        {
            for (int i = 0; i < kayit.Length; i++)
            {
                if (kayit[i].Value == dusman)
                {
                    return true;
                }
            }

            return false;
        }

        private static float NoktaDogruParcasinaUzaklikKare(float3 nokta, float3 a, float3 b)
        {
            float3 ab = b - a;
            float uzunlukKare = math.lengthsq(ab);

            float t = uzunlukKare > 1e-9f
                ? math.saturate(math.dot(nokta - a, ab) / uzunlukKare)
                : 0f;

            return math.distancesq(nokta, a + (ab * t));
        }
    }
}
