# Vize vertical slice: mevcut durum, kalite hedefi ve iki günlük üretim planı

## Karar

Vize hedefi: tek katta, dört araştırma alanı, üç önemli NPC, birbirini açan iki bulmaca zinciri ve görünür bir bölüm sonundan oluşan 15–20 dakikalık bitmiş kesit. Süre şu an ölçülmüş değildir; ilk kez oynayan kişilerle doğrulanacaktır. Final oyun için konuşulan dört kat ve yaklaşık üç saat ayrı bir uzun vadeli hedeftir.

Mevcut proje geniş bir oynanabilir bloklama ve kullanılabilir bulmaca altyapısıdır. Henüz son ürün kalitesinde bir vertical slice değildir. İki gün içinde en büyük kazanım, seçilen alanda bütünlük sağlamaktır. Modern puzzle oyunlarının tamamındaki model, animasyon ve içerik hacmine iki günde ulaşma garantisi verilemez; hedefimiz küçük kesitte tutarlı sanat yönü, güçlü kadraj, okunabilir etkileşimler ve tamamlanmış bir araştırma deneyimidir.

## İncelemenin dayanağı ve sınırı

- Unity sürümü: 6000.3.8f1.
- Build listesindeki ilk sahne `FactoryInvestigation`; açık editör sahnesi `FactoryCameraDoors`. Kamera geliştirmesi henüz başlangıç build'ine taşınmamış.
- `FactoryCameraDoors` sahnesinden editör üzerinden yeniden beş referans görüntüsü alındı. Koridor ve olay yeri kadrajları incelendi.
- NPC roster görüntüsü, ana karakterin Unity önizlemesi, harita oluşturucu, etkileşim, hareket, kamera ve görev kodları incelendi.
- Eski kayıtlı testler 17 kapıda kamera/gezinme ve özgün ekip bulmacalarında başarılı sonuç içeriyor. Bunlar yeni vize sahnesinin uçtan uca oyuncu testi yerine geçmez.
- Bu inceleme sırasında Windows oyuncu build'i bulunamadı. Henüz oyuncu süresi, tam cinayet akışı, bağımsız build performansı veya ses deneyimi doğrulanmadı.
- Çalışma alanında mevcut değiştirilmiş ve Git'e eklenmemiş çok sayıda dosya var. Bu dosyalar korunarak ayrı sahnede çalışılıyor.

## Mevcut durum

| Alan | Bulgu | Vize açısından sonuç |
|---|---|---|
| Harita | Bodrum, zemin ve üst kat; 17 oda; iki fiziksel merdiven | Kapsam ve dolaşım gereğinden büyük. Sadece dört alana odaklanılmalı. |
| Oda ölçeği | Standart odalar 16 × 18 m, koridor 6 m | Önceki geniş mekân kararı korunmalı. Boşluğu rastgele eşya ile doldurmak yerine işlevsel çalışma adaları kurulmalı. |
| Kamera | Koridorda izometrik takip; odalarda otomatik perspektif kadrajlar | Güçlü temel. Seçilen dört odada gerçek etkileşim noktalarıyla yeniden kontrol edilmeli. |
| Oyuncu | Konturlu, stilize keçi karakteri mevcut | Görsel dil için en güçlü mevcut dayanak. Sıfırdan karakter değişimine gidilmemeli. |
| Animasyon | Ana karakterde rig ve eklemli yürüyüş yok; bütün modele hareket uygulanıyor | Karakterin zeminde kayması görünür kalite açığı. Yürüyüş, duruş ve ayak teması için sınırlı ama gerçek çözüm ayrılmalı. |
| NPC | Altı kalıcı kimlik; modeller renkli çöp adam | Teslim görüntüsünde en belirgin geçicilik. Üç aktif karakterin okunabilir model/siluet ve tutarlı portreleri gerekli. |
| Çevre | Tuğla, karo ve metal paleti var; birçok prop basit blok geometri | Olay yeri ve atölye tanınabiliyor; ancak kişisel izler, işlevsel detaylar, kenar işçiliği ve özgün odak objeleri eksik. |
| Işık | Soğuk ortam ile sıcak pratik ışık karşıtlığı mevcut | Atmosfer için kullanılabilir. Önemli ipuçları, yüzler ve çıkışların okunabilirliği kadraj bazında düzenlenmeli. |
| Etkileşim | Tıkla-yürü, yaklaş-incele, delil defteri ve kat haritası var | Temel korunmalı. İnceleme ile gerçek çıkarımın birbirinden ayrılması gerekiyor. |
| Görev/bulmaca | Portreli diyalog, rapor teslimi, envanter, çekmece, anahtar, sandık, PIN, üç dişli ve mekanik kapı var | Yeni bir envanter veya diyalog sistemi yazmaya gerek yok. Mevcut zincirler hikâyeyle ilişkilendirilmeli. |
| Hikâye | Deliller açıklama ekliyor; bazı ifadeler delile bağlı değişiyor | Tamamlanmış cinayet çıkarımı, müdür yüzleşmesi ve hikâyeye bağlı üst kat erişimi henüz yok. |
| İlerleme | Merdivenlere araştırma tamamlanmadan gidilebiliyor; rapor üst katta | Konuşulan ilk-kat kesitiyle çelişiyor. Gerekli görev malzemesi alt katta erişilebilir olmalı. |
| Arayüz | Birden fazla mevcut sistem birlikte çalışıyor | Panel, envanter, defter ve harita çakışmaları; küçük çözünürlük ve uzun Türkçe metinler kontrol edilmeli. |
| Paketleme | Kamera sürümü build başlangıcı değil; bağımsız teslim build'i doğrulanmadı | İlk gün bir deneme build'i, ikinci gün aday build şart. |

