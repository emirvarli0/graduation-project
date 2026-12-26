# Sessizliğin Çarkları — fabrika rework uygulaması

## Unity teslimi

- Oynanabilir sahne: `Assets/Scenes/FactoryRework.unity` (Build Settings ilk sahne).
- Harita üretimi: `Assets/Editor/FactoryReworkBuilder.cs`; sahne ve navigasyon verisi ayrı üretilir. Önceki `FactoryOpenHall` ve kamera çalışma sahneleri korunur.
- Yeni görev akışı: `Assets/Scripts/Blockout/FactoryMaintenanceInvestigation.cs`; mevcut `InvestigationPlayerController`, delil defteri, portreli diyalog ve envanter yeniden kullanılır.
- Bu sahnede eski dişli toplama ve yuvaya takma görevine ait nesneler ve hedefler bulunmaz. Eski sahneler kendi sistemlerini kullanmaya devam eder.

## Brief kapsamı

| Brief maddesi | Uygulama |
|---|---|
| Geniş üretim holü ve kesintisiz yaya yolu | 72×54 m zemin; ortada pres, kesim, torna, kontrol masası; çevresinde şeritli yaya döngüsü. Ayrıca malzeme servis rotası ve akış işaretleri. |
| Personel ve sosyal alan | Personel girişinde turnikeler, doğrudan soyunmaya geçiş, yalnız soyunma odasından erişilen duş/WC, yemekhane/mola. |
| Bakım ve yönetim | Atölye, kazan, idari ofis, kontrol ve güvenlik, arşiv, tek girişli revir, kalite/laboratuvar ile depo-sevkiyat. |
| Olay yeri | P-03 pres çevresindeki fiziksel, yükseltilmiş sarı-siyah şerit ve dikmeler; tek güney açıklığı. |
| Hiyerarşi | Zonlar oda adlarıyla, dekor ve etkileşim kökleri ayrılarak düzenlendi. |
| İş emri | WO-17; P-03 için sıkışma, DS-18 eski parça ve DS-47 sözde değişim. Teknisyenden veya iş emri masasından alınır. |
| Fiziksel çelişki | Eski parça etiketi ve 22.10 olay formu deftere eklenir. |
| Kontrol odası | Makine sicili okunur, üç istasyondan doğru olan seçilir; yanlış seri için açıklama ve tekrar deneme. |
| Arşiv | Revizyon defteri ve seçim ekranı; yanlış saat veya istasyon için somut hata geri bildirimi. 22.26 B-17 onayı çantaya eklenir. |
| Bakım | P-03 kumandasından iş emri kapanır; durum ışığı ve yazısı değişir, test silindiri hareket eder. Teknik kat yetkisi envantere eklenir. |
| Teknik kata geçiş | Kilitli fiziksel kapı ve kapalı navigation linki açılır, karakter iki kollu merdivenden 8 m yükseklikteki teknik denetim girişine yürür. B-17'nin sahibini bulma hedefiyle kesit kapanır. |

## Kontroller

- `Builds/FactoryRework/routes.txt`: oda ve etkileşim yaklaşım rotaları, kilit öncesi üst kat ve merdiven hacminin erişilememesi, şeridin üç farklı taraftan gelen rotaları tek açıklığa yönlendirmesi.
- `Builds/FactoryRework/play-mode-mission.txt`: gerçek NavMesh yürüyüşü, normal takip kamerasından collider ekran seçimi, normal etkileşim işleyicileri, hem seri hem arşivde iki yanlış seçimin reddi, doğru çözüm, envanter, kapı/hat durumu ve üst kat sonu.
- `Builds/FactoryRework/01-plan.png`, `02-isometric.png`, `03-incident.png`: Unity sahne görüntüleri.
- `04-station-feedback.png`, `05-archive-feedback.png`, `06-technical-arrival.png`: Play modundan alınmış UI/ilerleme görüntüleri.

## Kapsam sınırı

Bu teslim ilk üretim görevinin teknik denetim girişine kadar tamamlanmış akışını içerir. Teknik katın tam soruşturma alanları ve yönetim katı sonraki üretim konusudur. Mevcut çevre modelleri ve üç NPC blockout/placeholder düzeyindedir; ayrı karakter ve çevre sanat çalışması gerekir. İlk kez oynayan dış oyuncuyla süre ölçülmedi. Otomatik testler hızlandırılmış karakter hareketiyle çalışır; kullanıcının gerçek oyun süresini ölçmez.

Unity'de açılan sahnenin adı `FactoryRework`. `Tools > Crew > Vize > Validate Rework` ile editör rotaları, Play modunda `rework-smoke` yerel editör komutuyla otomatik görev turu, `Capture Rework` ile görüntüler üretilebilir. `Build Sessizliğin Çarkları Rework` sahneyi üretim kodundan yeniden kurar; sahnede manuel sanat düzeni yapıldıktan sonra mevcut sahneyi kullanın.
