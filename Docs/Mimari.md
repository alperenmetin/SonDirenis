---
baslik: Son Direniş — Mimari ve Tasarım İlkeleri
tur: Mimari Kararı
oyun: Son Direniş
durum: Karar Verildi
etiketler: [mimari, son-direnis, dots, ecs, unity]
---

# 🏗️ Son Direniş — Mimari ve Tasarım İlkeleri

> Bu not tek doğruluk kaynağıdır. Codex'e (ya da başka birine) yeni bir mekanik devredilirken
> önce bu doküman verilir/referans gösterilir. Proje: [[03-Projeler/Son-Direnis]].

> Oynanış mekanikleri ("ne") için: [[03-Projeler/Son-Direnis-Mekanikler|Oynanış Mekanikleri]].

## Karar (27 Ağustos 2026, Tosbaga ile birlikte)

- **ECS kapsamı: Tam DOTS/ECS her yerde** — Kale Modu VE Hero Modu, hero kontrolü dahil.
  Hibrit (Hero'yu klasik MonoBehaviour'da tutmak) daha az sürtünmeli olurdu ama tutarlılık
  ve performans tavanı için tam ECS seçildi. *Risk:* solo geliştirici için DOTS'un
  input/animasyon/kamera tarafında daha yüksek karmaşıklık maliyeti var — aşağıdaki
  "Açık riskler" bölümüne bak.
- **Hero Modu kamerası: üçüncü şahıs 3D aksiyon.**
- **Doğrulama: ikisi birden** — Unity batchmode ile otomatik derleme/EditMode testi +
  Tosbaga'nın aralıklı elle Play-mode testi (jam projelerindeki dangerBand-pivot tarzı
  görsel/his hatalarını yakalamak için, otomatik test bunu yakalayamaz).

## Neden bu proje jam projelerinden farklı bir yaklaşım gerektiriyor

Critical Mix ve CROSS, Cowork'ten (bulut, Unity'siz) geliştirildiği için "sıfır prefab,
sıfır Inspector referansı, her şey runtime'da kodla kurulur" kuralına uydu — Unity'ye
erişim yoktu, tek doğrulama yolu mcs shim + Python simülasyonuydu.

**Son Direniş öyle değil:** Codex de Claude Code da artık YEREL çalışıyor, aynı makinede
gerçek Unity kurulu. Bu şu demek: SubScene/Baker workflow, Inspector'da authoring,
`Unity.exe -batchmode` ile gerçek derleme + gerçek EditMode testi mümkün. Jam'lerin
kısıtlaması burada YOK — eski alışkanlığı buraya taşımayalım.

## Proje/Klasör Yapısı

```
Assets/
  Scripts/
    Core/       — paylaşılan bileşenler, singleton'lar, ortak yardımcılar
      Components/
      Systems/
      Authoring/
    Kale/       — tower defense simülasyonu (dalga, kule, mermi, ekonomi)
      Components/
      Systems/
      Authoring/
    Hero/       — üçüncü şahıs aksiyon (hareket, saldırı, yetenekler)
      Components/
      Systems/
      Authoring/
    Shared/     — Kale ve Hero'nun ikisinin de kullandığı (can, hasar, ölüm gibi)
      Components/
      Systems/
  Tests/
    EditMode/   — derleme + mantık testleri (Unity Test Framework)
```

