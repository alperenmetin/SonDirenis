using Unity.Entities;
using Unity.Mathematics;
using UnityEngine.InputSystem;

namespace SonDirenis.Hero.Systems
{
    /// <summary>
    /// Girdiyi okuyup <see cref="HeroInput"/>'a yazan TEK yönetilen (managed) sistem.
    ///
    /// Mimari'nin kuralı: <c>SystemBase</c> sadece Unity API'sine dokunması gereken
    /// yerlerde. Girdi tam olarak o yer. Bu sistem sayesinde hareket ve kombo sistemleri
    /// saf veri okuyup Burst'te kalabiliyor; testlerde de girdi doğrudan component'e
    /// yazılarak bu sistem devre dışı bırakılabiliyor.
    ///
    /// Girdi cihazlarına doğrudan bakılıyor (InputActions asset'i yerine): asset'in
    /// "Generate C# Class" ayarına ve eylem isimlerine bağımlılık kurmamak için. Gerçek
    /// tuş eşlemesi/rebind gerektiğinde InputActions'a geçilir — o zaman değişen tek yer
    /// bu dosya olur.
    ///
    /// VARSAYIM: klavye WASD + boşluk (sıçrama) + sol tık/J (saldırı) + Tab (mod
    /// değiştir), gamepad sol çubuk + Güney/Batı + Select. His testinde değişebilir.
    /// </summary>
    [UpdateInGroup(typeof(InitializationSystemGroup))]
    public partial class HeroInputSystem : SystemBase
    {
        protected override void OnCreate()
        {
            RequireForUpdate<HeroInput>();
        }

        protected override void OnUpdate()
        {
            float2 hareket = float2.zero;
            bool saldiri = false;
            bool sicrama = false;
            bool modDegis = false;

            var klavye = Keyboard.current;
            if (klavye != null)
            {
                if (klavye.wKey.isPressed) { hareket.y += 1f; }
                if (klavye.sKey.isPressed) { hareket.y -= 1f; }
                if (klavye.dKey.isPressed) { hareket.x += 1f; }
                if (klavye.aKey.isPressed) { hareket.x -= 1f; }

                saldiri |= klavye.jKey.wasPressedThisFrame;
                sicrama |= klavye.spaceKey.wasPressedThisFrame;
                modDegis |= klavye.tabKey.wasPressedThisFrame;
            }

            var fare = Mouse.current;
            if (fare != null)
            {
                saldiri |= fare.leftButton.wasPressedThisFrame;
            }

            var kol = Gamepad.current;
            if (kol != null)
            {
                float2 cubuk = kol.leftStick.ReadValue();
                if (math.lengthsq(cubuk) > math.lengthsq(hareket))
                {
                    hareket = cubuk;
                }

                saldiri |= kol.buttonWest.wasPressedThisFrame;
                sicrama |= kol.buttonSouth.wasPressedThisFrame;
                modDegis |= kol.selectButton.wasPressedThisFrame;
            }

            // Çapraz hareket hızlı olmasın.
            if (math.lengthsq(hareket) > 1f)
            {
                hareket = math.normalize(hareket);
            }

            foreach (var girdi in SystemAPI.Query<RefRW<HeroInput>>())
            {
                girdi.ValueRW.Move = hareket;
                girdi.ValueRW.AttackPressed = saldiri;
                girdi.ValueRW.DashPressed = sicrama;
                girdi.ValueRW.ToggleModePressed = modDegis;
            }
        }
    }
}
