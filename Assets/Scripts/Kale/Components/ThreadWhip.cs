using Unity.Entities;
using Unity.Mathematics;

namespace SonDirenis.Kale
{
    /// <summary>
    /// İplik Kırbacı (Dokutekçiler okulu) — ATTACK tipi.
    ///
    /// Hitscan DEĞİL: hızla uzayıp geri çekilen gerçek bir hat. Boyunca temas ettiği HER
    /// düşmana hasar verir — bir hatta dizili birçok düşmanı aynı anda vurur
    /// (Docs/Mekanikler.md). Tek hedefli bir saldırı değil, bu kulenin bütün karakteri bu.
    /// </summary>
    public struct ThreadWhipConfig : IComponentData
    {
        /// <summary>İki savuruş arası süre (saniye).</summary>
        public float LashInterval;

        /// <summary>Kırbacın uzayabildiği azami boy (metre).</summary>
        public float MaxLength;

        public float ExtendSpeed;
        public float RetractSpeed;

        public float Damage;

        /// <summary>Hattın kalınlığı — bu mesafeye kadar yakındaki düşmana değer.</summary>
        public float HitRadius;
    }

    /// <summary>İplik Kırbacı'nın çalışma anı durumu.</summary>
    public struct ThreadWhipState : IComponentData
    {
        public float Cooldown;
    }

    /// <summary>
    /// Savrulmakta olan tek bir kırbaç.
    ///
    /// Yön savuruş ANINDA kilitlenir ve bir daha değişmez — kırbaç fiziksel bir nesne,
    /// hedefi takip eden güdümlü bir şey değil. Düşman yana kaçarsa ıskalar.
    /// </summary>
    public struct ThreadWhip : IComponentData
    {
        public float3 Origin;

        /// <summary>Birim yön vektörü, savuruşta kilitlenir.</summary>
        public float3 Direction;

        public float Length;
        public float MaxLength;
        public float ExtendSpeed;
        public float RetractSpeed;

        public float Damage;
        public float HitRadius;

        /// <summary>Uzuyor mu (aksi halde geri çekiliyor).</summary>
        public bool Extending;

        public Entity Source;
    }

    /// <summary>
    /// Bu savuruşta ZATEN vurulmuş düşmanlar.
    ///
    /// Kırbaç birden çok frame boyunca yaşadığı için, kayıt tutulmazsa hat üzerindeki
    /// düşman her frame yeniden hasar alırdı. Kayıt sayesinde davranış doğru olanı
    /// oluyor: savuruş başına düşman başına BİR vuruş, ama hat üzerindeki HERKESE.
    /// </summary>
    [InternalBufferCapacity(8)]
    public struct WhipHitRecord : IBufferElementData
    {
        public Entity Value;
    }
}
