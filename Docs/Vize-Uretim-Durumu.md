# Vize üretim durumu

## Tamamlanan ilk adım

- [x] Açık son kamera sahnesi, mevcut kod ve yeniden alınan görüntüler incelendi.
- [x] Aciliyet/önem matrisi, görsel kalite ölçütleri, 24 aktif saatlik iki günlük plan ve teslim kontrol listesi yazıldı: `Vize-Vertical-Slice-Raporu.md`.
- [x] `Assets/Scenes/FactoryVizeSlice.unity` ayrı sahne olarak oluşturuldu.
- [x] Oyun içi oda listesi ve otomatik kamera listesi G02, G06, G07, G08 ile sınırlandı.
- [x] İşçi, teknisyen ve vardiya sorumlusu aktif üç NPC olarak yerleştirildi; kalıcı kimlikler korundu.
- [x] Üst kattaki mevcut ofis/çekmece/PIN/rapor modülü, referansları korunarak alt kata taşındı.
- [x] Kapsam dışı oda ve merdiven yolları geçici fiziksel sınırlarla kapatıldı.
- [x] Vize için ayrı NavMesh verisi oluşturuldu; ana haritanın verisi değiştirilmedi.
- [x] Otomatik kontrol: dört alan içinde 19 etkileşim yaklaşımına tam rota bulundu; batı, doğu ve kapalı oda örneklerine erişim engellendi.
- [x] Unity Play modunda mevcut ekip zinciri regresyonu geçti: portreli diyalog, rapor kabul/teslim, envanter, çekmece anahtarı, sandık, yanlış/doğru PIN, üç dişli, yanlış yuvanın reddi, kapı animasyonu/çarpışması/navigasyon açılması.
- [x] Kaynak `FactoryInvestigation`, `FactoryCameraDoors` ve özgün NavMesh dosyaları işlem öncesi/sonrası SHA-256 ile karşılaştırıldı; üçü de değişmedi.
- [x] Dört başlangıç kadrajı üretildi ve olay yeri/kayıt alanı görüntüleri incelendi. Bunlar sanat tamamlandı anlamına gelmez.

## Sıradaki üretim işi

1. İki araştırma zincirinin kesin bağımlılık grafiğini ve NPC konuşma durumlarını oluştur.
2. Mevcut genel bulmaca metinlerini cinayet akışına bağla; teknisyenin üst kata gönderen eski yönlendirmesini düzelt.
3. Yetersiz/yeterli kanıtla yüzleşmeyi, üst kat erişim yetkisini ve bölüm kapanışını uygula.
4. Erken bağımsız Windows build'i al; ardından olay yeri üzerinden görsel kalite çalışmasına geç.

## Hâlâ tamamlanmamış olanlar

- Bitmiş cinayet senaryosu, iki hikâye zincirinin uygulanması ve final anahtar/yetki akışı.
- Hikâyeye bağlı açılan merdiven ve bölüm sonu. Şimdiki doğu sınırı statik bir üretim bariyeridir.
- Son NPC modelleri/portreleri, çevre düzeni, rig/yürüyüş ve ses çalışması.
- Vizeye özel harita/UI sadeleştirmesi: eski haritanın kat düğmeleri hâlâ mevcuttur.
- NPC'lerin taşınmadan önceki dekoratif oda etiketleri ve kapsam dışı görünen çevre: son görsel düzenlemede temizlenecek.
- 15–20 dakikalık ilk oynayış ölçümü, dış oyuncu testi ve bağımsız Windows teslim build'i.

Mevcut Play testi doğrudan mevcut oyun işleyicilerini çalıştırır; gerçek oyuncunun bütün ipuçlarını bulduğunu veya hikâyeyi tamamladığını kanıtlamaz. Rota testi de yalnız yaklaşım erişimini kontrol eder; bütün kamera açılarında tıklama ve hareket testi ayrıca yapılacaktır.

## Kullanım

Unity'de `Assets/Scenes/FactoryVizeSlice.unity` sahnesini açıp Play kullan. Başlangıç build listesi bu ilk adımda değiştirilmedi.

Menü: `Tools > Crew > Vize > Validate Baseline` ve `Capture Baseline`. Hazırlama komutu mevcut vize sahnesinin üzerine yazmayı reddeder.

Yerel çıktılar:

- `Builds/VizeSlice/baseline-validation.txt`
- `Builds/VizeSlice/team-gameplay-validation.txt`
- `Builds/VizeSlice/source-preservation.json`
- `Builds/VizeSlice/01-start.png` – `04-records.png`

`Builds` Git dışında kalır. Üretim kodu `Assets/Editor/FactoryVizeSliceBuilder.cs`; vize komutları mevcut editör iş kuyruğuna `vize-prepare`, `vize-validate`, `vize-capture` olarak eklendi.

## Açık üretim salonu — yeni vize yerleşimi

Yeni sahne `Assets/Scenes/FactoryOpenHall.unity`. 48 × 32 m ortak zemin, merkezde pres ve olay yeri, açık bakım alanı, işçi alanı, sorumlu ofisi ve kilitli merdiven. Mevcut üç NPC kimliği ve görev modülleri yeni konumlara taşındı. `FactoryOpenHallNavMesh.asset` yalnız bu sahneye ait. Üst kata erişim şu an incelenebilir kilitli bir bariyer; hikâye koşuluyla açılması henüz uygulanmadı.

22/22 aktif yaklaşım noktasına tam NavMesh rotası bulundu. Mevcut portreli diyalog, rapor, envanter, çekmece, sandık, PIN, dişli ve mekanizma kapısı işleyicilerinin Play modu regresyonu geçti. Bu sonuç zincirin gerçek oyuncu tarafından çözülmesini veya bütün kamera açılarında etkileşim seçimlerini doğrulamaz. Yeni sahne ve önizlemeler `Builds/OpenHall/` altında; model ve görsel kalite çalışması sonraki aşamadır.

Yeni tasarım için [araştırma raporu](Fabrika-Level-Design-Arastirmasi.md) ve [ölçekli plan](Fabrika-Yeni-Zemin-Kat.png). Unity editör menüsü: Tools > Crew > Vize > Build Open Production Hall (ilk kurulum), Refine Open Hall Placement, Validate Open Hall, Capture Open Hall. Mevcut sahne için kurulum yerine doğrudan sahneyi aç.