Her klasör kendi `.asmdef`'ine sahip (`SonDirenis.Core`, `SonDirenis.Kale`,
`SonDirenis.Hero`, `SonDirenis.Shared`, `SonDirenis.Tests.EditMode`). *Why:* Codex'e "Kale
Modu'na X ekle" dendiğinde hangi klasöre/hangi assembly'ye dokunacağı belirsiz olmasın;
ayrıca yanlış modüle bağımlılık eklenirse (örn. Kale, Hero'nun iç detayına referans verirse)
derleme hatası olarak hemen görünür — mimari sınır derleyici tarafından uygulanmış olur.

## ECS Temel İlkeleri (SOLID'in bu bağlamdaki karşılığı)

- **Component = saf veri.** `struct`, mantık yok, mümkün olduğunca unmanaged (Burst uyumlu).
  Bir component tek bir tutarlı veri parçasını temsil eder — "Tanrı component" yok
  (örn. `TowerStats` ayrı, `TowerTargetingState` ayrı; tek bir dev `TowerData` değil).
- **System = saf mantık, tek sorumluluk.** Bir sistem tek bir simülasyon adımını yapar
  (`TowerTargetingSystem`, `TowerFireSystem`, `ProjectileMoveSystem` — tek bir "TowerSystem"
  her şeyi yapan dev sistem değil). Varsayılan: `ISystem` + `[BurstCompile]` +
  `IJobEntity`/`IJobChunk`. `SystemBase` (managed) sadece input okuma, ses tetikleme, UI,
  asset yükleme gibi Unity API'sine dokunması gereken yerlerde.
- **Kompozisyon, kalıtım değil.** Yeni bir kule tipi = yeni component + yeni baker, mevcut
  sistemin içine `if (towerType == ...)` dallanması eklemek değil. Açık/Kapalı ilkesinin
  ECS karşılığı budur.
- **Açık bağımlılık, gizli sıralama değil.** Sistemler birbirine doğrudan referans vermez;
  `[UpdateInGroup]`/`[UpdateBefore]`/`[UpdateAfter]` ile SystemGroup içinde açıkça sıralanır.
  Çapraz sistem konfigürasyonu bir singleton entity/component üzerinden okunur (blackboard
  deseni), doğrudan sistem-sistem referansı yok.
- **Event/komut deseni.** Klasik C# event yok (ECS'te anlamsız) — bir sistemin yazıp aynı
  frame içinde başka sistemlerin okuduğu `NativeQueue<T>`/enableable component tabanlı
  event kuyruğu kullan (örn. `TowerPlacedEvent`, `EnemyKilledEvent`). Kuyruk her frame sonunda
  temizlenir.

## Veri Odaklı Denge (jam alışkanlığının devamı, ama Editor'lü versiyonu)

Critical Mix'teki `LevelDef`/CROSS'taki `Data.cs` deseni işe yaramıştı (level-başına ayrı
denge, kod içinde merkezi tablo). Aynı fikir burada da geçerli ama artık Editor var:
Authoring MonoBehaviour + Baker ile SubScene'de veri tanımlanır (örn. `TowerDefAuthoring`
Inspector'da doldurulur → Baker onu `TowerDefComponent`'e çevirir). Denge verisi hâlâ tek
bir yerden okunabilir/versiyonlanabilir kalır, ama artık elle JSON/kod yazmak yerine
Inspector'dan girilebilir — Tosbaga'nın kendisi de balans ayarlarken Unity'yi açıp
değiştirebilir, her seferinde Codex'e gerek kalmaz.

## Fizik ve Karakter Kontrolcüsü

- **Unity Physics** (DOTS-native) kullan, klasik Rigidbody/PhysX değil — Kale (mermi/alan
  çarpışmaları) ve Hero (karakter çarpışması) aynı fizik dünyasında tutarlı çalışsın.
