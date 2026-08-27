---
baslik: Son Direniş — Oynanış Mekanikleri
tur: Tasarım Dokümanı
oyun: Son Direniş
durum: Sprint planı yazıldı (13-22 Ağustos), kod tarafı henüz başlamadı
etiketler: [tasarim, son-direnis, mekanik]
---

# 🎮 Son Direniş — Oynanış Mekanikleri

> "Ne" burada, "nasıl" (teknik mimari) [[03-Projeler/Son-Direnis-Mimari|Mimari ve Tasarım
> İlkeleri]]'nde. Dünya/okullar/generaller için [[03-Projeler/Son-Direnis-Evren/Kumas-Evreni|
> Kumaş Evreni]]. Proje: [[03-Projeler/Son-Direnis]].
>
> Kaynak: Tosbaga'nın 27 Ağustos 2026'da yüklediği `sondirenisoyunicerigi.md` ve
> `kumastdherodemotasarimnotu.md` — bu ikisi tek doğruluk kaynağı, aşağıdaki özet onlardan
> türetildi. Bir çelişki görürsen orijinal dokümanlar kazanır.

## Çekirdek Fantazi

Kumaş evreninin dört büyücülük okulundan birinin en güçlü savaşçısını oynuyorsun. Kaledeki
kuleleri yönet, dalgalar arasında kartlarla savunmayı büyüt — düşman ordusu üstüne geldiğinde
kılıcını kuşanıp bizzat sahaya in. **Hero düşerse, direniş de düşer.**

## Durum Makinesi — Kale Modu ⟷ Hero Modu (birbirini dışlar, ama zaman durmuyor)

- **Zaman her zaman gerçek zamanlı akar** — hangi moddaysan ol, düşmanlar beklemiyor, kuleler
  otomatik ateş etmeye devam ediyor. Mod geçişi **"sadece basit bir animasyon, fonksiyonel
  maliyeti/gecikmesi yok"** — yani simülasyon hiç durmuyor, değişen tek şey oyuncunun kontrol
  ettiği/UI'ın açık olduğu şey.
- **Kale Modu (varsayılan):** Kuleler otomatik ateş eder. Kule inşası **serbest değil** —
  sadece Dinlenme Turu'nda çıkan kartlardan.
- **Hero Modu:** Oyuncu = Hero, 3. şahıs aktif kontrol. **Kale yönetimi kilitli, kule
  dikilemez.** Hero sahadayken düşmanlar Ana Kule yerine Hero'ya yöneliyor.
- **Temel Gerilim:** Kale modunda geçirilen her saniye, Hero'nun sahada olmadığı bir saniye —
  ve tersi. Gerçek trade-off, sahte menü seçimi değil.
- **Hero ölürse: run biter** (permadeath, roguelite reset).

## Hedefleme / Kolidor Modeli — KRİTİK

Düşmanlar bir kolidor üzerinden **SADECE Ana Kule'ye** saldırır; Hero sahadaysa hedef Hero'ya
kayar. **Yerleştirilebilir kuleler asla doğrudan saldırıya uğramaz** — düşmanlar yanlarından
geçip gider. Sonuç: tank/kalkan tipi bir yan kule anlamsız (hiç hasar almayacak) — bu yüzden
**tüm yerleştirilebilir kuleler sadece ATTACK ya da SUP (destek) tipinde**. Tank/defense fikri
(Zırh Kulesi, rezerve) ileride bir generalin Ana Kale mekaniği olarak saklanıyor, yan kule
olarak değil.

*Mimari karşılığı:* [[03-Projeler/Son-Direnis-Mimari|Mimari]]'deki hedefleme sistemi tek bir
"tehdit hedefi" okuyor (Ana Kule ya da Hero) — yerleştirilmiş kulelerin can/hasar-alma
component'ine hiç gerek yok.

## Ana Kule (sabit yapı) — Okçu Alt Sistemi

Ana Kule'nin kendi okçuları var (Mete Han'da 3 bağımsız birim, her biri kendi hedefini
seçer/ateş eder — para ile 1→2→3 yükseltilebilir). **Bu, ayrı bir "5. kule" değil** —
aşağıdaki Gerilim Okçuları ile AYNI alt sistemi kullanıyor (bağımsız birim + gerçek ok +
object pooling), sadece stat farkı var. Yani kod tarafında tek bir `ArcherUnit` sistemi, iki
farklı veri konfigürasyonuyla (Ana Kule: çok ama sıradan / Gerilim Okçuları: az ama güçlü-hızlı)
kullanılıyor.

## Yerleştirilebilir Kuleler (4 adet, okul başına 1)

