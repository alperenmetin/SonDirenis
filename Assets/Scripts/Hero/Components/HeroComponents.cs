using Unity.Entities;
using Unity.Mathematics;

namespace SonDirenis.Hero
{
    /// <summary>Hero etiketi. Düşman hedefleme ve mod katmanı bunu okur.</summary>
    public struct HeroTag : IComponentData
    {
    }

    /// <summary>
    /// Hero sahada mı? Docs/Mimari.md → "Mod Mimarisi": mod ayrı bir SystemGroup değil,
    /// sistemlerin okuduğu bir bayrak. Enableable, çünkü Hero'nun geri çağrılması
    /// entity'yi yok etmeden bu bayrağı kapatmak olmalı.
    /// </summary>
    public struct HeroDeployedTag : IComponentData, IEnableableComponent
    {
    }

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
