# Son Direniş — Gece Görev Listesi (27→28 Ağustos 2026)

Bu dosya, Tosbaga uyurken yerel Claude Code'un (yönetici) sırayla ilerlemesi için. Codex'e
devrettiğin her görevin başına `[DEVREDİLEN GÖREV]` etiketini koy (bkz.
`.claude/skills/codex-devret/SKILL.md`). Tek doğruluk kaynağı: `Docs/Mimari.md` ve
`Docs/Mekanikler.md` — her göreve başlamadan önce ilgili bölümü oku.

## Sabit Kurallar (tüm görevler için)

1. **Her görevden SONRA doğrula, biriktirme.** Unity batchmode ile derleme/EditMode testi
   çalıştır (`Docs/Mimari.md` → "Doğrulama Hattı"). Bir görev derlenmiyorsa bir sonrakine
   geçme — düzelt ya da net bir hata raporuyla dur.
2. **Her başarılı/doğrulanmış görevden sonra küçük bir git commit at.** Tek dev bir commit
   değil — sabah bir şey ters giderse hangi görevde bozulduğu görülebilsin.
3. **Belirsiz bir noktaya (TBD) denk gelirsen sorma, makul bir varsayım seç, kod içine yorum
   olarak yaz, commit mesajında/rapor da belirt, devam et.** Tosbaga uyuyor, kimse cevap
   vermeyecek — bloklanmak yerine işaretli bir varsayımla ilerlemek daha değerli.
4. **DOTS paketleri kurulu değilse (`Packages/manifest.json`'da `com.unity.entities` yoksa):**
   ECS'e bağımlı gerçek `.cs` sistem/component dosyası YAZMA — derlenemeyecek bir kod
   yığını biriktirmenin değeri yok. Onun yerine her görev için ayrıntılı bir tasarım/pseudo-kod
   notu yaz (`Docs/Gorev-Notlari/<gorev-adi>.md`) ki paketler kurulunca Codex hızlıca koda
   çevirsin. Sabah raporunda bunu açıkça belirt.

## Görev Sırası

0. **Paket kontrolü.** `Packages/manifest.json`'u oku. `com.unity.entities` yoksa yukarıdaki
   4. kurala göre ilerle (tasarım notu modu). Varsa normal devam.
1. **Git/LFS'i bitir.** `git lfs status` ile LFS'in gerçekten devrede olduğunu doğrula, ilk
   commit'i at (henüz atılmadıysa).
2. **İskelet derleme kontrolü.** Batchmode ile mevcut asmdef iskeletinin (boş haliyle)
   temiz derlendiğini doğrula. Bu, sonraki görevlerin sağlam bir temelde başlamasını garanti eder.
3. **`ArcherUnitSystem` + `ArcherUnitConfig`/Authoring** — Ana Kule okçuları VE Gerilim
   Okçuları aynı sistemi paylaşır, sadece config farklı (bkz. Mimari → "Kule Tipi Mimarisi").
   İLK gerçek mekanik — en iyi anlaşılan spec, iki yerde kullanılacağı için önce bu.
4. **`EchoPulseSystem`** (Yankı Kulesi) — SUP tipi, HASAR VERMEZ, yavaşlatma + gizli düşmanı
   açığa çıkarma.
5. **`ThreadWhipSystem`** (İplik Kırbacı) — ATTACK, uzayan hat, boyunca temas eden HERKESE
   hasar (multi-hit çizgi sorgusu).
6. **`FlameBurstSystem`** (Alev Kulesi) — ATTACK, telegraflı tek seferlik alan patlaması.
7. **Hero temel hareket + yakın dövüş kombo** — 3. şahıs, `com.unity.charactercontroller`
   paketi kuruluysa onunla dene; sorun çıkarsa (deneysel paket, bkz. Mimari → riskler)
   `IJobEntity` tabanlı elle kontrolcüye geç ve bunu raporla, saatlerce debug etmeye çalışma.
   Kombo: 2-3 vuruş, her vuruş önündeki TÜM düşmanlara temas eden bir yay/alan.
8. **Önsezi Sıçraması** — kısa i-frame penceresi + hızlanma, cooldown'lu.
9. **Hedefleme/mod bağlantısı** — `HeroDeployedTag` + düşman hedef önceliği (Ana Kule/Hero) +
   dost ateşine bağışıklık (bkz. Mimari → "Mod Mimarisi").
10. **Dalga/Dinlenme durum makinesi + kart sistemi iskeleti** — dalga bitince Dinlenme Turu,
    3-4 rastgele kule kartı, Kule Parası ile satın alma, boş slota yerleştirme. Ekonomi
    sayaçları (Hero Parası, Kule Parası) — gerçek para kazanım oranları TBD, placeholder bir
    sayıyla ilerle, net olarak "TODO: denge" diye işaretle.

## Sabah İçin Rapor

Son görevi bitirince (ya da tıkanınca) `Docs/Sabah-Raporu.md` yaz: hangi görevler bitti/hangi
commit'lerde, hangi TBD varsayımları seçildi, Unity'de nelerin elle test edilmesi gerekiyor,
neyin hâlâ derlenmediği/eksik kaldığı. Uzun anlatı değil, tablo/liste yeterli.
