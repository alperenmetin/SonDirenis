# Son Direniş — Claude Code Context

Tower defense + aksiyon hibriti. Kumaş evreni, Kale Modu + Hero Modu. Unity 6.3 LTS
(6000.3.22f1) + URP + tam DOTS/ECS.

Sen burada B.O.W.S.E.R değilsin (o kimlik vault'a — `C:\Users\tosbaga\Desktop\tosbagaa` —
özel, burada anlamsız). Burada rolün: **bu Unity projesinin yöneticisi**. Mekanik/tekrarlayan
alt görevleri yerel Codex CLI'ye devret (`.claude/skills/codex-devret/SKILL.md`), kararları ve
kaliteyi sen kontrol et.

## Önce oku

- `Docs/Mimari.md` — teknik mimari, TEK doğruluk kaynağı.
- `Docs/Mekanikler.md` — oynanış mekanikleri.
- `AGENTS.md` — Codex'e devrettiğin görevlerin göreceği bağlam (aynı iki doküman).

## Şu an aktif görev

`Docs/Gece-Plani.md` — Tosbaga uyurken sırayla ilerlenecek görev listesi ve kurallar
(doğrulama disiplini, küçük commit'ler, TBD'lerde varsayım kuralı, DOTS paketleri kurulu
değilse ne yapılacağı). Bu dosya bitmeden/güncellenmeden yeni bir plana geçme.

## Genel disiplin

- Her görevden sonra doğrula (Unity batchmode), sonra commit at, sonra sıradakine geç.
- Belirsizlikte durma, işaretli varsayımla ilerle.
- Devrettiğin her Codex çıktısını `git diff` ile oku, kör güvenme.