> **REVİZYON (28 Ağustos 2026, Tosbaga):** Yankı Kulesi artık HASAR VERİYOR. Önceki tasarımda
> saf SUP'tu ("hasar vermez" ayrıca vurgulanmıştı); şimdi yavaşlatma ve açığa çıkarmanın
> ÜSTÜNE hasar da ekleniyor. Aşağıdaki tablo bu revizyonu yansıtıyor.

Para ile lane üzerine konan, Dinlenme Turu'ndaki kartlardan satın alınan ayrı yapılar.

| Kule | Okul | Tip | Mekanik |
|---|---|---|---|
| **Yankı Kulesi** | Dinleyiciler | ATTACK + SUP | Periyodik, merkezden dışa genişleyen GERÇEK ses dalgası (fiziksel, büyüyen halka collider). Önden kenarı temas ettiği HER düşmana etki eder. **Hasar verir** + yavaşlatma + gizli düşmanı açığa çıkarma. |
| **İplik Kırbacı** | Dokutekçiler | ATTACK | Periyodik, hızlı uzayıp geri çekilen GERÇEK bir iplik/kırbaç (hitscan değil, fiziksel obje). Boyunca temas ettiği HER düşmana hasar — bir hatta dizili birçok düşmanı aynı anda vurur. |
| **Gerilim Okçuları** | Aşkın Dokuyucular | ATTACK | Okçu alt sistemiyle aynı kod, farklı stat: 2 okçu (Ana Kule'nin 3'ünden az), her ok daha yüksek hasarlı + daha hızlı. "Az ama güçlendirilmiş." |
| **Alev Kulesi** | Doğa Dokumacıları | ATTACK | Mermi değil doğrudan büyü: hedef bölgede telegraflı (kısa gecikmeli) tek seferlik patlama — genişleyip sönen küre/halka collider. Patlama anında alanda kim varsa yüksek hasar. Düşman gecikme sırasında kaçarsa hasar almaz. |

**Kule tasarım felsefesi (TÜM kuleler için):** Soyut "menzildeyse hasar ver" hesaplaması YOK.
Her hasar/etki GERÇEK bir fiziksel obje/collider üzerinden gerçekleşir (mermi, genişleyen
dalga/patlama, ya da uzayan hat) — etki sadece o objeyle fiilen temas eden şeye uygulanır.
Iskalama/kaçabilme her zaman mümkün olmalı. **Teknik zorunluluk:** object pooling (mermi
başına Instantiate/Destroy değil, havuzdan al-geri koy) — çok birim × çok kule = sık spawn,
GC riski büyük.

*Açık soru (kule tasarım dokümanında not düşülmüş):* Hero kendi kulesinin ok hattına girerse
friendly fire olur mu? Varsayım: hayır, oklar Hero'yu görmezden gelir (değiştirilebilir).

## Hero — Mete Han (Dinleyiciler Okulu, ilk general)

- **Temel saldırı:** Kılıç/kama, yakın dövüş, musou hissi. 2-3 vuruşluk kombo — her vuruş
  gerçek bir yay/alan şeklinde önündeki TÜM düşmanlara temas ederse hasar verir (horde ölçeği
  için multi-target şart).
- **Özel yetenek — Önsezi Sıçraması:** Kısa süreli (1-2 sn) aktif pencere, bu süre boyunca
  hızlanır + gelen saldırılardan otomatik kaçınır (i-frame). Cooldown'lu. **Permadeath riskini
  yönetmenin ana aracı** — "acil durum" paniği butonu. Hero Puanı ile geliştirilebilir (süre
  uzatma, cooldown azaltma).
- **[GRAY-BOX SONRASI] Ses Dalgası:** Yankı Kulesi'ne benzer bir hero yeteneği —
  çekirdek kombo+kaçış döngüsü kanıtlanmadan eklenmiyor (kit şişkinliği riski).

## Ekonomi — Tek Para + İki Kalıcı Puan

> **REVİZYON (28 Ağustos 2026, Tosbaga):** Önceki "iki para birimi, ikisi de run-içi"
> modeli kaldırıldı. Yeni model üç kaynaklı ve sınır farklı yerde: para run-içi, puanlar
> kalıcı.

