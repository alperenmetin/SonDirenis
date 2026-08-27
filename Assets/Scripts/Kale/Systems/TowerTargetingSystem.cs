using SonDirenis.Shared;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Transforms;

namespace SonDirenis.Kale.Systems
{
    /// <summary>
    /// ORTAK hedefleme. <see cref="TowerRange"/> + <see cref="TowerTarget"/> taşıyan HER
    /// entity (okçu birimleri, alev kulesi, kırbaç, yankı) menzilindeki en yakın düşmana
    /// kilitlenir. Kule tipine göre dallanma YOK — yeni kule tipi bu sistemi değiştirmeden
    /// aynı iki component'i alarak katılır (Docs/Mimari.md → "Kule Tipi Mimarisi").
    ///
    /// PERFORMANS: Kaba O(kule × düşman) tarama yerine uzamsal ızgara kullanılıyor
    /// (<see cref="EnemySpatialGrid"/>). Docs/Mekanikler.md 100+ eşzamanlı düşmanı "en
    /// büyük teknik risk" diye işaretliyor; kaba tarama 50 kule × 200 düşmanda frame
    /// başına 10.000 mesafe hesabı demekti. Artık her kule sadece menzilinin değdiği
    /// hücrelere bakıyor.
    ///
    /// Gizli düşmanlar ızgarada VAR ama burada eleniyor: tek ızgara hem Yankı Kulesi'ne
    /// (gizlileri görmesi gerekiyor) hem hedeflemeye hizmet ediyor.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(EnemySpatialGridSystem))]
    public partial struct TowerTargetingSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<TowerTarget>();
            state.RequireForUpdate<EnemySpatialGrid>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var izgara = SystemAPI.GetSingleton<EnemySpatialGrid>();
            if (!izgara.IsCreated)
            {
                return;
            }

            if (!SystemAPI.TryGetSingleton(out SkillModifiers skill))
            {
                skill = SkillModifiers.Identity;
            }

            var hedefIsi = new HedefSecJob
            {
                Izgara = izgara.Map,
                HucreBoyu = izgara.CellSize,

                // Menzil çarpanı burada uygulanıyor: TowerRange taşıyan HER kule tipi
                // tek yerden faydalansın, dört sistemde tekrarlanmasın.
                MenzilCarpani = skill.TowerRange,

                GizliArama = SystemAPI.GetComponentLookup<HiddenTag>(isReadOnly: true),
            };

            state.Dependency = hedefIsi.ScheduleParallel(state.Dependency);

            // Izgarayı okuduğumuzu bildir: ızgara sistemi bir sonraki frame haritayı
            // yeniden yazmadan önce bu işi bekleyecek.
            var izgaraRW = SystemAPI.GetSingletonRW<EnemySpatialGrid>();
            izgaraRW.ValueRW.ReaderDependency = JobHandle.CombineDependencies(
                izgaraRW.ValueRO.ReaderDependency, state.Dependency);
        }
    }

    [BurstCompile]
    internal partial struct HedefSecJob : IJobEntity
    {
        [ReadOnly] public NativeParallelMultiHashMap<int, EnemyGridEntry> Izgara;
        [ReadOnly] public ComponentLookup<HiddenTag> GizliArama;

        public float HucreBoyu;
        public float MenzilCarpani;

        public void Execute(in LocalTransform transform, in TowerRange range, ref TowerTarget target)
        {
            float etkinMenzil = range.Value * MenzilCarpani;
            float enIyi = etkinMenzil * etkinMenzil;
            Entity enIyiHedef = Entity.Null;

            float3 konum = transform.Position;

            // Menzilin değdiği hücre aralığı. Sadece bunlara bakılıyor — ızgaranın
            // bütün kazancı burada.
            int2 altHucre = SpatialGridMath.Cell(
                konum - new float3(etkinMenzil, 0f, etkinMenzil), HucreBoyu);
            int2 ustHucre = SpatialGridMath.Cell(
                konum + new float3(etkinMenzil, 0f, etkinMenzil), HucreBoyu);

            for (int x = altHucre.x; x <= ustHucre.x; x++)
            {
                for (int z = altHucre.y; z <= ustHucre.y; z++)
                {
                    int anahtar = SpatialGridMath.Hash(new int2(x, z));

                    if (!Izgara.TryGetFirstValue(anahtar, out EnemyGridEntry kayit,
                                                 out var yineleyici))
                    {
                        continue;
                    }

                    do
                    {
                        // Gizli düşman hedeflenemez. Açığa çıkarma etiketi devre dışı
                        // bırakır, kaldırmaz — o yüzden etkinlik durumuna bakılıyor.
                        if (GizliArama.HasComponent(kayit.Entity) &&
                            GizliArama.IsComponentEnabled(kayit.Entity))
                        {
                            continue;
                        }

                        float uzaklikKare = math.distancesq(konum, kayit.Position);
                        if (uzaklikKare <= enIyi)
                        {
                            enIyi = uzaklikKare;
                            enIyiHedef = kayit.Entity;
                        }
                    }
                    while (Izgara.TryGetNextValue(out kayit, ref yineleyici));
                }
            }

            target.Value = enIyiHedef;
        }
    }
}
