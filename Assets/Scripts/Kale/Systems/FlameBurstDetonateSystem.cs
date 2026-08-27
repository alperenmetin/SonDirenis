using SonDirenis.Shared;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace SonDirenis.Kale.Systems
{
    /// <summary>
    /// Telegrafı geri sayar ve süresi dolunca TEK SEFERLİK patlatır: patlama anında
    /// yarıçap içinde kim varsa hasar alır, telegraf yok olur.
    ///
    /// Geri sayım sırasında hiçbir hasar uygulanmaz — kaçma penceresi ancak böyle gerçek
    /// olur. Bu yüzden patlama ayrı bir sistem değil de aynı sistemin süre bitimi dalı:
    /// "bekle" ve "patlat" tek bir zamanlayıcının iki ucu, araya başka bir sistemin
    /// girmesi anlamsız olurdu.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(FlameBurstCastSystem))]
    [UpdateBefore(typeof(DamageResolveSystem))]
    public partial struct FlameBurstDetonateSystem : ISystem
    {
        private EntityQuery _dusmanSorgusu;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _dusmanSorgusu = SystemAPI.QueryBuilder()
                                      .WithAll<EnemyTag, LocalTransform>()
                                      .WithNone<DeadTag, HiddenTag>()
                                      .Build();

            state.RequireForUpdate<FlameTelegraph>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            float dt = SystemAPI.Time.DeltaTime;
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            NativeArray<Entity> dusmanlar = default;
            NativeArray<LocalTransform> konumlar = default;
            bool dusmanlarAlindi = false;

            foreach (var (telegraf, telegrafEntity) in
                     SystemAPI.Query<RefRW<FlameTelegraph>>().WithEntityAccess())
            {
                telegraf.ValueRW.TimeRemaining -= dt;

                if (telegraf.ValueRO.TimeRemaining > 0f)
                {
                    // Uyarı sürüyor: bilerek hiçbir şey yapılmıyor. Kaçan kurtulur.
                    continue;
                }

                // Düşman anlık görüntüsü sadece gerçekten patlama olduğunda alınır —
                // her frame sorgu maliyeti ödemeyelim.
                if (!dusmanlarAlindi)
                {
                    dusmanlar = _dusmanSorgusu.ToEntityArray(Allocator.Temp);
                    konumlar = _dusmanSorgusu.ToComponentDataArray<LocalTransform>(Allocator.Temp);
                    dusmanlarAlindi = true;
                }

                float yaricapKare = telegraf.ValueRO.Radius * telegraf.ValueRO.Radius;

                for (int i = 0; i < dusmanlar.Length; i++)
                {
                    if (math.distancesq(telegraf.ValueRO.Center, konumlar[i].Position) > yaricapKare)
                    {
                        continue;
                    }

                    ecb.AppendToBuffer(dusmanlar[i], new IncomingDamage
                    {
                        Amount = telegraf.ValueRO.Damage,
                        Origin = telegraf.ValueRO.Source,
                        Kind = DamageSource.Tower,
                    });
                }

                ecb.DestroyEntity(telegrafEntity);
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();

            if (dusmanlarAlindi)
            {
                dusmanlar.Dispose();
                konumlar.Dispose();
            }
        }
    }
}
