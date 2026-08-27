using SonDirenis.Shared;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace SonDirenis.Kale.Systems
{
    /// <summary>
    /// ORTAK hedefleme. <see cref="TowerRange"/> + <see cref="TowerTarget"/> taşıyan HER
    /// entity (okçu birimleri, alev kulesi, kırbaç, yankı) menzilindeki en yakın düşmana
    /// kilitlenir. Kule tipine göre dallanma YOK — yeni kule tipi bu sistemi değiştirmeden
    /// aynı iki component'i alarak katılır (Docs/Mimari.md → "Kule Tipi Mimarisi").
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial struct TowerTargetingSystem : ISystem
    {
        private EntityQuery _dusmanSorgusu;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            // HiddenTag enableable: WithNone hem "component yok" hem "component devre dışı"
            // durumunu yakalar. Yani Yankı Kulesi bir düşmanı açığa çıkarınca (etiket devre
            // dışı bırakılınca) düşman kendiliğinden hedeflenebilir hale gelir — hedefleme
            // sisteminde gizlilik için ayrı bir dallanma yok.
            _dusmanSorgusu = SystemAPI.QueryBuilder()
                                      .WithAll<EnemyTag, LocalTransform>()
                                      .WithNone<DeadTag, HiddenTag>()
                                      .Build();

            state.RequireForUpdate<TowerTarget>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var dusmanlar = _dusmanSorgusu.ToEntityArray(Allocator.TempJob);
            var konumlar = _dusmanSorgusu.ToComponentDataArray<LocalTransform>(Allocator.TempJob);

            if (!SystemAPI.TryGetSingleton(out SkillModifiers skill))
            {
                skill = SkillModifiers.Identity;
            }

            var hedefIsi = new HedefSecJob
            {
                Dusmanlar = dusmanlar,
                Konumlar = konumlar,

                // Menzil çarpanı burada uygulanıyor: TowerRange taşıyan HER kule tipi
                // tek yerden faydalansın, dört sistemde tekrarlanmasın.
                MenzilCarpani = skill.TowerRange,
            };

            state.Dependency = hedefIsi.ScheduleParallel(state.Dependency);

            dusmanlar.Dispose(state.Dependency);
            konumlar.Dispose(state.Dependency);
        }
    }

    [BurstCompile]
    internal partial struct HedefSecJob : IJobEntity
    {
        [ReadOnly] public NativeArray<Entity> Dusmanlar;
        [ReadOnly] public NativeArray<LocalTransform> Konumlar;
        public float MenzilCarpani;

        public void Execute(in LocalTransform transform, in TowerRange range, ref TowerTarget target)
        {
            // TODO(performans): kaba O(kule × düşman) tarama. Docs/Mekanikler.md'deki
            // 100+ eşzamanlı düşman hedefinde bu yetmeyecek — spatial hash/grid'e geçilecek.
            // Şimdilik doğruluk önce, optimizasyon stres testinden sonra.
            float etkinMenzil = range.Value * MenzilCarpani;
            float enIyi = etkinMenzil * etkinMenzil;
            Entity enIyiHedef = Entity.Null;

            for (int i = 0; i < Dusmanlar.Length; i++)
            {
                float uzaklikKare = math.distancesq(transform.Position, Konumlar[i].Position);
                if (uzaklikKare <= enIyi)
                {
                    enIyi = uzaklikKare;
                    enIyiHedef = Dusmanlar[i];
                }
            }

            target.Value = enIyiHedef;
        }
    }
}