- **Hero karakter kontrolcüsü için `com.unity.charactercontroller` paketi** başlangıç noktası
  ([resmi dokümantasyon](https://docs.unity3d.com/Packages/com.unity.charactercontroller@1.0/manual/index.html)).

  **GÜNCELLEME (27 Ağustos 2026):** Bu bölümün "paket hâlâ deneysel (1.0.0-exp.22), API
  kararsız olabilir" notu **artık geçerli değil**. Kurulu sürüm **1.4.5** — kararlı sürüm
  hattında, Unity 2022.3+ destekliyor (bu proje 6.3). Yani "deneysel paket riski"
  düşünüldüğünden küçük.

  *Gerçek engel başka çıktı:* paket, Unity Physics dünyası + collider'lı prefab authoring
  gerektiriyor; ikisi de Editor işi. O yüzden ilk Hero prototipi `IJobEntity` tabanlı elle
  yazılmış, çarpışmasız kinematik bir kontrolcüyle yapıldı (`HeroMovementSystem`) —
  EditMode'da doğrulanabilir olsun diye. Girdi→istenen hız dönüşümü,
  `KinematicCharacterAspect`'e geçilirken aynen kullanılabilir; değişecek olan sadece
  hareketin fiziğe uygulanma biçimi.

## Doğrulama Hattı

**Otomatik (her devredilen görevden sonra Codex/Claude Code çalıştırır):**

Tek komut — `Tools/dogrula.ps1`. Çıkış kodu: `0` geçti, `1` test kaldı, `2` derleme hatası,
`3` Unity sonuç üretemedi.

```powershell
powershell -File Tools\dogrula.ps1
```

Betik üç şeyi halleder — üçü de 27 Ağustos 2026'da fiilen tökezletti, sırayla teşhis edildi:

1. **`-quit` YOK.** Unity Test Framework dokümantasyonu `-runTests` ile `-quit`'in birlikte
   kullanılmamasını söylüyor: Unity testler bitince kendi çıkar, `-quit` testler koşmadan
   kapanmaya sebep olabiliyor. (Bu bölümün ilk sürümündeki snippet `-quit` içeriyordu, yanlıştı.)
2. **Ayna proje.** Unity Editor projeyi açıkken proje klasörünü kilitler; `-batchmode` projeyi
   açamadan çıkar. Betik `Assets/`, `Packages/`, `ProjectSettings/` klasörlerini
   `C:\Users\tosbaga\SonDirenis-dogrulama` ayna projesine robocopy `/MIR` ile kopyalayıp
   doğrulamayı orada koşar — böylece Tosbaga'nın açık Editor'ü kapatılmak zorunda kalmaz.
   Ayna projenin kendi `Library/`'si kalıcı, sonraki koşular hızlı (~40 sn).
3. **`Start-Process -Wait`.** `Unity.exe` Windows'ta GUI-subsystem bir uygulama —
   `& $Unity ...` çağrısı ANINDA döner, PowerShell beklemez. Beklemeden sonucu okumaya
   çalışmak "dosya yok" hatası verir.

Ayrıca `batch.log`'da erken bir yerde duran
`Application will terminate with return code 1` satırı **yanıltıcıdır** — Unity'nin önceden
ayırdığı dolgu satırı, koşu başarılıysa arkasından normal log devam eder. Gerçek karar için
`test-sonuc.xml`'e ve `error CS` taramasına bak, bu satıra değil.

Ayna proje bir yan etki bırakıyor: Unity `.meta` dosyalarını orada üretir. Yeni dosya
eklendiğinde üretilen `.meta`'ları kaynak projeye geri kopyala (GUID kararlılığı için
`.meta` dosyaları commit'lenmeli).

([Unity Test Framework komut satırı referansı](https://docs.unity3d.com/Packages/com.unity.test-framework@1.0/manual/reference-command-line.html))
Derleme hatası varsa test koşmadan önce zaten `batch.log`'da görünür. Codex her yeni
sistem/mekanik eklediğinde en az bir EditMode testi de yazmalı (örn. "3 dalga sonra
ekonomi X olmalı" gibi mantık testleri) — jam'lerdeki `_dogrulama/*.py` alışkanlığının
C#/Unity içi karşılığı.

**Elle (Tosbaga, belirli kilometre taşlarında):** Otomatik test mantığı doğrular ama
"hissi" doğrulamaz — kamera açısı, animasyon zamanlaması, görsel okunabilirlik gibi şeyler
için Unity'de Play'e basıp birkaç dakika oynaman gerekecek. Critical Mix'teki dangerBand
pivot hatası tam olarak bu türden bir şeydi, otomatik test yakalamazdı.

## Git + LFS

`Son-Direnis.md`'nin kendi hedef listesinde zaten var ("git+LFS iskeleti", henüz
yapılmamış) — DOTS SubScene'ler ve gerçek 3D model/doku varlıkları geldiğinde repo hızla
büyür. Bu, Codex'e ilk devredilecek işin bir parçası olmalı: `.gitattributes` ile
`*.fbx, *.png, *.wav, *.mp3, *.psd` (ve varsa `.unity`/`.prefab` büyükse) için LFS izleme.

## Mod Mimarisi — ÇÖZÜLDÜ (27 Ağustos 2026): Eş Zamanlı Simülasyon

Tosbaga'nın oyun tasarımını anlatmasıyla netleşti: Kale ve Hero **ayrık mod değil** — Hero'ya
geçince Kale simülasyonu (düşman spawn/pathfinding, kule hedefleme/ateş, mermi fiziği)
**durmuyor, aynı anda devam ediyor**. "Mod" aslında sadece üstüne binen ince bir durum
katmanı. Bu, önceki taslaktaki "GameModeSingleton ile SystemGroup aç/kapa" fikrini geçersiz
kılıyor — onun yerine:

- **Tüm Kale sistemleri her zaman çalışır.** `KaleSimulationSystemGroup` diye ayrı, koşullu
  açılıp kapanan bir grup YOK — tek bir sürekli `SimulationSystemGroup` var, içinde hem Kale
  hem Hero sistemleri hep aktif.
- **Kamera/girdi yönlendirmesi** — `HeroDeployedTag` (ya da bir `GameViewState` singleton'ı):
  Hero sahada mı değil mi, kamera/input sistemi bunu okuyup ya top-down kamerayı ya da
  3. şahıs omuz kamerasını sürer. Kale Modu'nda girdi kart/kule yerleştirmeye gider, Hero
  sahadayken hareket/saldırıya gider.
- **Düşman hedefleme önceliği** — mevcut düşman AI/hedefleme sisteminin İÇİNDE bir dallanma:
  `HeroDeployedTag` varsa ve Hero belirli bir öncelik/menzil içindeyse hedef Hero, yoksa
  hedef Ana Kule. Ayrı bir sistem değil, var olan hedefleme sisteminin okuduğu bir bayrak.
- **Dost ateşine bağışıklık** — hasar çözümleme sisteminde, kaynağı "kule" olan hasarın
  hedefi Hero ise bir `ImmuneToAllyDamage` (ya da eşdeğeri) kontrolüyle uygulanmıyor.
- **Kule inşa/build UI gate'i daha dar:** sadece `HeroDeployedTag` yok değil, AYRICA bir
  `WavePhase` durumu (`DalgaFazi` / `DinlenmeTuru`) gerekiyor — kart/kule yerleştirme sadece
  `KaleModu AND DinlenmeTuru` iken açık (dalga sürerken de kapalı, [[03-Projeler/Son-Direnis-Mekanikler|
  Oynanış Mekanikleri]]'nde netleşti).

*Why:* Bu, ECS'in tam olarak güçlü olduğu yer — yeni bir "mod" eklemek yeni bir SystemGroup
açıp kapamak değil, var olan birkaç sistemin okuduğu birkaç bayrak/singleton'ı değiştirmek.
Sistemler arası açık bağımlılık ilkesiyle de tutarlı (bkz. yukarıdaki ECS ilkeleri).
*How to apply:* Yeni bir kule/düşman tipi eklerken "Hero modunda farklı davranmalı mı"
sorusunu sor — çoğu zaman cevap hayır olacak, çünkü kuleler zaten hep aktif.

## Hedefleme / Kolidor Modeli — Kule Component Tasarımına Etkisi

[[03-Projeler/Son-Direnis-Mekanikler|Oynanış Mekanikleri]]'nde netleşti: düşmanlar SADECE Ana
Kule'ye ya da (sahadaysa) Hero'ya saldırır — **yerleştirilebilir kuleler asla hasar almaz**.
Bunun mimariye doğrudan yansıması:

- Yerleştirilebilir kule entity'lerinde **Health/HP component'i yok** — gereksiz veri.
- Tüm yerleştirilebilir kuleler **ATTACK ya da SUP** tipinde; tank/defense tipi bir kule
  component seti bilerek YAZILMAYACAK (rezerve fikirler bir generalin Ana Kale mekaniği
  olarak ileride gelebilir, ayrı bir konu).
- Düşman AI'sının hedef seçimi iki entity'den birine sabit: Ana Kule ya da Hero (varsa) —
  yerleştirilebilir kuleler düşman hedefleme sorgusuna hiç girmez.

## Kule Tipi Mimarisi (composition-over-inheritance'ın somut hali)

Ortak `TowerTargetingSystem` (tüm kuleler paylaşır — `TowerRangeComponent`'e göre menzile
giren düşmana otomatik kilitlenir) + her kule tipi için ayrı, dar kapsamlı bir saldırı
sistemi:

- `ArcherUnitSystem` — **Ana Kule'nin kendi okçuları VE Gerilim Okçuları kulesi aynı sistem**
  (tek kod, iki farklı `ArcherUnitConfig`: Ana Kule = çok/sıradan, Gerilim Okçuları =
  az/güçlü-hızlı). Bağımsız birim başına gerçek ok (Unity Physics yörünge/çarpışma), iniş
  noktasındaki düşmana hasar. Object pool'dan alınır, ok isabet/menzil dışı kalınca pool'a döner.
- `EchoPulseSystem` — Yankı Kulesi (**ATTACK + SUP**). Genişleyen halkasal alan, ön kenarının
  temas ettiği tüm düşmanlara **hasar** + yavaşlatma + gizli düşmanı açığa çıkarma uygular.
  *Bu satırın geçmişi:* ilk taslak "hasar verir" diyordu, düzeltilip "hasar VERMEZ" yapıldı,
  sonra 28 Ağustos 2026'da Tosbaga tasarımı revize edip hasarı geri getirdi. Şu anki doğru
  hâli: hasar VAR, destek etkileri de duruyor. Kodda `EchoPulseConfig.Damage = 0` bırakmak
  kuleyi tekrar saf SUP yapar — o yol test edilmiş durumda.
- `ThreadWhipSystem` — İplik Kırbacı (ATTACK tipi). Kısa menzilli değil — hızlı uzayıp geri
  çekilen, GERÇEK bir hat/collider. Boyunca temas ettiği HER düşmana hasar (multi-hit çizgi
  sorgusu, tek hedef değil).
- `FlameBurstSystem` — Alev Kulesi (ATTACK tipi). Telegraflı (kısa gecikmeli) tek seferlik
  alan patlaması — düşman gecikme sırasında bölgeden kaçarsa hasar almaz.

Her biri kendi component setini Authoring/Baker ile alır (`ArcherUnitConfig`,
`EchoPulseConfig`, `ThreadWhipConfig`, `FlameBurstConfig`) — yeni kule tipi = yeni component +
yeni sistem, mevcut sistemlere dallanma eklemek değil. **Hiçbirinde Health component'i yok**
(yukarıdaki Hedefleme/Kolidor bölümüne bak).

## Run-İçi Ekonomi vs. Kalıcı Meta-İlerleme (DÜZELTME — ilk taslak yanlış anlamıştı)

Uploaded dokümanlar netleşince ortaya çıktı: **Hero Parası VE Kule Parası ikisi de run-içi**
(tek bir oturum boyunca kazanılıp harcanan ekonomi), "kule kalıcı / hero geçici" değil. Hero
ölürse harcanmamış Hero Parası kayboluyor; Kule Parası'nın ölümden etkilenip etkilenmediği
**TBD**. Bunun ÜSTÜNDE, ayrı ve büyük ölçüde tanımsız bir **meta-ilerleme** katmanı var
(run'lar arası kalıcı — açılan hero'lar, kalıcı yükseltmeler) — Hero öldüğünde bunun korunup
korunmadığı da **TBD** (bkz. [[03-Projeler/Son-Direnis-Mekanikler|Oynanış Mekanikleri]]'ndeki
netleştirilecekler).

Mimari olarak hâlâ iki katman var, ama sınırı farklı yerde:

- **Run-içi katman (ECS World'ün ömrüyle sınırlı):** Hero Parası + Kule Parası, ikisi de
  normal runtime component/singleton'da tutulur, run bitince (ölüm ya da başka bir bitiş
  koşulu) sıfırlanır ya da meta katmana aktarılır — hangisi, TBD.
- **Kalıcı katman (ECS dışı):** düz bir C# serileştirilebilir save yapısı (JSON/binary) —
  meta-ilerleme (açılan hero'lar, kalıcı yükseltmeler) burada tutulur, oyun başında bir
  singleton component'e yüklenir. **İçeriği neredeyse tamamen belirsiz** — bu katmanın
  gerçek şeklini tasarlamak, kod yazmadan önce ayrı bir tasarım görevi.
- **Okul/sınıf sinerjisi** (Hero okulu → ilgili kule buff'ı) veri odaklı bir lookup olarak
  modellenir (`HeroSchool` enum/ID → `TowerSchoolBuffConfig`), yeni okul/sinerji eklemek yeni
  bir sistem değil yeni bir veri satırı olsun diye.

## Açık Riskler / Sonra Netleştirilecekler

- **`com.unity.charactercontroller` deneysel** — yukarıda not edildi, ilk hero prototipinde
  gerçek risk olarak karşımıza çıkabilir.
- **Tam ECS'in solo geliştirici maliyeti** — Tosbaga bu kararı bilerek verdi (tutarlılık için
  hibrit'i reddetti), ama ilk birkaç mekanik yazıldıktan sonra "bu çok sürtünmeli" hissi
  doğarsa Hero tarafını hibride çevirmek hâlâ bir seçenek — kapıyı kapatmıyoruz.
- **Oynanış tarafında hâlâ netleşmemiş noktalar** (bkz. [[03-Projeler/Son-Direnis-Mekanikler|
  Oynanış Mekanikleri]]'ndeki liste) mimariyi büyük ölçüde etkilemez ama ilk mekanik
  görevlerinin kapsamını etkiler.
- **Sözlü/yazılı çelişki — "güvenli geri çağırma":** Tosbaga sözlü anlatımda "Hero'yu güvenle
  geri çağırmak için Ana Kule'ye yakın olmak gerekiyor" dedi, ama yüklenen yazılı dokümanda
  bu mekanik hiç geçmiyor — orada mod geçişi "sadece basit bir animasyon, fonksiyonel
  maliyeti yok" olarak tanımlı (yani her an, konumdan bağımsız serbestçe geçilebiliyor gibi
  okunuyor). Bu, kod yazmadan önce netleştirilmeli — iki farklı mekanik.

## Sırada Ne Var

1. **Proje konumu doğrulandı:** `C:\Users\tosbaga\SonDirenis` — bu, Cowork'e bağlı vault
   klasörünün (`tosbagaa`) DIŞINDA, ayrı bir yer. Codex orada çalışırken bu iki dokümanı
   (Mimari + Mekanikler) otomatik göremez — o yüzden proje köküne (ya da en azından ilgili
   özet) küçük bir `AGENTS.md`/referans dosyası konması gerekecek, ilk devir görevinin parçası.
2. **Oynanış tarafındaki netleştirilecekler** (bkz. [[03-Projeler/Son-Direnis-Mekanikler|
   Oynanış Mekanikleri]]) tam çözülmeden ilk mekanik görevleri (kule saldırı sistemleri,
   Hero hareket/saldırı) devredilmemeli — ama proje **iskeleti** (asmdef'ler, klasör yapısı,
   ortak `TowerTargetingSystem` iskeleti, `SonDirenis.Tests.EditMode` + örnek test,
   `.gitattributes`/LFS) bu netleşmeyi beklemeden kurulabilir, çünkü mekanik detaylarından
   bağımsız.
3. İskelet Codex tarafından kurulup Tosbaga Unity'de açıp doğruladıktan sonra asıl
   mekanikler (kule saldırı sistemleri, dalga/ekonomi, hero hareket/saldırı, skill ağaçları)
   tek tek devredilir — her biri bu iki dokümana referansla.
