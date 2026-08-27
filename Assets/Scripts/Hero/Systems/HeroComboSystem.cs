using SonDirenis.Shared;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace SonDirenis.Hero.Systems
{
    /// <summary>
    /// Yakın dövüş kombosu: 2-3 vuruşluk zincir, her vuruş Hero'nun ÖNÜNDEKİ TÜM
    /// düşmanlara temas eden bir yay.
    ///
    /// Girdi tamponlama (<see cref="HeroComboState.QueuedNext"/>) bilerek var: oyuncu
    /// vuruş sürerken basabilsin, tam bitiş anını yakalamak zorunda kalmasın.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateBefore(typeof(DamageResolveSystem))]
    public partial struct HeroComboSystem : ISystem
    {
        private EntityQuery _dusmanSorgusu;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _dusmanSorgusu = SystemAPI.QueryBuilder()
                                      .WithAll<EnemyTag, LocalTransform>()
                                      .WithNone<DeadTag, HiddenTag>()
                                      .Build();

            state.RequireForUpdate<HeroComboState>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            float dt = SystemAPI.Time.DeltaTime;
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            // Skill ağacı olmayabilir (testler, erken sahneler) — o zaman etkisiz kimlik.
            if (!SystemAPI.TryGetSingleton(out SkillModifiers skill))
            {
                skill = SkillModifiers.Identity;
            }

            NativeArray<Entity> dusmanlar = default;
            NativeArray<LocalTransform> konumlar = default;
            bool dusmanlarAlindi = false;

            foreach (var (transform, girdi, ayar, durum) in
                     SystemAPI.Query<RefRO<LocalTransform>, RefRO<HeroInput>,
                                     RefRO<HeroComboConfig>, RefRW<HeroComboState>>()
                              .WithAll<HeroTag, HeroDeployedTag>())
            {
                bool saldiriBasildi = girdi.ValueRO.AttackPressed;

                if (durum.ValueRO.Step == 0)
                {
                    if (saldiriBasildi)
                    {
                        durum.ValueRW.Step = 1;
                        durum.ValueRW.SwingElapsed = 0f;
                        durum.ValueRW.HitApplied = false;
                        durum.ValueRW.QueuedNext = false;
                    }

                    continue;
                }

                if (saldiriBasildi)
                {
                    durum.ValueRW.QueuedNext = true;
                }

                durum.ValueRW.SwingElapsed += dt;

                // Temas anı: vuruş başına tam bir kez.
                if (!durum.ValueRO.HitApplied &&
                    durum.ValueRO.SwingElapsed >= ayar.ValueRO.HitTime)
                {
                    if (!dusmanlarAlindi)
                    {
                        dusmanlar = _dusmanSorgusu.ToEntityArray(Allocator.Temp);
                        konumlar = _dusmanSorgusu.ToComponentDataArray<LocalTransform>(Allocator.Temp);
                        dusmanlarAlindi = true;
                    }

                    bool sonVurus = durum.ValueRO.Step >= ayar.ValueRO.MaxSteps;
                    float hasar = sonVurus
                        ? ayar.ValueRO.Damage * ayar.ValueRO.FinisherMultiplier
                        : ayar.ValueRO.Damage;

                    hasar *= skill.HeroDamage;

                    YayaVur(ref ecb, transform.ValueRO, ayar.ValueRO, hasar,
                            dusmanlar, konumlar);

                    durum.ValueRW.HitApplied = true;
                }

                if (durum.ValueRO.SwingElapsed < ayar.ValueRO.SwingDuration)
                {
                    continue;
                }

                // Vuruş bitti: tamponlanmış girdi varsa ve zincir dolmadıysa devam et.
                if (durum.ValueRO.QueuedNext && durum.ValueRO.Step < ayar.ValueRO.MaxSteps)
                {
                    durum.ValueRW.Step += 1;
                    durum.ValueRW.SwingElapsed = 0f;
                    durum.ValueRW.HitApplied = false;
                    durum.ValueRW.QueuedNext = false;
                }
                else
                {
                    durum.ValueRW.Step = 0;
                    durum.ValueRW.SwingElapsed = 0f;
                    durum.ValueRW.HitApplied = false;
                    durum.ValueRW.QueuedNext = false;
                }
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();

            if (dusmanlarAlindi)
            {
                dusmanlar.Dispose();
                konumlar.Dispose();
            }
        }

        /// <summary>
        /// Hero'nun önündeki yay içinde kalan HER düşmana hasar yazar.
        /// Yarıçap VE açı birlikte kontrol ediliyor: arkadaki düşman menzilde olsa bile
        /// vurulmamalı, yoksa "yay" değil daire olurdu.
        /// </summary>
        private static void YayaVur(ref EntityCommandBuffer ecb, in LocalTransform heroTransform,
                                    in HeroComboConfig ayar, float hasar,
                                    in NativeArray<Entity> dusmanlar,
                                    in NativeArray<LocalTransform> konumlar)
        {
            float3 merkez = heroTransform.Position;
            float3 ileri = math.mul(heroTransform.Rotation, math.forward());
            float yaricapKare = ayar.ArcRadius * ayar.ArcRadius;
            float esikKosinus = math.cos(math.radians(ayar.ArcHalfAngleDegrees));

            for (int i = 0; i < dusmanlar.Length; i++)
            {
                float3 fark = konumlar[i].Position - merkez;
                fark.y = 0f;

                float uzaklikKare = math.lengthsq(fark);
                if (uzaklikKare > yaricapKare || uzaklikKare < 1e-6f)
                {
                    continue;
                }

                float3 yon = fark * math.rsqrt(uzaklikKare);
                if (math.dot(yon, ileri) < esikKosinus)
                {
                    continue;
                }

                ecb.AppendToBuffer(dusmanlar[i], new IncomingDamage
                {
                    Amount = hasar,
                    Origin = Entity.Null,

                    // Hero hasarı kule hasarı DEĞİL — dost ateşi bağışıklığı buna takılmasın.
                    Kind = DamageSource.Hero,
                });
            }
        }
    }
}
