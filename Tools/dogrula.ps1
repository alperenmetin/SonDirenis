# Son Direnis - EditMode dogrulama hatti (Docs/Mimari.md -> "Dogrulama Hatti")
#
# NEDEN AYNA KOPYA: Unity Editor projeyi acikken proje klasorunu kilitler ve
# -batchmode "return code 1" ile projeyi acamadan cikar. Tosbaga'nin Editor'unu
# kapatmak yerine kaynak klasorleri (Assets/Packages/ProjectSettings) ayri bir
# ayna projeye kopyalayip dogrulamayi orada kosuyoruz. Ayna projenin kendi
# Library'si kaliyor, sonraki kosular hizli.
#
# NOT: Unity Test Framework dokumantasyonu -runTests ile -quit'in birlikte
# kullanilmamasini soyluyor (Unity testler bitince kendi cikar). Mimari.md'deki
# snippet -quit iceriyordu, burada bilerek cikarildi.

$ErrorActionPreference = 'Stop'
$Proje  = 'C:\Users\tosbaga\SonDirenis'
$Ayna   = 'C:\Users\tosbaga\SonDirenis-dogrulama'
$Unity  = 'C:\Program Files\Unity\Hub\Editor\6000.3.22f1\Editor\Unity.exe'

if (-not (Test-Path $Ayna)) { New-Item -ItemType Directory -Path $Ayna | Out-Null }

foreach ($klasor in 'Assets','Packages','ProjectSettings') {
    robocopy "$Proje\$klasor" "$Ayna\$klasor" /MIR /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "robocopy basarisiz ($klasor), kod $LASTEXITCODE" }
}

$log    = "$Ayna\batch.log"
$sonuc  = "$Ayna\test-sonuc.xml"
Remove-Item $log, $sonuc -ErrorAction SilentlyContinue

# ONEMLI: Unity.exe Windows'ta GUI-subsystem bir uygulama; "& $Unity ..." cagrisi
# ANINDA doner ve PowerShell beklemez (ilk versiyonda bu yuzden log daha
# olusmadan sonuc okunmaya calisiliyordu). Start-Process -Wait sart.
$argv = @(
    '-batchmode','-nographics',
    '-projectPath', $Ayna,
    '-runTests','-testPlatform','EditMode',
    '-testResults', $sonuc,
    '-logFile', $log
)
$p = Start-Process -FilePath $Unity -ArgumentList $argv -Wait -PassThru -NoNewWindow
$unityKod = $p.ExitCode

# Ciktilari proje kokune geri kopyala (gitignore'da) ki elle bakmak kolay olsun
Copy-Item $log   "$Proje\batch.log"      -ErrorAction SilentlyContinue
Copy-Item $sonuc "$Proje\test-sonuc.xml" -ErrorAction SilentlyContinue

$derlemeHatalari = Select-String -Path $log -Pattern 'error CS\d+' -ErrorAction SilentlyContinue
if ($derlemeHatalari) {
    "=== DERLEME HATALARI ==="
    $derlemeHatalari | Select-Object -First 40 | ForEach-Object { $_.Line.Trim() }
    exit 2
}

if (-not (Test-Path $sonuc)) {
    "HATA: test sonucu uretilmedi. Unity cikis kodu: $unityKod"
    "batch.log son 30 satir:"
    Get-Content $log -Tail 30
    exit 3
}

# -Raw -Encoding UTF8 sart: PS 5.1 varsayilan olarak ANSI okur, Turkce karakterli
# test mesajlari bozuk gorunur.
$xml = [xml](Get-Content $sonuc -Raw -Encoding UTF8)
$r = $xml.'test-run'
"SONUC: {0} | toplam={1} gecti={2} kaldi={3} atlandi={4} sure={5}s" -f `
    $r.result, $r.total, $r.passed, $r.failed, $r.skipped, $r.duration

if ($r.failed -ne '0') {
    "=== KALAN TESTLER ==="
    $xml.SelectNodes('//test-case[@result="Failed"]') | ForEach-Object {
        "  - $($_.fullname): $($_.failure.message.'#cdata-section')"
    }
    exit 1
}
exit 0
