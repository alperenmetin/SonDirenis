# Ana Kule — Unity asseti (Son Direniş, kule savunma)

Bu klasör `scripts/oyun_hazirla.py` tarafından üretilir. Elle düzenleme yapma —
script tekrar çalıştığında üzerine yazılır.

## Dosyalar

| Dosya | İçerik |
|---|---|
| `oyun.fbx` | `AnaKule_LOD0`, `AnaKule_LOD1`, `AnaKule_COL` |
| `oyun_diffuse.png` | 2048² albedo. **AO çarpılmış** (hafif) |
| `oyun_normal.png` | 2048² tangent-space normal (OpenGL / Y+) |
| `oyun_ao.png` | 2048² ambient occlusion (ayrı kullanmak istersen) |
| `oyun.blend` | Aynı sahne, materyal kurulu hâliyle |

## Mesh'ler

| Ad | Üçgen | Kullanım |
|---|---|---|
| `AnaKule_LOD0` | ~30.000 | yakın plan |
| `AnaKule_LOD1` | ~10.400 | orta/uzak |
| `AnaKule_COL` | 700 | Mesh Collider (renderer'ını kapat) |

Yükseklik **30 m**, taban 17.1 × 12.9 m. Blender'da Z yukarı; FBX
`axis_up='Y'` ile yazıldı, yani Unity'de **dik gelmeli** (yatık gelirse
import ayarlarından değil, buradan bakalım).

## Unity import ayarları

**Model sekmesi**
- Scale Factor `1`, Convert Units **açık** → sahnede kule 30 birim olmalı, kontrol et
- Normals: `Import`
- Tangents: `Calculate Mikktspace` (normal map'in doğru okunması için)
- Read/Write: kapalı (runtime'da mesh'e dokunmayacaksan)
- Mesh Compression: `Off`

**LOD Group**
Objeler `_LOD0` / `_LOD1` sonekiyle adlandırıldı; Unity bunları görünce
LODGroup'u **otomatik kurar**. Geçiş yüzdelerini sahnede ayarla.

**Texture ayarları**
- `oyun_normal.png` → Texture Type'ı **Normal map** yap (yoksa mor görünür)
- `oyun_diffuse.png` → sRGB **açık**
- `oyun_ao.png` → sRGB **kapalı** (kullanacaksan)

**Materyal (URP/Lit)**
- Base Map → `oyun_diffuse`
- Normal Map → `oyun_normal`
- Metallic `0`, Smoothness `~0.15` (taş)
- Occlusion Map → gerekmiyor, AO zaten albedo'ya çarpılmış. Ayrı kontrol
  istersen `oyun_ao` bağla ve albedo'daki AO'yu `oyun_hazirla.py` içinden kapat.

**Collider**
`AnaKule_COL` objesine Mesh Collider ekle, Mesh Renderer'ını kapat.
Convex **kapalı** olacak — non-convex mesh collider yalnız hareketsiz
objelerde çalışır, ana kule zaten sabit.

## Bilinen sınırlar

- **LOD2/LOD3 yok.** Blender'ın Decimate'i bu mesh'te ~10.4k üçgende sert bir
  tabana çarpıyor (Meshy'nin kaynaşık topolojisi + 473 non-manifold kenar).
  Denenip işe yaramayanlar: zincirleme paso, üçgenleme, vertex kaynaştırma,
  UV/split-normal temizliği, küçük parça atma. Gerçekten gerekirse voxel
  remesh + ayrı UV + ayrı bake ile üretilebilir (collider bu yolla üretildi).
- İnce korkuluk/parmaklıklar 30k'ya inerken yer yer kopuyor.
- UV atlası ~8200 adaya bölünmüş; texel verimi ideal değil, 2048² bu yüzden
  gerekli. 1024²'ye düşürmek bulanıklaştırır.
- Diffuse'daki yumuşak koyu akıntılar AO sızmasından; yıpranma gibi okuyor.

## Poligon bütçesi değiştirmek

```
blender --background anakule_v2.blend --python scripts/oyun_hazirla.py -- \
        --lod0 12000 --doku 1024
```
Mobil hedefliyorsan `--lod0 8000 --doku 1024` daha uygun olur.
