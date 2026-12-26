# Oda bazlı model onay sırası

Ana sahne: `Assets/Scenes/FactoryRework.unity`. Oynanış ve navigasyon temelinin doğrulanmış sürümü korunur. İlk R13 doku/model denemesi onaylanmadı ve ayrı yerel inceleme kopyasında saklandı (`Builds/ProductionArt/Backup`). Ana sahne ve NavMesh dosyaları ilk model aşaması öncesindeki sürüme geri döndü.

Her oda için sıra: form ve siluet → nötr malzemeli model önizlemesi → kullanıcı onayı → oyun ölçeğinde optimize mesh, UV, malzeme ve doku → Unity yerleşimi/ışık/etkileşim kontrolü → oda onayı. Bir oda onaylanmadan sonraki odaya geçilmez. Onay aşamaları boyunca build alınmaz.

| Sıra | Alan | Başlıca model odağı | Durum |
|---|---|---|---|
| 1 | R13 Ana üretim holü | P-03 pres, kesim/torna, vinç, olay masası, iş istasyonları | P-03 V2 nötr geometri onayı bekleniyor |
| 2 | R11 Bakım atölyesi | Tamir tezgâhı, araç ve yedek parça rafı, iş emri masası | Bekliyor |
| 3 | R06 Kontrol ve güvenlik | Konsollar, CRT/terminal, çalışma masası, makinelerin kimlikleri | Bekliyor |
| 4 | R07 Arşiv | Dosya dolapları, raflar, revizyon evrakı/masası | Bekliyor |
| 5 | R02 Soyunma | Kişisel dolaplar, bank, işçi eşyaları | Bekliyor |
| 6 | R05 Müdüriyet | Ofis mobilyası, arşiv dolabı, sınıf farkının görsel dili | Bekliyor |
| 7 | R14/T01 Teknik kat erişimi | Kapı, gerçek merdiven, teknik giriş terminali | Bekliyor |
| 8 | R01 Personel girişi | Turnike, bekçi masası, kart okuyucu, kapı | Bekliyor |
| 9 | R10 Depo-sevkiyat | Palet, ebatlı kasalar, yükleme ekipmanı | Bekliyor |
| 10 | R09 Kalite kontrol | Ölçüm tezgâhı/aletler, numuneler | Bekliyor |
| 11 | R12 Kazan | Kazanlar, manometre, vana, boru | Bekliyor |
| 12 | R04 Yemekhane | Masalar, banklar, servis ve kişisel eşya | Bekliyor |
| 13 | R08 Revir | Yatak, dolap, sağlık kayıtları | Bekliyor |
| 14 | R03 Duş ve WC | Bölmeler, sıhhi tesisat, lavabo | Bekliyor |

P-03 V2 inceleme varlığı: `ArtSource/ProductionHall/P03_V2/P03_HeroPress_V2.blend`. Görseller `Builds/ProductionArt/P03_V2/` altında. Tamamen nötr malzemeli geometri, 68.040 üçgenlik detaylı model. Oyun için son üçgen bütçesi ve LOD kullanıcı formu onayladıktan sonra belirlenir. Henüz Unity sahnesine taşınmadı. Önceki art denemesi, doku kalitesi ve model yönelim hataları nedeniyle onaylanmış üretim modeli sayılmaz.
