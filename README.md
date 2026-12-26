# Fabrikanın Kalbi

Fabrikada örtbas edilen bir cinayetin izini süren, stilize 3D point-and-click soruşturma macerası. Bölüm 1'in güncel adı **Rutin Kaza**.

![Güncel fabrika yerleşimi](Docs/Current-Factory-Layout.png)

## Başlangıç

1. Git ve Unity Hub kur. Unity'nin **6000.3.8f1** sürümünü kullan.
2. Depoyu klonla: `git clone https://github.com/emirvarli0/graduation-project.git`
3. Unity Hub ile klonlanan proje kökünü aç. İlk açılışta Unity paketleri indirir ve yerel önbelleği oluşturur.
4. `Assets/Scenes/FactoryRework.unity` sahnesini aç ve Play'e bas.

Windows Player için Unity'de **Tools > Crew > Vize > Build Rework Windows Player** menüsünü kullan.

## Tasarım ve yapay zekâ rehberleri

- [Bölüm 1 tasarım brief'i (PDF)](Docs/Fabrikanin-Kalbi-Bolum-1-Tasarimi.pdf) — hikâye, karakterler, ana bulmaca zinciri, ek bulmacalar ve hedef deneyim.
- [Üretim rehberi ve yol haritası](Docs/Fabrikanin-Kalbi-Uretim-Rehberi.md) — mevcut uygulama, karakter sanat dili, fabrika planı, hierarchy, teknik sistemler ve iş paketleri.
- [AGENTS.md](AGENTS.md) — Codex ve ekip için çalışma kuralları, korunacak tasarım kararları ve doğrulama.
- [CLAUDE.md](CLAUDE.md) — Claude için aynı proje bağlamına giriş.

Yeni bir iş veya AI oturumu bu belgeler üzerinden başlatılmalı. Eski sahneler ve `Docs/` altındaki diğer raporlar geliştirme geçmişini içerir.

## Güncel durum

- Oynanabilir keçi, üç NPC (Porsuk Rıfat, Leylek Nermin, Kaplumbağa Ziya), stil uyumlu portreler ve fiziksel oda yerleşimleri hazır.
- Ana üretim holü R13 korunarak 12 çevre odası, mobilyalar, geçişler ve hiyerarşi yeniden düzenlendi.
- Mevcut WO-17 soruşturma prototipi tıkla-yürü, envanter, diyalog, delil ve teknik kat geçişiyle çalışıyor.
- Yeni PDF'deki Orhan soruşturması, Bant 3 ve Rutin Kaza bulmaca zinciri sonraki uygulama aşamasıdır.

## Kontroller

| Girdi | Eylem |
| --- | --- |
| Sol tık | Yürü, etkileşimli nesneye veya NPC'ye yaklaş ve incele |
| Sağ tık | Mevcut hareket komutunu iptal et |
| Fare tekerleği | Kamera yakınlığı |
| M | Harita |
| Tab | Soruşturma defteri |
| Esc | Açık paneli kapat |

Mevcut prototipi test etmek için personel girişinden başla ve WO-17 bakım iş emrini bul.

## Proje yapısı

| Yol | İçerik |
| --- | --- |
| `Assets/Scenes/FactoryRework.unity` | Güncel başlangıç sahnesi |
| `Assets/Characters/` | Keçi ve NPC prefabları, modeller, materyaller |
| `Assets/Resources/Portraits/` | Diyalog portreleri |
| `Assets/Scripts/` | Oyun sistemleri, hareket, soruşturma ve etkileşim |
| `Assets/Editor/` | Unity kurulum, sahne ve doğrulama araçları |
| `ArtSource/` | Düzenlenebilir Blender kaynakları ve üretim scriptleri |
| `Docs/` | Brief, üretim rehberi ve doğrulama raporları |
| `Packages/`, `ProjectSettings/` | Unity paket ve proje ayarları |

## Ekip çalışması

Güncel `main` üzerinden ayrı bir feature branch aç. Aynı sahne veya prefab üzerinde eş zamanlı çalışmadan önce ekip içinde koordinasyon kur. Unity assetleri ile `.meta` dosyalarını birlikte commit et. `Library`, `Temp`, `Builds`, yerel loglar ve Blender otomatik yedekleri Git dışında tutulur. Mevcut sahneyi düzenlemek için önce sahne ve ilgili scripti incele; bütün sahneyi yeniden üreten araçlar onaylı yerleşimi değiştirebilir.

Her değişiklikten sonra Unity derlemesini ve ilgili özelliğin Play modunu kontrol et. Yerleşim değişikliğinde **Tools > Crew > Vize > Validate Rework** ile rota kontrolü yap.

Son mevcut prototip doğrulamaları: [32 rota](Docs/Validation/FactoryRework-routes.txt), [uçtan uca Play testi](Docs/Validation/FactoryRework-playtest.txt), [oda düzeni](Docs/Validation/PeripheralRooms.txt), [NPC yerleşimi](Docs/Validation/NPC-placement.txt).
