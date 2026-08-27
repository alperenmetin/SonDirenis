using Unity.Burst;
using Unity.Collections;
using Unity.Entities;

namespace SonDirenis.Shared
{
    /// <summary>
    /// Süreli durum etkilerini geri sayar ve süresi bitenleri temizler:
    /// yavaşlatma kalkar, açığa çıkarılan düşman yeniden gizlenir.
    ///
    /// Etkileri UYGULAYAN sistemlerden (Yankı Kulesi vb.) ayrı tutuluyor: her yeni etki
    /// kaynağı kendi süre sayacını yazmak zorunda kalmasın, tek yerde bitsin.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial struct StatusExpirySystem : ISystem
    {
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            float dt = SystemAPI.Time.DeltaTime;
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (yavas, entity) in
                     SystemAPI.Query<RefRW<Slowed>>().WithEntityAccess())
            {
                yavas.ValueRW.Remaining -= dt;
                if (yavas.ValueRO.Remaining <= 0f)
                {
                    ecb.RemoveComponent<Slowed>(entity);
                }
            }

            foreach (var (sayac, entity) in
                     SystemAPI.Query<RefRW<RevealTimer>>().WithEntityAccess())
            {
                sayac.ValueRW.Remaining -= dt;
                if (sayac.ValueRO.Remaining > 0f)
                {
                    continue;
                }

                ecb.RemoveComponent<RevealTimer>(entity);

                // Açığa çıkma bitti — düşman tekrar gizlensin.
                if (SystemAPI.HasComponent<HiddenTag>(entity))
                {
                    ecb.SetComponentEnabled<HiddenTag>(entity, true);
                }
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
