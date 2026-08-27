using SonDirenis.Shared;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace SonDirenis.Kale.Systems
{
    /// <summary>
    /// Okları hareket ettirir, temas eden ilk düşmana hasar bırakır, ıskalayan/ömrü biten
    /// oku yok eder.
    ///
    /// Temas modeli: okun bir adımda taradığı DOĞRU PARÇASINA olan mesafe kontrol edilir,
    /// sadece bitiş noktası değil. Hızlı ok + küçük düşman kombinasyonunda "tünelleme"yi
    /// (bir frame'de düşmanın içinden geçip ıskalamış görünme) engeller.
    ///
    /// TODO(fizik): Mimari "Unity Physics çarpışma" diyor. Gerçek collider'a geçiş,
    /// ok/düşman prefab'ları Editor'de authoring edilince yapılacak — o zamana kadar bu
    /// mesafe tabanlı temas, ıskalanabilirlik ilkesini koruyarak EditMode'da test edilebilir
    /// olmayı sağlıyor.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(ArcherUnitFireSystem))]
    [UpdateBefore(typeof(DamageResolveSystem))]
    public partial struct ArrowFlightSystem : ISystem
    {
        private EntityQuery _dusmanSorgusu;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            // Gizli düşmanlar hedeflenemediği gibi oklara da isabet etmez — ok içinden
            // geçer. Hedefleme sorgusuyla tutarlı olsun diye aynı filtre.
            _dusmanSorgusu = SystemAPI.QueryBuilder()
                                      .WithAll<EnemyTag, LocalTransform>()
                                      .WithNone<DeadTag, HiddenTag>()
                                      .Build();

            state.RequireForUpdate<Arrow>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var dusmanlar = _dusmanSorgusu.ToEntityArray(Allocator.Temp);
            var konumlar = _dusmanSorgusu.ToComponentDataArray<LocalTransform>(Allocator.Temp);

            var ecb = new EntityCommandBuffer(Allocator.Temp);
            float dt = SystemAPI.Time.DeltaTime;

            foreach (var (transform, ok, ucus, okEntity) in
                     SystemAPI.Query<RefRW<LocalTransform>, RefRW<Arrow>, RefRO<ArrowFlight>>()
                              .WithEntityAccess())
            {
                float3 baslangic = transform.ValueRO.Position;
                float3 bitis = baslangic + (ucus.ValueRO.Velocity * dt);

                Entity vurulan = EnYakinTemas(baslangic, bitis, ok.ValueRO.HitRadius,
                                              dusmanlar, konumlar);

                if (vurulan != Entity.Null)
                {
                    ecb.AppendToBuffer(vurulan, new IncomingDamage
                    {
                        Amount = ok.ValueRO.Damage,
                        Origin = ok.ValueRO.Source,
                        Kind = DamageSource.Tower,
                    });
                    ecb.DestroyEntity(okEntity);
                    continue;
                }

                ok.ValueRW.LifeRemaining -= dt;
                if (ok.ValueRO.LifeRemaining <= 0f)
                {
                    // Iskaladı — Mekanikler.md'nin istediği bu: her atış isabet etmek
                    // zorunda değil.
                    ecb.DestroyEntity(okEntity);
                    continue;
                }

                transform.ValueRW.Position = bitis;
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
            dusmanlar.Dispose();
            konumlar.Dispose();
        }

        /// <summary>
        /// [baslangic, bitis] doğru parçasına <paramref name="yaricap"/> kadar yaklaşan
        /// düşmanlardan doğru parçası boyunca EN ERKEN olanını döner (en yakın değil —
        /// ok yolu üzerindeki ilk temas doğru olan).
        /// </summary>
        private static Entity EnYakinTemas(float3 baslangic, float3 bitis, float yaricap,
                                           in NativeArray<Entity> dusmanlar,
                                           in NativeArray<LocalTransform> konumlar)
        {
            float3 adim = bitis - baslangic;
            float adimUzunlukKare = math.lengthsq(adim);
            float yaricapKare = yaricap * yaricap;

            Entity ilkTemas = Entity.Null;
            float enErkenT = float.MaxValue;

            for (int i = 0; i < dusmanlar.Length; i++)
            {
                float3 hedefe = konumlar[i].Position - baslangic;

                // Düşmanın doğru parçası üzerindeki izdüşümü (t = 0..1 arasına kırpılır).
                float t = adimUzunlukKare > 1e-9f
                    ? math.saturate(math.dot(hedefe, adim) / adimUzunlukKare)
                    : 0f;

                float3 enYakinNokta = baslangic + (adim * t);

                if (math.distancesq(konumlar[i].Position, enYakinNokta) <= yaricapKare && t < enErkenT)
                {
                    enErkenT = t;
                    ilkTemas = dusmanlar[i];
                }
            }

            return ilkTemas;
        }
    }
}
