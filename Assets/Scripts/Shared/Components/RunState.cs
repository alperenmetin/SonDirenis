using Unity.Entities;

namespace SonDirenis.Shared
{
    /// <summary>Run'ın neden bittiği.</summary>
    public enum RunEndReason : byte
    {
        None = 0,

        /// <summary>Ana Kule düştü.</summary>
        MainTowerFallen = 1,

        /// <summary>Hero düştü — permadeath (Docs/Mekanikler.md).</summary>
        HeroFallen = 2,
    }

    /// <summary>
    /// Run'ın gidişatı. Tekil.
    ///
    /// Bitişin SONUCUNU (menü açma, sahne yükleme, istatistik gösterme) bunu okuyan
    /// sistemler/UI yapar — <see cref="RunEndSystem"/> sadece "bitti" demekle yükümlü.
    /// </summary>
    public struct RunState : IComponentData
    {
        public bool IsOver;
        public RunEndReason Reason;
    }
}
