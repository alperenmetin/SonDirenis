using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace SonDirenis.Kale.Systems
{
    /// <summary>
    /// Dalga fazında düşman üretir.
    ///
    /// <see cref="WaveState.SpawnedThisWave"/>'i artırması kritik: dalganın bittiğine
    /// karar veren <see cref="WavePhaseSystem"/> "spawn edilmiş düşman var VE sahada
    /// canlı düşman kalmadı" koşulunu bu sayaçla kuruyor. Yani spawner ile faz makinesi
    /// arasındaki tek bağ bu alan — doğrudan sistem-sistem referansı yok
    /// (Docs/Mimari.md → açık bağımlılık ilkesi).
    ///
    /// Dinlenme Turu'nda hiç çalışmaz: Dinlenme'nin tanımı zaten "düşman/baskı yok".
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateBefore(typeof(WavePhaseSystem))]
    public partial struct WaveSpawnSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<WaveSpawnerConfig>();
            state.RequireForUpdate<WaveState>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            float dt = SystemAPI.Time.DeltaTime;
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (durum, ayar, spawnDurumu) in
                     SystemAPI.Query<RefRW<WaveState>, RefRO<WaveSpawnerConfig>,
                                     RefRW<WaveSpawnerState>>())
            {
                if (durum.ValueRO.Phase != WavePhase.Wave)
                {
                    // Dinlenme'de sayaç sıfırlansın ki sonraki dalga temiz başlasın.
                    spawnDurumu.ValueRW.SpawnedCount = 0;
                    spawnDurumu.ValueRW.Timer = 0f;
                    continue;
                }

                if (ayar.ValueRO.EnemyPrefab == Entity.Null)
                {
                    continue;
                }

                int hedefAdet = ayar.ValueRO.BaseCount +
                                (ayar.ValueRO.CountGrowthPerWave *
                                 math.max(0, durum.ValueRO.WaveIndex - 1));

                if (spawnDurumu.ValueRO.SpawnedCount >= hedefAdet)
                {
                    continue;
                }

                spawnDurumu.ValueRW.Timer -= dt;
                if (spawnDurumu.ValueRO.Timer > 0f)
                {
                    continue;
                }

                Entity yeni = ecb.Instantiate(ayar.ValueRO.EnemyPrefab);

                // Aynı noktada üst üste doğmasınlar — küçük bir saçılma.
                float3 sacilma = new float3(
                    durum.ValueRW.Rng.NextFloat(-ayar.ValueRO.SpawnScatter, ayar.ValueRO.SpawnScatter),
                    0f,
                    durum.ValueRW.Rng.NextFloat(-ayar.ValueRO.SpawnScatter, ayar.ValueRO.SpawnScatter));

                ecb.SetComponent(yeni, LocalTransform.FromPosition(
                    ayar.ValueRO.SpawnPoint + sacilma));

                spawnDurumu.ValueRW.SpawnedCount += 1;
                spawnDurumu.ValueRW.Timer = ayar.ValueRO.SpawnInterval;

                durum.ValueRW.SpawnedThisWave += 1;
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
