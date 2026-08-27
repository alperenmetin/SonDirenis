using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;

namespace SonDirenis.Kale.Systems
{
    /// <summary>
    /// Satın alınmış kartın gerçek kule entity'sine dönüşmesi.
    ///
    /// Satın alma mantığından (<see cref="TowerPurchaseSystem"/>) bilerek ayrı: biri
    /// ekonomi kuralı, diğeri sahneye nesne koyma. Ayrık olunca satın alma mantığı
    /// prefab'lar olmadan da test edilebiliyor — nitekim öyle test edildi.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(TowerPurchaseSystem))]
    public partial struct TowerBuildSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<TowerPrefabSet>();
            state.RequireForUpdate<TowerBuildPending>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var prefablar = SystemAPI.GetSingleton<TowerPrefabSet>();
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (bekleyen, transform, slot) in
                     SystemAPI.Query<RefRO<TowerBuildPending>, RefRO<LocalTransform>>()
                              .WithEntityAccess())
            {
                Entity prefab = prefablar.Al(bekleyen.ValueRO.Type);

                // Prefab atanmamışsa slot dolu kalır ama kule dikilmez. Bekleyen etiket
                // kaldırılıyor ki her frame yeniden denenmesin — sessiz bir sonsuz döngü
                // en kötü hata türü.
                if (prefab != Entity.Null)
                {
                    Entity kule = ecb.Instantiate(prefab);
                    ecb.SetComponent(kule, LocalTransform.FromPositionRotation(
                        transform.ValueRO.Position, transform.ValueRO.Rotation));
                    ecb.AddComponent(kule, new BuiltOnSlot { Value = slot });
                }

                ecb.RemoveComponent<TowerBuildPending>(slot);
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
