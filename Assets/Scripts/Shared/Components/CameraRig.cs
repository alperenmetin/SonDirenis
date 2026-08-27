using Unity.Entities;
using Unity.Mathematics;

namespace SonDirenis.Shared
{
    /// <summary>
    /// Kamera ayarları. Tekil.
    ///
    /// İki duruş var ve aralarında YUMUŞAK geçiş yapılıyor:
    ///   Kale Modu → yukarıdan, kaleyi merkezleyen bakış
    ///   Hero Modu → 3. şahıs omuz kamerası
    ///
    /// Docs/Mekanikler.md mod geçişini "sadece basit bir animasyon, fonksiyonel maliyeti
    /// yok" diye tanımlıyor — yani geçiş bir simülasyon duraklaması değil, sadece kameranın
    /// kayması. <see cref="BlendSpeed"/> tam olarak o animasyonun hızı.
    /// </summary>
    public struct CameraRigConfig : IComponentData
    {
        /// <summary>Kale Modu'nda bakılan noktaya göre kamera ofseti (dünya uzayı).</summary>
        public float3 CastleOffset;

        /// <summary>Kale Modu'nda kameranın aşağı bakma açısı (derece).</summary>
        public float CastlePitchDegrees;

        /// <summary>
        /// Hero Modu'nda Hero'ya göre ofset — HERO'NUN YEREL uzayında.
        /// Z negatif = arkada, Y pozitif = yukarıda, X = omuz kayması.
        /// </summary>
        public float3 HeroOffset;

        public float HeroPitchDegrees;

        /// <summary>Mod geçişinin hızı (1/saniye). Yüksek = daha sert kesme.</summary>
        public float BlendSpeed;
    }

    /// <summary>Kameranın o anki duruşu.</summary>
    public struct CameraRigState : IComponentData
    {
        public float3 Position;
        public quaternion Rotation;

        /// <summary>0 = tam Kale Modu, 1 = tam Hero Modu.</summary>
        public float Blend;

        /// <summary>
        /// İlk kare mi. İlk karede yumuşatma atlanır — aksi halde kamera her oyun
        /// açılışında dünyanın sıfır noktasından hedefine doğru süzülürdü.
        /// </summary>
        public bool Initialized;
    }
}
