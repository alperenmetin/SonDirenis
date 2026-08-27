using System;
using System.IO;
using UnityEngine;

namespace SonDirenis.Core
{
    /// <summary>
    /// Kalıcı ilerlemenin nereye yazıldığı.
    ///
    /// Arayüz olması bilinçli: EditMode testleri gerçek diske yazmamalı. Testler
    /// <see cref="MetaSave.Store"/>'u <see cref="InMemoryMetaSaveStore"/> ile
    /// değiştirip aynı mantığı dosya sistemi olmadan doğruluyor.
    /// </summary>
    public interface IMetaSaveStore
    {
        MetaSaveData Load();

        void Save(MetaSaveData data);
    }

    /// <summary>
    /// Oyunun gerçek kaydı: <c>Application.persistentDataPath</c> altında JSON.
    ///
    /// JSON seçildi çünkü bozulduğunda elle bakılabiliyor/onarılabiliyor — solo
    /// geliştiricide bu, binary'nin performans avantajından daha değerli. Save dosyası
    /// birkaç yüz bayt, hız hiç sorun değil.
    /// </summary>
    public sealed class FileMetaSaveStore : IMetaSaveStore
    {
        public const string DosyaAdi = "son-direnis-meta.json";

        private static string Yol => Path.Combine(Application.persistentDataPath, DosyaAdi);

        public MetaSaveData Load()
        {
            try
            {
                if (!File.Exists(Yol))
                {
                    return new MetaSaveData();
                }

                var veri = JsonUtility.FromJson<MetaSaveData>(File.ReadAllText(Yol));

                if (veri == null)
                {
                    return new MetaSaveData();
                }

                if (veri.UnlockedNodes == null)
                {
                    veri.UnlockedNodes = new System.Collections.Generic.List<int>();
                }

                return veri;
            }
            catch (Exception hata)
            {
                // Bozuk/okunamayan kayıt oyunu açılmaz hâle getirmemeli. Sıfırdan
                // başlamak, açılışta çökmekten iyidir; uyarı Console'da kalır.
                Debug.LogWarning($"Meta kayıt okunamadı, sıfırdan başlanıyor: {hata.Message}");
                return new MetaSaveData();
            }
        }

        public void Save(MetaSaveData data)
        {
            try
            {
                File.WriteAllText(Yol, JsonUtility.ToJson(data, prettyPrint: true));
            }
            catch (Exception hata)
            {
                Debug.LogError($"Meta kayıt yazılamadı: {hata.Message}");
            }
        }
    }

    /// <summary>Testler için: diske hiç dokunmaz.</summary>
    public sealed class InMemoryMetaSaveStore : IMetaSaveStore
    {
        private MetaSaveData _veri = new MetaSaveData();

        /// <summary>Kaç kez yazıldı — "gereksiz yere kaydediliyor mu" testleri için.</summary>
        public int SaveCount { get; private set; }

        public MetaSaveData Load()
        {
            return new MetaSaveData
            {
                Version = _veri.Version,
                HeroSkillPoints = _veri.HeroSkillPoints,
                TowerSkillPoints = _veri.TowerSkillPoints,
                UnlockedNodes = new System.Collections.Generic.List<int>(_veri.UnlockedNodes),
            };
        }

        public void Save(MetaSaveData data)
        {
            SaveCount++;
            _veri = new MetaSaveData
            {
                Version = data.Version,
                HeroSkillPoints = data.HeroSkillPoints,
                TowerSkillPoints = data.TowerSkillPoints,
                UnlockedNodes = new System.Collections.Generic.List<int>(data.UnlockedNodes),
            };
        }
    }

    /// <summary>
    /// Kullanılacak deponun tek adresi. Oyun açılışında varsayılan dosya deposu;
    /// testler bunu değiştirip geri koyar.
    /// </summary>
    public static class MetaSave
    {
        public static IMetaSaveStore Store { get; set; } = new FileMetaSaveStore();
    }
}
