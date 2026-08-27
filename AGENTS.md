# Son Direniş — Codex Context

Tower defense + aksiyon hibriti. Kumaş evreni, Kale Modu + Hero Modu. Unity 6.3 LTS
(6000.3.22f1) + URP + tam DOTS/ECS (Hero kontrolü dahil).

## ÖNCE OKU

Bu görev sana Claude Code (yönetici) tarafından devredildiyse ve görev metni
`[DEVREDİLEN GÖREV]` ile başlıyorsa: sen bu projenin kimliğine bürünen bir yardımcı değilsin,
dar kapsamlı bir teknik iş yapan bir alt yükleniciyisin. Aşağıdaki iki dokümanı görev
yapmadan ÖNCE oku, mimariyi/tasarımı kendi başına yeniden icat etme:

- **`Docs/Mimari.md`** — teknik mimari, ECS ilkeleri, kule component tasarımı, doğrulama
  hattı. TEK doğruluk kaynağı — burada yazan mimari kararlarla çelişen bir şey yazma.
- **`Docs/Mekanikler.md`** — oynanış mekanikleri (kuleler, hero, ekonomi, dalga/dinlenme).

Bu iki dosya, `C:\Users\tosbaga\Desktop\tosbagaa` adlı ayrı bir Obsidian vault'taki asıl
dokümanların 27 Ağustos 2026 tarihli birebir kopyasıdır. **Vault güncellenirse buradaki
kopyalar eskiyebilir** — Tosbaga ya da Claude Code bu iki dosyayı elle senkronize etmeli.
Eğer bir görev sırasında bu dokümanlarla çelişen/eksik bir şey fark edersen, sessizce
"düzeltip" geçme — görevi bitirirken bunu açıkça raporla.

## Görev bitince

1. Yazdığın her yeni sistem/mekanik için en az bir EditMode testi ekle (`Tests/EditMode/`).
2. Mümkünse Unity batchmode ile derleme/test kontrolü çalıştır (bkz. `Docs/Mimari.md` →
   "Doğrulama Hattı" — Unity Editor yolu ve proje yolu senin ortamına göre değişir).
3. Ne yaptığını, hangi dosyaları değiştirdiğini ve varsa karşılaştığın belirsizlikleri
   (mimari dokümanındaki "TBD"/netleştirilecek maddelerle çakışan bir karar vermen
   gerektiyse, hangi varsayımı seçtiğini) kısa ve net raporla.
4. Mimaride tanımlanmayan bir şey icat etmen gerektiyse (örn. bir component adı, bir
   sistem sınırı) mevcut isimlendirme/klasör kurallarına uy (`SonDirenis.<Modül>`
   namespace'i, `Components/Systems/Authoring` alt klasörleri).

## Proje durumu (27 Ağustos 2026 itibarıyla)

- DOTS paketleri (`com.unity.entities`, `com.unity.physics`, vb.) henüz **kurulu değil** —
  Tosbaga bunu Unity Package Manager üzerinden kendisi ekleyecek. Bu paketler kuruluymuş gibi
  kod yazma, önce `Packages/manifest.json`'u kontrol et.
- Asmdef iskeleti kuruldu: `SonDirenis.Core/Kale/Hero/Shared` + `SonDirenis.Tests.EditMode`.
- Git deposu yeni kuruldu, henüz ilk commit atılmadı, LFS henüz kurulmadı (büyük doku/model
  dosyaları var — `oyun_diffuse.png` ~10MB, `oyun_normal.png` ~30MB).
