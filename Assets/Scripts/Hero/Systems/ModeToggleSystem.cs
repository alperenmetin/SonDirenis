using SonDirenis.Shared;
using Unity.Burst;
using Unity.Entities;

namespace SonDirenis.Hero.Systems
{
    /// <summary>
    /// Kale Modu ⟷ Hero Modu geçişi: <see cref="HeroDeployedTag"/>'i açıp kapatır.
    ///
    /// Geçiş SERBEST — konumdan bağımsız, anında, bedelsiz. Docs/Mimari.md bir çelişkiye
    /// dikkat çekmişti: Tosbaga sözlü anlatımda "Hero'yu güvenle geri çağırmak için Ana
    /// Kule'ye yakın olmak gerekiyor" demiş, ama yazılı dokümanda geçiş "sadece basit bir
    /// animasyon, fonksiyonel maliyeti yok" olarak tanımlı. Mekanikler.md'nin kendi kuralı
    /// "çelişki görürsen orijinal dokümanlar kazanır" diyor — o yüzden serbest geçiş
    /// uygulandı. Mesafe koşulu istenirse burada tek bir kontrol satırı.
    ///
    /// Ölü Hero geri gelmiyor: permadeath'in anlamı bu.
    ///
    /// Simülasyon geçişte HİÇ durmuyor — kuleler ateş etmeye, düşmanlar yürümeye devam
    /// ediyor. Değişen tek şey oyuncunun kontrol ettiği şey ve kamera.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateBefore(typeof(HeroMovementSystem))]
    public partial struct ModeToggleSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            // DİKKAT: RequireForUpdate<HeroDeployedTag> YAZMA. O etiket enableable;
            // Hero geri çağrılınca (etiket kapalı) sorgu onu görmez, bu sistem durur ve
            // Hero bir daha SAHAYA İNEMEZ. Enableable olmayan bir bileşen gerekiyor.
            state.RequireForUpdate<HeroInput>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            foreach (var (girdi, hero) in
                     SystemAPI.Query<RefRO<HeroInput>>()
                              .WithAll<HeroTag>()
                              .WithEntityAccess())
            {
                if (!girdi.ValueRO.ToggleModePressed)
                {
                    continue;
                }

                if (SystemAPI.HasComponent<DeadTag>(hero))
                {
                    continue;
                }

                bool sahada = SystemAPI.IsComponentEnabled<HeroDeployedTag>(hero);
                SystemAPI.SetComponentEnabled<HeroDeployedTag>(hero, !sahada);
            }
        }
    }
}
