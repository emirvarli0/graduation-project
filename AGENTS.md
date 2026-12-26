# Fabrikanın Kalbi — ekip ve yapay zekâ çalışma kuralları

## Önce okunacaklar

1. [Güncel Bölüm 1 tasarım brief'i](Docs/Fabrikanin-Kalbi-Bolum-1-Tasarimi.pdf) hikâye, karakter ve bulmaca akışının kaynağıdır.
2. [Üretim rehberi ve yol haritası](Docs/Fabrikanin-Kalbi-Uretim-Rehberi.md) mevcut Unity uygulamasını, korunacak kararları ve sonraki görevleri açıklar.
3. [README](README.md) kurulum, kontroller ve ekip Git akışını açıklar.

Eski Docs raporları ve eski sahneler geçmiş prototipleri belgeler. Güncel PDF ve üretim rehberindeki kararlar önceliklidir.

## Aktif proje

- Unity **6000.3.8f1**, URP 17.3, AI Navigation 2.0.10. Proje sürümünü veya paketleri ekip kararı olmadan yükseltme.
- Başlangıç sahnesi `Assets/Scenes/FactoryRework.unity`. Geçmiş deney sahneleri ayrı tutulur.
- Şu anda oynanabilir eski WO-17 görev akışı bulunuyor. Yeni PDF'deki Rutin Kaza hikâyesi aşamalı olarak entegre edilecek.
- Aktif kadro bakım görevlisi keçi, Şef Porsuk Rıfat, Hemşire Leylek Nermin ve Usta Kaplumbağa Ziya. Kunduz Orhan maktuldür.

## Korunacak tasarım ve teknik kararlar

- Kamera izometrik/ortografik takip kamerası, hareket point-and-click ve gerçek NavMesh yürüyüşüdür. Kapıdan geçiş, tıklanabilirlik, katlar ve kilitli geçit davranışını koru.
- Ana üretim holü R13 ve onaylanan P-03 olay yeri sanatı hazırdır. Yerleşimini, makinelerini, geometrisini veya sahne hiyerarşisini değiştirmek için ekipten açık yönlendirme gerekir.
- Çevre odaları rahat dolaşıma uygun, orta ölçekte ve düzenlidir. Kapı önü, NPC yaklaşma noktası ve bulmaca erişimi boş kalmalıdır. Odaları gereksiz büyütme; mobilyayı doğru yerlere koy.
- Görsel dil çizim hissi veren stylized 3D storybook, iki tonlu toon gölge, ince koyu kontur, mat ve soluk endüstriyel renklerdir. Keçiyi ve üç NPC'yi görsel referans al. Aynı anatomi, oran, kontur ve malzeme düzenini sürdür.
- Oyuncu modeli `Assets/Characters/GoatFactoryWorker/`, NPC modelleri `Assets/Characters/ChapterOneNPCs/` altındadır. NPC portrelerini kendi modellerine ve sabit kimliğine bağla.
- `InvestigationNpcIdentity` ve `InvestigationSpot` etkileşim kökleri ayrıdır. Visual alt nesnesi yalnızca görsel prefab içerir. Sabit NPC ID'lerini, collider ve approach bağlantılarını, delil ID'lerini koru.
- Var olan envanter, portreli diyalog, bildirimler, not defteri ve hareket sınıflarını yeniden kullan. Yeni bağımsız paralel sistemler eklemeden önce mevcut sınıfları incele.
- Mahremiyet ve hikâye mimarisi önemlidir: duş/WC yalnızca soyunma odasından, revir tek kapıdan erişilir. Bölüm 2 kilitleri yeni brief'e göre aşamalı bağlanmalıdır.

## Unity hiyerarşisi ve uygulama

- Oda kökleri `R01`–`R14`, teknik üst giriş `T01`. Zeminde ana mimari, çevre odaları, üretim holü ve teknik geçiş ayrı gruplardır.
- Oda içinde `ZEMİN`, `MOBİLYA`, `EKİPMAN`, `ETKİLEŞİMLER`, `KARAKTERLER`, `AYDINLATMA`, `TABELALAR` gruplarını kullan. Her masa, dolap ve makine kendi düzenlenebilir köküne sahip olmalı.
- Görsel asset değişimini prefab ve material üzerinden yap. Kök, collider, yaklaşma noktası ve görev nesnelerini yanlışlıkla silme.
- Hierarchy adlarında `/` kullanılır. Unity `Transform.Find` bu karakteri yol ayırıcı olarak yorumlar; literal ad ararken doğrudan çocukları dolaş.
- Mevcut sahneyi incele; tüm sahneyi üreten menü komutlarını sırf bir özelliği değiştirmek için çalıştırma. Üretim holünün onaylı sanatını yeniden oluşturucu ile yanlışlıkla kaybetme.

## Git ve doğrulama

- Güncel `main` üzerinden ayrı ve odaklı feature branch aç. Aynı sahneyi veya prefabı iki kişi aynı anda düzenlemeden önce koordinasyon kur.
- Unity `.meta` dosyaları birlikte commit edilir. GUID'leri yeniden üretme, sahne/Paket/ProjectSettings değişikliklerini sırf formatlamak için değiştirme.
- `Library/`, `Temp/`, `Logs/`, `obj/`, `Builds/`, IDE cache'leri ve Blender otomatik yedekleri yereldir.
- Son değişiklikten sonra derleme hatalarını kontrol et. Yerleşim değiştiyse NavMesh'i güncelle, oda erişim ve kamera tıklama kontrollerini çalıştır. Normal Play giriş noktasında ilgili özelliği dene.
- `Tools > Crew > Vize > Validate Rework` mevcut 32 rotayı kontrol eder. Mevcut görev akışı için Play modunda `rework-smoke` editör job'ı kullanılır. Sonuçlar `Builds/FactoryRework/` altında yerel oluşur.
- Her teslimde ne değiştiğini, test sonucunu ve varsa henüz tamamlanmayan PDF kapsamını açıkça yaz.
