using Unity.Entities;
using Unity.Mathematics;

// HeroTag ve HeroDeployedTag bilerek SonDirenis.Shared'da:
// Kale tarafi (dusman hedefleme) onlari okumak zorunda ama Kale, Hero assembly'sine
// referans veremez. Bkz. Shared/Components/HeroPresence.cs

namespace SonDirenis.Hero
{
    /// <summary>
    /// O frame'in girdisi. Yöneten sistem yönetilen (managed) <c>HeroInputSystem</c>;
    /// hareket/kombo sistemleri bunu okuyup saf/Burst kalabiliyor
    /// (Docs/Mimari.md → SystemBase sadece Unity API'sine dokunan yerlerde).
    /// </summary>
    public struct HeroInput : IComponentData
    {
        /// <summary>Kamera düzleminde hareket yönü, uzunluğu 0..1.</summary>
        public float2 Move;

        /// <summary>Bu frame saldırıya BASILDI mı (basılı tutma değil, kenar).</summary>
        public bool AttackPressed;

        /// <summary>Bu frame Önsezi Sıçraması'na basıldı mı.</summary>
        public bool DashPressed;

        /// <summary>Bu frame mod değiştirme (sahaya in / geri çağır) basıldı mı.</summary>
        public bool ToggleModePressed;
    }

    /// <summary>Hero hareket ayarları.</summary>
    public struct HeroMovementConfig : IComponentData
    {
        public float MoveSpeed;

        /// <summary>Dönüş hızı (radyan/saniye).</summary>
        public float TurnSpeed;

        /// <summary>
        /// Saldırı sırasındaki hız çarpanı. 0 olsaydı her vuruş oyuncuyu çivilerdi;
        /// musou hissi için hafif hareket kalmalı ama bedava da olmamalı.
        /// VARSAYIM: 0.35 — his testine göre ayarlanacak (Play-mode işi).
        /// </summary>
        public float AttackMoveMultiplier;
    }
}
