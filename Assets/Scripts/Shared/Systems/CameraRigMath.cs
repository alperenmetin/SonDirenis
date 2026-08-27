using Unity.Mathematics;

namespace SonDirenis.Shared
{
    /// <summary>
    /// Kamera duruşunun saf matematiği.
    ///
    /// Sistemden ayrı bir statik sınıf olması bilinçli: kamera sistemi Unity'nin
    /// <c>Camera</c> nesnesine dokunmak zorunda (yönetilen kod, test edilemez), ama
    /// "kamera nereye bakmalı" sorusu saf bir hesap — burada durunca EditMode'da
    /// doğrulanabiliyor.
    /// </summary>
    public static class CameraRigMath
    {
        /// <summary>
        /// İstenen kamera duruşunu hesaplar.
        /// </summary>
        /// <param name="blend">0 = Kale Modu, 1 = Hero Modu.</param>
        /// <param name="castleFocus">Kale Modu'nda bakılan nokta (Ana Kule).</param>
        /// <param name="heroPosition">Hero'nun konumu.</param>
        /// <param name="heroRotation">Hero'nun bakış yönü — omuz kamerası buna göre döner.</param>
        public static void DesiredPose(in CameraRigConfig ayar, float blend,
                                       float3 castleFocus, float3 heroPosition,
                                       quaternion heroRotation,
                                       out float3 position, out quaternion rotation)
        {
            blend = math.saturate(blend);

            float3 kaleKonum = castleFocus + ayar.CastleOffset;
            quaternion kaleDonus = quaternion.Euler(
                math.radians(ayar.CastlePitchDegrees), 0f, 0f);

            // Hero ofseti HERO'NUN yerel uzayında: Hero dönünce kamera da onunla dönsün,
            // dünya eksenine sabitlenmiş bir arkadan-bakış olmasın.
            float3 heroKonum = heroPosition + math.mul(heroRotation, ayar.HeroOffset);
            quaternion heroDonus = math.mul(
                heroRotation,
                quaternion.Euler(math.radians(ayar.HeroPitchDegrees), 0f, 0f));

            position = math.lerp(kaleKonum, heroKonum, blend);
            rotation = math.slerp(kaleDonus, heroDonus, blend);
        }

        /// <summary>
        /// Geçiş oranını hedefe doğru ilerletir.
        ///
        /// Kare hızından bağımsız olması için üstel yumuşatma kullanılıyor — düz
        /// <c>lerp(a, b, hız * dt)</c> yüksek kare hızında farklı, düşükte farklı
        /// hızlanır ve his kare hızına göre değişir.
        /// </summary>
        public static float AdvanceBlend(float current, float target, float speed, float dt)
        {
            if (speed <= 0f)
            {
                return target;
            }

            float t = 1f - math.exp(-speed * dt);
            return math.lerp(current, target, math.saturate(t));
        }
    }
}
