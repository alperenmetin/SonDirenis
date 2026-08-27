using SonDirenis.Shared;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace SonDirenis.Kale.Systems
{
    /// <summary>
    /// Düşmanların tehdit hedefini seçer: Hero sahadaysa ve yeterince yakınsa Hero,
    /// aksi halde Ana Kule.
    ///
    /// Docs/Mimari.md'nin istediği gibi bu AYRI bir "mod sistemi" değil — mod diye bir
    /// şey yok, sadece <see cref="HeroDeployedTag"/> bayrağını okuyan tek bir dallanma
    /// var. Kale simülasyonu Hero sahadayken de aynen sürüyor.
    ///
    /// Yerleştirilebilir kuleler hedef adayı olarak hiç sorgulanmıyor.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial struct EnemyTargetingSystem : ISystem
    {
        private EntityQuery _anaKuleSorgusu;
        private EntityQuery _heroSorgusu;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _anaKuleSorgusu = SystemAPI.QueryBuilder()
                                       .WithAll<MainTowerTag, LocalTransform>()
                                       .WithNone<DeadTag>()
                                       .Build();

            // WithAll<HeroDeployedTag> etkinlik durumunu dikkate alır: Hero geri
            // çağrılmışsa (bayrak kapalı) bu sorgu onu hiç görmez.
            _heroSorgusu = SystemAPI.QueryBuilder()
                                    .WithAll<HeroTag, HeroDeployedTag, LocalTransform>()
                                    .WithNone<DeadTag>()
                                    .Build();

            state.RequireForUpdate<EnemyTarget>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            Entity anaKule = Entity.Null;
            if (!_anaKuleSorgusu.IsEmpty)
            {
                var kuleler = _anaKuleSorgusu.ToEntityArray(Allocator.Temp);
                anaKule = kuleler[0];
                kuleler.Dispose();
            }

            Entity hero = Entity.Null;
            float3 heroKonum = default;
            if (!_heroSorgusu.IsEmpty)
            {
                var herolar = _heroSorgusu.ToEntityArray(Allocator.Temp);
                var heroKonumlar = _heroSorgusu.ToComponentDataArray<LocalTransform>(Allocator.Temp);
                hero = herolar[0];
                heroKonum = heroKonumlar[0].Position;
                herolar.Dispose();
                heroKonumlar.Dispose();
            }

            var hedefIsi = new DusmanHedefJob
            {
                AnaKule = anaKule,
                Hero = hero,
                HeroKonum = heroKonum,
                HeroSahada = hero != Entity.Null,
            };

            state.Dependency = hedefIsi.ScheduleParallel(state.Dependency);
        }
    }

    [BurstCompile]
    internal partial struct DusmanHedefJob : IJobEntity
    {
        public Entity AnaKule;
        public Entity Hero;
        public float3 HeroKonum;
        public bool HeroSahada;

        public void Execute(in LocalTransform transform, in EnemyAggroConfig aggro,
                            ref EnemyTarget hedef)
        {
            if (HeroSahada)
            {
                float menzilKare = aggro.HeroPriorityRange * aggro.HeroPriorityRange;
                if (math.distancesq(transform.Position, HeroKonum) <= menzilKare)
                {
                    hedef.Value = Hero;
                    return;
                }
            }

            hedef.Value = AnaKule;
        }
    }
}
