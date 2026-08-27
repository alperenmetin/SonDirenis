using SonDirenis.Shared;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace SonDirenis.Kale.Systems
{
    /// <summary>
    /// Düşmanları hedeflerine doğru yürütür.
    ///
    /// İki farklı davranış, tek sistem:
    ///   • Hedef Ana Kule ise → kolidoru (ara noktaları) sırayla takip eder.
    ///   • Hedef Hero ise → kolidoru BIRAKIR, doğrudan Hero'ya yönelir.
    ///
    /// İkincisi Temel Gerilim'in mekanik karşılığı: Hero sahaya inince düşmanlar
    /// planlanmış yoldan sapıyor, yani Hero fiilen bir "aggro mıknatısı" oluyor.
    ///
    /// Saldırı menziline girince durur — yürüyüş ile vuruş aynı anda olmaz.
    /// Yavaşlatma (Yankı Kulesi) burada uygulanıyor.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(EnemyTargetingSystem))]
    public partial struct EnemyMovementSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<EnemyMovementConfig>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            float dt = SystemAPI.Time.DeltaTime;

            // Kolidor isteğe bağlı: yol tanımlanmamışsa düşmanlar doğrudan hedefe yürür.
            DynamicBuffer<LaneWaypoint> yol = default;
            bool yolVar = false;

            foreach (var buffer in SystemAPI.Query<DynamicBuffer<LaneWaypoint>>()
                                            .WithAll<LanePathTag>())
            {
                yol = buffer;
                yolVar = buffer.Length > 0;
                break;
            }

            foreach (var (transform, ayar, hedef, ilerleme, dusman) in
                     SystemAPI.Query<RefRW<LocalTransform>, RefRO<EnemyMovementConfig>,
                                     RefRO<EnemyTarget>, RefRW<EnemyPathProgress>>()
                              .WithAll<EnemyTag>()
                              .WithNone<DeadTag>()
                              .WithEntityAccess())
            {
                Entity hedefEntity = hedef.ValueRO.Value;
                if (hedefEntity == Entity.Null ||
                    !SystemAPI.HasComponent<LocalTransform>(hedefEntity))
                {
                    continue;
                }

                float3 konum = transform.ValueRO.Position;
                float3 hedefKonum = SystemAPI.GetComponent<LocalTransform>(hedefEntity).Position;

                // Saldırı menzilindeyse dur ve vur (vuruşu EnemyAttackSystem yapar).
                if (SystemAPI.HasComponent<EnemyAttackConfig>(dusman))
                {
                    float menzil = SystemAPI.GetComponent<EnemyAttackConfig>(dusman).Range;
                    if (math.distancesq(konum, hedefKonum) <= menzil * menzil)
                    {
                        continue;
                    }
                }

                bool heroPesinde = SystemAPI.HasComponent<HeroTag>(hedefEntity);
                float3 gidilecek = hedefKonum;

                if (!heroPesinde && yolVar)
                {
                    gidilecek = SiradakiNokta(yol, ayar.ValueRO.WaypointTolerance,
                                              konum, hedefKonum, ilerleme);
                }

                float hiz = ayar.ValueRO.MoveSpeed;
                if (SystemAPI.HasComponent<Slowed>(dusman))
                {
                    hiz *= SystemAPI.GetComponent<Slowed>(dusman).Factor;
                }

                float3 fark = gidilecek - konum;
                fark.y = 0f;

                float uzaklikKare = math.lengthsq(fark);
                if (uzaklikKare < 1e-6f)
                {
                    continue;
                }

                float3 yon = fark * math.rsqrt(uzaklikKare);
                float adim = hiz * dt;

                // Hedefi aşma — küçük mesafede büyük adım atarsa etrafında titrer.
                float kalan = math.sqrt(uzaklikKare);
                transform.ValueRW.Position = konum + (yon * math.min(adim, kalan));
                transform.ValueRW.Rotation = quaternion.LookRotationSafe(yon, math.up());
            }
        }

        /// <summary>
        /// Sıradaki ara noktayı döner; noktaya varıldıysa indeksi ilerletir. Yol bitince
        /// nihai hedefe (Ana Kule) yönelir.
        /// </summary>
        private static float3 SiradakiNokta(in DynamicBuffer<LaneWaypoint> yol, float tolerans,
                                            float3 konum, float3 nihaiHedef,
                                            RefRW<EnemyPathProgress> ilerleme)
        {
            int indeks = ilerleme.ValueRO.NextWaypoint;

            // Birden fazla noktayı tek karede geçebilir (hızlı düşman / düşük kare hızı).
            while (indeks < yol.Length &&
                   math.distancesq(konum, yol[indeks].Position) <= tolerans * tolerans)
            {
                indeks++;
            }

            ilerleme.ValueRW.NextWaypoint = indeks;

            return indeks < yol.Length ? yol[indeks].Position : nihaiHedef;
        }
    }
}
