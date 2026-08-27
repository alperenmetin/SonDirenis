# Proje Durumu — 28 Ağustos 2026

Bu dosya projenin güncel durumu. İki tur çalışma var: gece planındaki 10 görev, ve
Tosbaga'nın revizyonundan sonraki ikinci tur.

**Son durum: 131 EditMode testi, 131'i geçiyor, 0 derleme hatası.**

```powershell
powershell -File Tools\dogrula.ps1
```

---

## Tur 1 — Gece planı (10/10 görev)

| # | Görev | Commit |
|---|---|---|
| 1 | Git/LFS bitirildi, ilk commit | `f3cbd25`, `93c1de5` |
| 2 | Doğrulama hattı + iskelet derlemesi | `9b90e12` |
| — | DOTS paketleri kuruldu | `dd5eec1` |
| 3 | `ArcherUnitSystem` (Ana Kule + Gerilim Okçuları, tek kod) | `3851237` |
| 4 | `EchoPulseSystem` (Yankı Kulesi) | `4647a96` |
| 5 | `ThreadWhipSystem` (İplik Kırbacı) | `988fdda` |
| 6 | `FlameBurstSystem` (Alev Kulesi) | `b43f1bc` |
| 7 | Hero hareket + kombo | `fbcb202` |
| 8 | Önsezi Sıçraması | `a885c94` |
| 9 | Hedefleme/mod bağlantısı | `3190929` |
| 10 | Dalga/Dinlenme + kart + ekonomi | `5631cd1` |

## Tur 2 — Tosbaga'nın revizyonu ve devamı

| Konu | Commit |
|---|---|
| **Yankı Kulesi artık hasar veriyor** + `DamageSource` enum'a geçiş | `933e826` |
| **Ekonomi yeniden yapılandırıldı** + kalıcı save katmanı | `557ed94` |
| **Düşmanların tamamı** (kolidor hareketi, saldırı, dalga spawn'ı) | `763c54a` |
| **Skill ağaçları** (hero + kule, kalıcı puanlarla) | `17bce10` |
| Run bitişi (permadeath) + kule dikme + doküman revizyonu | `0e6667e` |

---

## Ekonomi modeli (REVİZE — Mekanikler.md de güncellendi)

| Kaynak | Ömür | Nereden | Nereye |
|---|---|---|---|
| **Para** | Run-içi, run bitince kaybolur | Her öldürme | **Sadece kule satın alma** |
| **Hero Puanı** | **Kalıcı** | Hero'nun öldürdükleri | Hero skill ağacı |
| **Kule Puanı** | **Kalıcı** | Kulelerin öldürdükleri | Kule skill ağacı |

- Hero ölse bile puanlar kalır — roguelite ilerleme hissi buradan geliyor.
- Puanlar birbirine dönüştürülemez (iki test kilitliyor).
- Kayıt: `%APPDATA%/../LocalLow/<şirket>/<oyun>/son-direnis-meta.json`
  (`Application.persistentDataPath`). Bozuk kayıt oyunu açılmaz yapmıyor.

---

## Unity'de ELLE yapman gerekenler

Kodun tamamı mantık düzeyinde test edildi ama **hiçbir şey henüz sahnede görünmüyor.**
Prefab/SubScene authoring Editor işi.

### 1. Prefab ve sahne kurulumu

- [ ] Bir **SubScene** aç (baking bunsuz çalışmaz).
- [ ] **Ok prefab'ı**: küçük mesh + `ArrowAuthoring`.
- [ ] **Düşman prefab'ı**: `EnemyAuthoring` (can, hız, saldırı menzili/hasarı burada).
      Bir tanesinde `StartsHidden` işaretle → Yankı Kulesi'nin açığa çıkarması görünsün.
- [ ] **Ana Kule**: `MainTowerAuthoring` + `ArcherTowerAuthoring` (UnitCount 3,
      `ArrowPrefab` atanmış).
- [ ] **Dört kule prefab'ı**: `ArcherTowerAuthoring` (Gerilim Okçuları: UnitCount 2,
      hasar ~2.5x), `EchoTowerAuthoring`, `ThreadWhipTowerAuthoring`, `FlameTowerAuthoring`.
- [ ] **Hero**: `HeroAuthoring`. Test için `StartDeployed` işaretle.
- [ ] **Kolidor**: `LanePathAuthoring` — altına boş GameObject'ler koy, onları sürükleyerek
      yolu çiz. Scene view'da mavi çizgiyle görünür.
- [ ] **Dalga yöneticisi**: sahnede TEK `WaveDirectorAuthoring`. Doldurulacaklar:
      `EnemyPrefab`, dört kule prefab'ı, spawn noktası, başlangıç parası, ödüller.
- [ ] **Skill ağacı**: sahnede TEK `SkillTreeAuthoring`. Düğümleri Inspector'dan gir.
      **Düğüm id'leri kalıcı kayda yazılıyor — yayınlanmış bir id'yi değiştirme.**
