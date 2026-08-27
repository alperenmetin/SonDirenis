using System;
using System.Collections.Generic;

namespace SonDirenis.Core
{
    /// <summary>
    /// Run'lar arası KALICI ilerleme — diske yazılan tek yapı.
    ///
    /// Docs/Mimari.md'nin "Kalıcı katman (ECS dışı): düz bir C# serileştirilebilir save
    /// yapısı" dediği şey bu. Bilerek ECS'ten tamamen bağımsız: entity/component
    /// bilmiyor, sadece düz veri. Böylece save formatı ECS şeması değişince kırılmıyor
    /// ve tersi.
    ///
    /// Run-İÇİ para (kule satın alma) burada YOK — o her run sıfırdan başlıyor.
    /// </summary>
    [Serializable]
    public class MetaSaveData
    {
        /// <summary>
        /// Şema sürümü. Alan eklemek/anlamını değiştirmek gerektiğinde eski kayıtları
        /// tanıyıp göç ettirebilmek için ilk günden var — sonradan eklemek çok geç olur.
        /// </summary>
        public int Version = CurrentVersion;

        public const int CurrentVersion = 1;

        /// <summary>Hero skill ağacında harcanmayı bekleyen puan.</summary>
        public int HeroSkillPoints;

        /// <summary>Kule skill ağacında harcanmayı bekleyen puan.</summary>
        public int TowerSkillPoints;

        /// <summary>Açılmış skill düğümlerinin id'leri (iki ağaç ortak listede).</summary>
        public List<int> UnlockedNodes = new List<int>();
    }
}
