---
name: codex-devret
description: "Claude Code'un (yönetici) mekanik/yüksek-token alt görevleri yerel Codex CLI'ye devretmesi için desen. 'Codex'e devret', 'bunu Codex yapsın', 'token tasarrufu yap' dendiğinde ya da büyük/tekrarlayan/az-karar-gerektiren bir alt görev fark edildiğinde tetikle."
---

# Codex'e Devretme

Amaç: iki abonelik (Claude + Codex) arasında iş/token yükünü bölmek. Sen (Claude Code)
karar verici ve gözetmen kalırsın; mekanik, çok token yiyen ama az karar gerektiren alt
işleri Codex'e devredersin, sonucu sen denetlersin.

> [!warning]+ Sadece yerelde anlamlı
> Bu skill yalnızca **yerel Claude Code** için işe yarar (bu makinede, Codex CLI kurulu ve
> giriş yapılmış olmalı). Cowork (bulut) oturumlarının bu bilgisayardaki Codex kurulumuna
> erişimi yok.

## Ne zaman devret

**İyi aday:**
- Aynı deseni onlarca kez tekrarlayan işler (örn. `ProcArt.cs`'e N yeni prosedürel şekil
  fonksiyonu eklemek, Bannerlord-Modding'de tekrar eden patch sınıfları yazmak)
- "Bitti" kriteri net, toplu/mekanik düzenlemeler (örn. Gelen Kutusu'ndaki N notu doğru
  PARA klasörüne taşımak + frontmatter tamamlamak)
- Mimarisi/tasarımı zaten belirlenmiş, sadece uygulaması kalan iş
- Uzun sürecek (onlarca dakika+) ve mekanik yazım için senin token'ını harcamaya değmeyen iş

**Devretme, kendin yap:**
- Mimari/tasarım kararı gerektiren iş (jam teması yorumu, oyun dengesi tasarımı, bir notun
  hangi klasöre ait olduğu belirsizse)
- `14-Companion/` içindeki hafıza dosyaları (Core, Last-Session, Threads, Journal, Kurallar)
  — bunlar senin kimliğin, bir alt yüklenicinin değil
- Kısa/az token'lı iş — devretme overhead'i (prompt yazma + sonucu inceleme) işin kendisinden
  pahalıya gelir
- `05-Finans/` gibi kişisel/hassas veri içeren klasörler

## Nasıl devret

```bash
.claude/skills/codex-devret/codex-devret.sh "<hedef klasör>" "<görev metni>"
```

Örnek:
```bash
.claude/skills/codex-devret/codex-devret.sh \
  "_Kaynak-Kod/Bannerlord-Modding" \
  "şu 5 patch sınıfını ekle: ... (tam liste ve beklenen davranış burada, ne kadar
   ayrıntılıysan Codex o kadar az geri soru sorar)"
```

Script otomatik olarak:
1. Görev metnini `[DEVREDİLEN GÖREV]` etiketiyle işaretler (AGENTS.md'deki kural: bu etiketi
   gören Codex, B.O.W.S.E.R. kimliğine bürünmez, hafıza dosyalarına dokunmaz — sadece
   tanımlanan teknik işi yapar).
2. `codex exec --sandbox workspace-write --skip-git-repo-check -C <klasör> "<görev>"` çalıştırır
   (exec modunda onay zaten otomatik `never` — interaktif kullanıcı olmadığı için Codex hiçbir
   şeyde durup sormaz, bu yüzden görev metni ne kadar netse o kadar iyi).
3. Çıktıyı hem ekrana hem `<klasör>/.codex-devir-log/<tarih-saat>.md` dosyasına yazar.
4. Bitince (klasör git repo'suysa) `git diff --stat` ile neyin değiştiğini özetler.

## Devrettikten sonra (ZORUNLU)

Codex'in yaptığına asla kör güvenme:
1. `git diff` ile gerçekte ne değiştiğini oku (script sadece `--stat` özeti verir, tam diff'e
   kendin bak).
2. Görev tanımına uyup uymadığını kontrol et — derleniyor mu (varsa mevcut doğrulama
   üçlüsünü çalıştır: mcs/shim derlemesi, layout/balance script'leri gibi), mantık doğru mu.
3. Uygunsa devam et; değilse ya kendin düzelt ya da daha net/dar kapsamlı bir prompt'la
   tekrar devret.
4. Öğrenilen bir şey varsa (Codex'in hangi tür işte iyi/kötü olduğu gibi) ilgili proje
   notuna veya `14-Companion/Threads.md`'ye kısa bir satır düş.

## Arka plan

26 Ağustos 2026'da Tosbaga'nın isteğiyle kuruldu: Cowork (bulut) oturumundan Codex'e doğrudan
erişim yok (izole VM, kurulum/login yok) — devretme bu yüzden yalnızca YEREL Claude Code'da
anlamlı. Doğrulanmış `codex exec` bayrakları (Ağustos 2026 itibarıyla): sandbox
`workspace-write` (deprecated `--full-auto` yerine tercih edilir), çalışma dizini için `-C`,
exec modu approval'ı zaten otomatik `never` yapıyor (interaktif TTY olmadığı için). Kaynaklar:
[Non-interactive mode (developers.openai.com)](https://developers.openai.com/codex/noninteractive.md),
[Codex CLI exec mode flag testleri (gist)](https://gist.github.com/alexfazio/359c17d84cb6a5af12bac88fa1db9770).