- [ ] Birkaç **`TowerSlotAuthoring`** slot.

### 2. Hissi test etmen gerekenler (otomatik test yakalayamaz)

- [ ] **Kombo zamanlaması** (`SwingDuration` 0.45 / `HitTime` 0.18) — ağır mı, uçuk mu?
- [ ] **Önsezi Sıçraması** (1.2 sn / 6 sn bekleme / 2.2x hız) — "acil durum butonu" mu,
      çok mu cömert?
- [ ] **Alev telegraf süresi** (0.8 sn) — kaçmak mümkün ama kolay olmamalı.
- [ ] **Yankı dalgası hızı** (8 m/s) ve yeni **hasarı** (12) — kule artık ATTACK+SUP,
      çok mu güçlü oldu?
- [ ] **Düşman hızı/saldırı hızı** — baskı hissi doğru mu?
- [ ] **Girdi:** WASD + J/sol tık (saldırı) + boşluk (sıçrama); gamepad sol çubuk +
      Batı/Güney.

---

## Hâlâ eksik olanlar

| Konu | Durum |
|---|---|
| **Kamera** | YOK. Ne top-down ne 3. şahıs. En büyük eksik. |
| **UI** | YOK. Kart satın alma ve skill açma birer istek kuyruğu olarak duruyor; UI onları doldurmalı. |
| **Animasyon / görsel geri bildirim** | YOK. Telegraf göstergesi, vuruş efekti, ses — hiçbiri. |
| **Unity Physics collider'ları** | Ok/kırbaç/patlama teması mesafe hesabıyla. Işkalanabilirlik korunuyor ama gerçek collider değil. |
| **Hero karakter kontrolcüsü** | Çarpışmasız kinematik. Zemin/duvar yok. |
| **Aynı-okul bonusu** | Tasarımda TBD, kodda yok. |
| **Denge** | Tüm sayılar placeholder, hiçbir dengeleme yapılmadı. |
| **Performans stres testi** | Yapılmadı. Hedefleme hâlâ kaba `O(kule × düşman)`. |

---

## Bulunan gerçek hatalar (hepsi düzeltildi)

1. **Ok prefab'ı atanmamış kule bütün simülasyonu düşürüyordu** (`Instantiate(Entity.Null)`).
   Artık sessizce ateş etmiyor, Baker uyarı basıyor.
2. **`FromTower` bool'u düşmanlar hasar vermeye başlayınca yetersiz kaldı** — "kule değil"
   artık "Hero" demek olmuyordu, öldürme kredisi yanlış hesaplanacaktı. `DamageSource`
   enum'una geçildi.
3. **Test harness'ı `InitializationSystemGroup`'u hiç güncellemiyordu** — kalıcılık
   sessizce çalışmıyordu, iki test yakaladı.
4. **`.meta` dosyaları eksikti** (GUID kararlılığı).
5. **`Docs/Mimari.md` iki yerde güncel değildi**: doğrulama komutundaki `-quit`, ve
   `com.unity.charactercontroller`'ın "deneysel 1.0.0-exp.22" notu (güncel: 1.4.5, kararlı).

---

## Doğrulama hattı hakkında bilmen gerekenler

`Tools/dogrula.ps1` üç engeli hallediyor (üçü de fiilen tökezletti):

1. `-runTests` ile `-quit` birlikte kullanılmamalı.
2. **Unity Editor'ün açık kalabilir** — doğrulama `C:\Users\tosbaga\SonDirenis-dogrulama`
   ayna projesinde koşuyor, proje kilidine takılmıyor.
3. `Unity.exe` Windows'ta anında detach ediyor; `Start-Process -Wait` şart.

`batch.log`'daki erken `Application will terminate with return code 1` satırı **yanıltıcı**
— Unity'nin dolgu satırı. Karar için `test-sonuc.xml`'e bak.

Ayna proje `.meta` dosyalarını orada üretiyor; yeni dosya ekleyince geri kopyalanmalı.

---

## Sıradaki iş için önerim

1. **Sahne/prefab kurulumu** (yukarıdaki liste) — kodun hiçbiri görünmeden ilerlemek riskli.
   Bu tamamlandığında oyun döngüsü fiilen kapanıyor: düşman doğuyor, yürüyor, kuleler
   vuruyor, ölen düşman para+puan veriyor, dalga bitince kart çıkıyor, kule dikiliyor.
2. **Kamera** — oynanabilirliğin önündeki tek yapısal engel.
3. **Performans stres testi (100+ düşman).** Mekanikler.md "en büyük teknik risk, gün 1'de"
   diyor ve haklı. Hedefleme kaba tarama, `TODO(performans)` işaretli.
4. UI (kart seçimi + skill ağacı ekranı).