## Görsel kalite için referanslardan çıkarılan ölçütler

Chants of Sennaar'ın sanat yönetmeni, mimariyi, kültürleri ve görsel dili birlikte geliştirdiklerini anlatıyor. Buradan bizim için çıkarım: her odanın işlevi, onu kullanan insan ve araştırma aynı kadrajda anlaşılmalı. Basit geometri, tutarlı tasarım ile güçlü olabilir.

Loco Motive'in resmî ekran görüntüleri karakter, kişisel eşya, mobilya, renk ve ışığın aynı sahnede birbirini desteklemesini gösteriyor. Bizim hedefimiz onun pixel art tekniğine geçmek değil; mevcut keçi karakterinin çizgisine uygun çevre ve NPC bütünlüğü kurmak.

Kaynaklar:

- [Chants of Sennaar — sanat yönetmeninin görsel tasarım incelemesi](https://www.gamedeveloper.com/design/deep-dive-the-visual-tapestry-of-i-chants-of-sennaar-i-)
- [Loco Motive — resmî oyun ve ekran görüntüleri](https://robust.games/locomotive)

### Vize için sanat yönü

- Stilize endüstriyel dünya; mevcut karakterin kontur, sade renk kütlesi ve yıpranmış kıyafet dilini temel al.
- Renkler: isli petrol yeşili, koyu metal, kirli krem kâğıt, soluk ahşap; sıcak ışık ve sınırlı oksit kırmızısı vurgu.
- Karakter, ortam ve portreler arasında aynı ışık/değer ve kontur mantığı olsun. Fotoğraftan üretilmiş farklı üsluptaki karakteri sadece hazır olduğu için bu kesite ekleme.
- Her alan için bir ana odak, bir insan izi ve bir araştırma odağı tanımla. Dekoratif her objeyi etkileşimli yapma.
- Yakın kadrajda görünen ana makine ve dolapları geliştir; uzak ve küçük kalan prop'larda daha basit üretim kullan.
- Delili yalnız renkle işaretleme: şekil, yerleşim, ışık ve hover geri bildirimi birlikte çalışsın.

## Aciliyet ve önem sırası

P0: bitmezse kesit teslim edilebilir sayılmaz. P1: vize kalitesi için gerekli, ancak P0 akışını bozacak büyük sistem değişikliği yapılmaz. P2: zaman kaldığında.

| Sıra | Öncelik | İş | Gerekçe / bağımlılık | Bitti kabulü |
|---|---|---|---|---|
| 1 | P0 | Ayrı vize sahnesi, dört alan ve üç NPC kapsamı | Bütün üretimin sınırını belirler | Oyuncu gerekli alanlara ulaşır; kapsam dışına kaçamaz; kaynak sahneler korunur. |
| 2 | P0 | Başlangıç, iki zincir, yüzleşme ve kapanışın tek görev akışı | Sanatın neyi anlatacağını belirler | Yeni oyundan bölüm sonuna tüm durumlar tanımlıdır; üst kata bağımlı zorunlu eşya yoktur. |
| 3 | P0 | Mevcut bulmacaları bu akışa bağla | Yeniden sistem yazımını önler | Yanlış denemeler kilitlemez; gerekli nesneler kaybolmaz; tekrar konuşma ve inceleme çalışır. |
| 4 | P0 | Kamera, tıklama ve yol bulmayı dört odada doğrula | İyi görünen fakat kullanılamayan kadraj teslimi engeller | Her kritik nesneye tıklanır, karakter yaklaşır, panel kapanır ve odadan çıkılır. |
| 5 | P0 | Erken Windows build'i | Editörde görünmeyen paketleme sorununu erkenden bulur | Unity açık olmadan uygulama açılır ve aynı görev akışı çalışır. |
| 6 | P1 | Olay yeri ve ana makine görsel düzeni | İlk izlenim ve cinayetin anlaşılması | Tek ekran görüntüsünde odak, olay ve araştırılacak alan ayrışır. |
| 7 | P1 | Üç NPC modeli ve portre tutarlılığı | Çöp adamlar bütün sahneyi prototip gösteriyor | İşçi, teknisyen ve sorumlu siluet/kıyafet/aksesuarla ayrılır; portreleri rolleriyle eşleşir. |
| 8 | P1 | Diğer üç alanın çevre ve ışık düzeni | Ana oda ile kalan alan arasında kalite uçurumu oluşmamalı | Her alanda özgün odak ve yaşanmışlık var; geçici bloklar görünür kadrajda kalmıyor. |
| 9 | P1 | Oyuncunun yürüyüş ve duruş kalitesi | Hareket sırasında karakterin yere oturmasını sağlar | Hareket/duruş geçişi temiz; belirgin kayma veya yön sıçraması yok. |
| 10 | P1 | Arayüz ve metin düzenleme | Hikâyeyi okuyabilmek ve amaç takip etmek için | Kritik metinler taşmıyor; tek giriş aynı anda iki panel açmıyor; amaç anlaşılır. |
| 11 | P1 | Ses ve küçük ortam hareketleri | Ağır hikâye ve çalışan fabrika hissini tamamlar | Kontrol edilmiş ortam, adım, mekanizma ve etkileşim sesleri; ses ayarı mevcut. |
| 12 | P0 | Bağımsız oyuncu testi ve teslim adayı | Kâğıt üzerindeki süreyi ve bitirilebilirliği doğrular | En az iki ilk kez oynayan kişi, açıklama almadan bitirir; kritik hata sıfırdır. |
| 13 | P2 | İlave dekor, alternatif replik ve sunum çekimleri | Teslim akışından sonra değer katar | Önceki maddeler kapanmışsa uygulanır. |

Son test P0 olmasına rağmen üretim sırasının sonundadır. P1 sanat işleri teslimden önce yapılacak zorunlu kalite çalışmalarıdır; tamamen sona bırakılmayacaktır.

## Dört alanın önerilen kullanımı

Mevcut geniş oda ölçüleri korunur. Koridor bir bağlantıdır; beşinci içerik alanı olarak genişletilmez.

| Alan | Mevcut oda | İşlev | Görsel üretim odağı |
|---|---|---|---|
| Olay yeri | G06 | Kaza anlatısındaki ilk çelişki | Ana makine, güvenlik mekanizması, sahne izleri, yarım kontrol formu |
| İşçi alanı / kayıt masası | G02 | Ölen kişiyi tanıma, vardiya kaydı, ilk zincir | Kişisel dolap, yarım bırakılmış eşya, kayıt masası; özgün soyunma işlevi korunur |
| Bakım atölyesi | G07 | Teknisyen, raporu anlamlandırma, araç/mekanizma bağlantısı | Alet panosu, çalışma tezgâhı, farklı kullanılmışlık izleri |
| Sevkiyat / sorumlu noktası | G08 | İkinci zincir, saklanan belge ve final yüzleşmesi | Mekanik kapı, evrak alanı ve sorumlunun geçici çalışma noktası |

Üç önemli NPC: mevcut kalıcı kimlikleriyle `NPC_WORKER`, `NPC_TECHNICIAN`, `NPC_SUPERVISOR`. Kimlikler korunur; model ve diyalog değişimi aynı etkileşim kökünde yapılır. Kalan NPC'ler bu kesitte gerekli değildir.

Bu yerleşim üretim önerisidir; asıl olayın kim tarafından işlendiğini peşinen belirlemez. Vardiya sorumlusunun finaldeki işlevi erişimi kontrol etmektir; otomatik olarak katil değildir.

## İki zincir ve hikâye ritmi

| Bölüm | Hedef | Önerilen akış |
|---|---:|---|
| Açılış | 2 dk | İş kazası açıklaması, açık araştırma amacı, işçiyi kişiselleştiren küçük bir ayrıntı |
| Zincir A | 4–5 dk | Olay yeri formu → vardiya kaydı → işçi ifadesindeki çelişki → bakım raporunu anlamlandırma |
| Zincir B | 5–6 dk | İlk zincirden edinilen bilgi → erişim/kap bulmacası → mevcut mekanizma → örtbası gösteren belge |
| Yüzleşme | 3–4 dk | İki zincirin kanıtlarını birlikte kullanma; yetersiz kanıtla gelindiğinde anlamlı geri dönüş |
| Kapanış | 1–2 dk | Müdür/sorumlu üzerinden erişim yetkisi; kilitli merdivenin açılması ve kısa bölüm sonu |

Bu dağılım bir tahmindir. Zincir A ve B'nin ayrıntılı çözüm grafiği sonraki üretim işidir. Mevcut dişli, PIN ve rapor zincirlerini sebepsiz arka arkaya koymak yerine en güçlü iki zincire indir. Bulmacanın çözümü yeni bir hikâye bilgisi açmalı.

Ağır anlatı, zorunlu uzun bekleme veya açıklamasız dolaşma anlamına gelmez. NPC'nin susması, bir eşyanın sahibini öğrenmek ve sonraki konuşmada değişen tavır, kısa kesitte de ağırlık yaratabilir. Bilginin anlaşılması için alan bırak; oyuncunun hareketini yavaşlatarak süre üretme.

## İki günlük takvim

48 saatlik teslim penceresinde yaklaşık 24 odaklı üretim saati planlanmıştır. Kalan zaman dinlenme, aktarım, dış oyuncu testi ve beklenmeyen sorunlar içindir. Tahminler mevcut sistemlerin yeniden kullanımına dayanır; garanti değildir.

### Birinci gün — yaklaşık 12 aktif saat

| Çalışma saati | İş | Kontrol noktası |
|---|---|---|
| 0–2 | İnceleme, rapor, ayrı sahne ve kapsam | Dört alanın teknik temeli hazır |
| 2–5 | Görev durumları, iki zincirin grafiği, diyalog ve delil yazımı | Başlangıçtan sona açık bağımlılık zinciri |
| 5–8 | Zincirleri ve final erişimini mevcut sistemlere bağlama | Geçici sanatla dahi bitirilebilir akış |
| 8–9 | Tıklama/gezinme kontrolü ve erken Windows build'i | Editör dışından ilk tam tur |
| 9–12 | Olay yeri için model, çevre ve ışık kalite hedefi | Bir örnek odada görsel dil belirlenmiş |

### İkinci gün — yaklaşık 12 aktif saat

| Çalışma saati | İş | Kontrol noktası |
|---|---|---|
| 0–4 | Üç NPC'nin ortak model dili, rol ayrımı ve portreleri | Geçici çöp adamlar teslim kadrajından çıkmış |
| 4–7 | Diğer alanların çevresi, ışık ve karakter hareketi | Kesit boyunca tutarlı görünüm |
| 7–8 | UI, metin, ses ve etkileşim geri bildirimi | Hikâye ve bulmacalar okunabilir |
| 8–10 | İki bağımsız oyuncu testi; süre, takılma ve hataların kaydı | Kritik sorunların somut listesi |
| 10–12 | Yalnız kritik düzeltme, aday build, temiz açılış, yedek | Teslim klasörü ve çalışan son sürüm |

İlk gün sonunda akış bitmiyorsa oda veya bulmaca sayısı azaltılır; test ve paketleme süresi kesilmez. İkinci günün son dört aktif saatinde yeni özellik eklenmez.

## Zaman baskısında kapsam azaltma

Korunacaklar: olay yeri, üç anlamlı karakter etkileşimi, iki bağlı zincir, araştırma sonucu, erişim açılması, tutarlı görünüm, çalışan build.

Ertelenecekler: ikinci katın oynanabilir içeriği, kalan 13 odanın sanat üretimi, seslendirme, alternatif sonlar, yeni ana karakter, yüz animasyonu, kapsamlı NPC günlük rutini, yeni envanter/diyalog altyapısı ve yüksek çözünürlüklü prop çeşitliliği.

Üç NPC için ortak bir üretim temeli kullanılabilir; yalnız renk değişimi yeterli değildir. Siluet, kıyafet, aksesuar ve duruşla ayrım sağlanır. Detay sayısını azaltmak tercih edilebilir; çöp adamı final tasarım olarak bırakmak tercih edilmez.

## Teslim kabul listesi

- [ ] Yeni oyundan başlayıp sahne/Inspector müdahalesi olmadan bölüm sonuna ulaşılabiliyor.
- [ ] Görev amacı açılışta anlaşılır; iki zincir gerçekten birbirini açıyor.
- [ ] Diyaloglar olayın insanlar üzerindeki etkisini hissettiriyor; sadece yapılacaklar listesi vermiyor.
- [ ] Yetersiz kanıtla yüzleşme, yanlış PIN ve yanlış nesne kullanımı kalıcı kilitlenme yaratmıyor.
- [ ] Kapsam dışı oda/merdiven erişimi kapalı; gerekli hiçbir eşya kapının yanlış tarafında kalmıyor.
- [ ] Kilitli üst kat erişimi yalnız gerekli final koşuluyla açılıyor; kısa bölüm sonu var.
- [ ] Etkileşim hedefleri ve oda çıkışları her kamera açısından kullanılabiliyor.
- [ ] Üç NPC ve oyuncu aynı görsel dünyaya ait; teslim kadrajında geçici çöp adam yok.
- [ ] Olay yeri ile diğer alanlar arasında belirgin kalite uçurumu yok.
- [ ] Yürüyüş, duruş ve yüzleşme kadrajında belirgin kayma veya kırpılma yok.
- [ ] Türkçe metinler ve UI 1920×1080 ve 1366×768'de okunabilir; paneller üst üste binmiyor.
- [ ] Başlatma, yeniden başlatma, ses kontrolü ve çıkış kullanılabilir.
- [ ] En az iki dış oyuncunun ilk oynayış süresi ve takıldığı yerler kaydedilmiş.
- [ ] Bağımsız Windows build'i temiz açılıyor; iki ardışık tam turda kritik hata yok.

## Başlanan ilk iş

`FactoryVizeSliceBuilder`, mevcut otomatik kamera sahnesinden ayrı bir `FactoryVizeSlice` üretmek için eklendi. Hedef: G02/G06/G07/G08, üç kalıcı NPC, alt kata taşınmış mevcut ofis görev modülü, kapsam sınırları ve ayrı navigasyon verisi. Kaynak sahne ve başlangıç build listesi değiştirilmez.

Bu adım son sanat veya bitmiş hikâye değildir. Zincirlerin hikâyeyle birleştirilmesi, final anahtarı/yetki mantığı, merdiven açılması ve bitiş ekranı sonraki P0 işidir. Otomatik rota kontrolü, bulmaca çözülmüş veya ilk kez oynayan kişinin kesiti bitirmiş olduğu anlamına gelmez.

Teknik doğrulama sonuçları ve başlangıç görüntüleri yerel `Builds/VizeSlice/` klasörüne yazılır. Üretim durumu `Docs/Vize-Uretim-Durumu.md` dosyasında tutulur.