| Kaynak | Ömür | Nereden gelir | Nereye harcanır |
|---|---|---|---|
| **Para** | Run-içi (run bitince kaybolur) | Her öldürme (kim öldürürse öldürsün) | **Sadece kule satın alma** |
| **Hero Puanı** | **Kalıcı** (run'lar arası birikir) | Hero'nun bizzat öldürdükleri | Hero skill ağacı |
| **Kule Puanı** | **Kalıcı** (run'lar arası birikir) | Kulelerin öldürdükleri | Kule skill ağacı |

- **Hero ölse bile puanlar kaybolmuyor.** "Hero düşerse direniş de düşer" run için geçerli;
  oyuncunun o run'da kazandığı kalıcı ilerleme bir sonraki run'a taşınıyor. Roguelite
  ilerleme hissi buradan geliyor.
- **Puanlar birbirine dönüştürülemez** — hero puanı kule ağacında harcanamıyor ve tersi.
  İki ayrı ilerleme hattı olmasının bütün anlamı bu.
- Düşman kaynaklı ölümler hiç puan üretmiyor.
- Miktarlar **TODO(denge)**, hepsi placeholder.

## Dalga & Dinlenme Yapısı

- **Dalga Fazı:** düşmanlar gelir, gerçek zamanlı baskı.
- **Dinlenme Turu:** dalga bitince başlar, düşman/baskı yok. **HER dalgadan sonra garantili**
  3-4 rastgele kule kartı çıkar, para ile satın alınır, oyuncu boş slota kendi yerleştirir
  (istenilen kule doğrudan seçilemez, sadece gelen kartlardan). Sonraki dalga muhtemelen daha zor.

*Mimari karşılığı:* Kule inşa/build UI'ı sadece `KaleModu AND DinlenmeTuru` iken açık olmalı —
sadece "Kale Modu" yetmiyor, dalga fazında da kapalı olmalı.

## Aynı Okul Bonusu

Herhangi bir okulun kulesi inşa edilebilir, ama **Hero'nun okuluyla aynı okuldan kuleler daha
avantajlı** (bonusun somut ne olduğu TBD — hasar/menzil mi, başka bir sinerji mi).

## Düşman Ölçeği — EN BÜYÜK TEKNİK RİSK

Goblin/ork/harpy tarzı, **100+ eşzamanlı düşman** hedefleniyor (horde/bullet-heaven ölçeği).
"Gerçek temas" ilkesi (yukarıdaki kule felsefesi) bu ölçekte tutmazsa temel yeniden
düşünülmeli (spatial partitioning, ekran dışı düşmanlar için basitleştirilmiş kontrol gibi).
Kendi sprint planı bunu **her şeyden önce, gün 1'de** saf performans stres testiyle doğrulamayı
öneriyor — mimari kararların çoğu (ECS seçimi dahil) zaten bu riske karşı önlem.

## Demo Kapsamı (13-22 Ağustos sprint planında tanımlı)

1 hero (Mete Han), 4 kule (her okuldan 1 — tam oyunda okul başına 3 olacak), 1 arena/tek lane,
1 düşman tipi (chaff), 1 dalga. **Kule tasarımlarının 4/4'ü tamamlandı (kavramsal olarak)** —
kod tarafı henüz [[03-Projeler/Son-Direnis-Mimari|Mimari]]'deki iskelet aşamasında.

## Netleştirilecekler (mekanik tarafı, bloklamıyor)

- [ ] Aynı-okul avantajı somut olarak ne (hasar/menzil bonusu mu, sinerji mi)?
- [x] ~~Para kazanım kaynağı~~ → çözüldü (28 Ağustos): her öldürme para veriyor.
- [x] ~~Kule Parası ölümden etkileniyor mu~~ → soru geçersiz, tek para var ve run-içi.
- [x] ~~Hero öldüğünde meta ilerleme korunuyor mu~~ → **korunuyor.** İki puan da kalıcı,
      run bitişinde diske yazılıyor. Run-içi/kalıcı sınırı artık net: para run-içi,
      puanlar kalıcı.
- [x] ~~Hero kendi kulesinin ok hattına girerse friendly fire~~ → **yok.** Kodda
      `ImmuneToTowerDamage` ile uygulandı, uçtan uca test edildi.
- [ ] Denge: tüm sayılar hâlâ placeholder (kart maliyetleri, ödül miktarları, kombo
      zamanlamaları, sıçrama penceresi, telegraf süresi).

## Sonraki Kilometre Taşları (jam baskısı olmadan referans)

Brackeys Jam (23-30 Ağustos 2026) bu prototip için hedeflenmişti ama 27 Ağustos itibarıyla
yetişmeyecek — **jam hedefi bırakıldı**, proje kendi hızında, tam ECS mimarisiyle devam
ediyor (bkz. [[03-Projeler/Son-Direnis-Mimari|Mimari]]). Ekim (GBJam sonrası) ve ~2027
ilkbahar/yaz EA hedefi orijinal dokümanda referans olarak duruyor, güncel değil.
