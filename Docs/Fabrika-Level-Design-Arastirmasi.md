# Fabrika ve level design araştırması — yeni zemin kat

## Tasarım kararı

Yaklaşık 48 × 32 m boyutlu, seri metal bağlantı parçaları üreten, eski bir endüstri fabrikası. Zemin katta tek yüksek tavanlı üretim salonu, açık bakım bölgesi, işçi alanı ve camlı vardiya sorumlusu ofisi bulunur. Sevkiyat üretim hattının sonunda küçük bir işlevsel alan olarak kalır. Üst kat merdiveni girişte görülebilen bir hedef olur. Bu boyutlar oyun tasarımı için başlangıç ölçüleridir; gerçek fabrika projesi veya iş güvenliği uygunluk değerlendirmesi değildir.

![Yeni kat planı](Fabrika-Yeni-Zemin-Kat.png)

## 1. Endüstriyel düzen araştırması

| Yerleşim tipi | Gerçek kullanım | Oyuna uygunluk |
|---|---|---|
| Process / fonksiyonel | Farklı işlerin aynı makine türlerinde işlendiği atölyeler | İşlevsel, ancak farklı departmanlar arasında dolaşım hızla gereksiz karmaşıklık yaratabilir. |
| Product / hat | Standart parçanın işlemlerden belirli sırayla geçmesi | Oyuncu üretimi tek bakışta okuyabilir; ölümün gerçekleştiği tezgâhın öncesi ve sonrası anlamlıdır. |
| Cellular / hücre | Parça ailesine göre yakın konumlanan işlem grupları | Görsel bölgeler, servis erişimi ve kompakt bulmaca alanları için uygun. |
| Fixed position / sabit konum | Büyük ürünün yerinde kaldığı, personel ve ekipmanın ürüne gittiği düzen | Gemi, büyük türbin gibi ürünlere uygun; mevcut küçük makine/dişli varlıklarıyla daha az uyumlu. |

Seçim: ürün hattı + işlevsel bakım bölgesi. Ham malzeme kabulü → kesim → pres → işleme → kalite kontrol → paketleme/sevkiyat. Dolaplar ve kayıt masası işçi girişine, bakım tezgâhı makinelere, sorumlu ofisi üretimi görebilen bir kenara yerleşir. Malzeme şeridi ile yaya dolaşımı renk ve zemin işaretleriyle ayrılır; hat üzerinden geçiş gerekiyorsa belirlenmiş geçiş noktaları kullanılmalı. Olay sırasında hat durdurulmuş olabilir. Hareketli konveyör sistemini vize için zorunlu yeni bir mekanik yapmayalım.

Kaynaklar: [OpenStax, Facility Layout](https://openstax.org/books/introduction-business/pages/10-3-location-location-location-where-do-we-make-it), [LibreTexts, Facility Layout](https://biz.libretexts.org/Courses/Northeast_Wisconsin_Technical_College/Introduction_to_Operations_Management_%28NWTC%29/06%3A_Process_Design/6.04%3A_Facility_Layout), [Nuova Tecnica, plant layout](https://www.nuovatecnica.com/en/blog/optimising-layout-industrial-plant.md), [UPV, U-shaped assembly cells](https://www.youtube.com/watch?v=ZgPCN0RKitY).

## 2. Oyun level design araştırması

| Tipoloji | Avantaj | Bu kat için karar |
|---|---|---|
| Linear / corridor | Amaç sırası yönetilebilir | Açılış ve finalde kullan; bütün kata yayma. |
| Hub-and-spoke | Bilinen merkezden farklı etkinliklere gidip dönme | Üretim salonu merkez. İşçi alanı, bakım ve ofis etrafında. |
| Loopback | İkinci rota ve mekânın yeniden anlam kazanması | Makine hattının her iki tarafından dolaşılabilsin. |
| Branch-and-bottleneck | Araştırma sırası esnek, ilerleme koşulu ortak | İlk kanıtlar farklı sırayla bulunabilir; iki zincir yüzleşmede birleşir. |
| Open network | Çok sayıda rota, serbest keşif | Vize ölçeğinde dört belirgin bölgeden oluşan sınırlı dolaşım ağı yeterli. |

[The Level Design Book — Typology](https://book.leveldesignbook.com/process/layout/typology), [Flow](https://book.leveldesignbook.com/process/layout/flow) doğrultusunda gerçekçi dolaşım ve oyuncunun doğal olarak seçtiği kısa yollar blockout üzerinden karşılaştırılmalıdır.

### Oyun referanslarına uygulama

- **Chants of Sennaar**: mimari ve toplulukların yaşam biçimi birlikte tasarlanır, bulmacada bilgi farklı bağlamlarda yeniden görülür. İşçi defterindeki bir bilgi fiziksel makinenin etiketinde veya bakım evrakında tekrar karşılık bulmalı. [Sanat yönetmeni incelemesi](https://www.gamedeveloper.com/design/deep-dive-the-visual-tapestry-of-i-chants-of-sennaar-i-), [bulmaca tasarımı röportajı](https://www.gamedeveloper.com/design/immersing-players-in-the-culture-of-a-people-with-language-puzzler-chants-of-sennaar).
- **Return of the Obra Dinn**: inandırıcı bir işleyen mekân, karakter rolleri ve ilişkileri üzerinden soruşturma kurulabilir. Lucas Pope gemiyi araştırarak tasarladığını, ipucu ağının anlaşılması için defterin geliştirilmesi gerektiğini anlatıyor. Bizde makine, vardiya, çalışan ve bakım kayıtları aynı olaya bağlanmalı. [Geliştirici röportajı](https://www.gamedeveloper.com/design/for-lucas-pope-i-return-of-the-obra-dinn-i-was-a-bunch-of-appealing-design-problems), [IGF röportajı](https://www.gamedeveloper.com/business/road-to-the-igf-lucas-pope-s-i-return-of-the-obra-dinn-i-).
- **The Talos Principle 2**: merkez mekânlar ve bulmaca bölgeleri arasındaki bağlantı, bulmacaların aşamalı öğrenilmesini destekler. Bizde zorunlu bulmacalar az sayıda ve birbiriyle ilişkili; yürüyüş mesafesi kısa olmalı. [Puzzle tasarımına genel bakış](https://indiegameculture.com/guides/the-talos-principle-2-puzzle-design-guide/), [Croteam röportajı](https://thinkygames.com/features/two-bonus-interview-clips-featuring-the-talos-principle-2-team/).

## 3. Yeni map design ve oyun akışı

- Girişte ilk bakışta görülen üç şey: büyük pres, üst kat merdiveni, çalışmayı bırakan üretim hattı. Bunlar yön bulmanın temel referansları.
- Olay yeri için ayrı oda yok. Presin çevresinde izler, kontrol formu ve devre dışı emniyet mekanizması görülüyor.
- İşçi alanı, kişisel hikâye ve ilk çelişki için mekânsal olarak daha sıcak ve dar. Dolap ve kayıt masası oyuncuya çalışanı tanıtır.
- Bakım bölgesi üretim salonuna açık. Teknisyenin makineye ulaşımı mantıklı; alet, rapor ve parça bulmacaları aynı bölgede toplanır.
- Sorumlunun ofisi camlı; işçiler salonundan görülebilir ama daha düzenli, daha sıcak ve erişimi kontrollü. Sınıf farkı ilk katta bile görülmeye başlar.
- Basamaklar ve kapı en başta görülebilir. Oyuncu yetki alamadan üst kata ulaşamaz; finalde görünür bir değişim olarak erişim açılır.

İlk zincir: presin kontrol formu → işçi alanı ve vardiya kaydı → işçinin ifadesi → fiziksel kayıt çelişkisi. İkinci zincir: bu bilgiyle teknisyene ulaşma → bakım raporu ve mevcut kilit/parça mekanizmasını çözme → presin emniyet düzeniyle ilişkilendirme. İki sonuç sorumluyla konuşmada birleşir. Üst kat erişimi, soruşturmanın bir sonraki aşaması olur. Bunlar önerilen görev durumlarıdır; cinayetin kesin faili bu planla belirlenmez.

## 4. Üretime aktarılacak yerleşim

Koordinatları planın sol üst köşesini (0,0) kabul eden X ve plan-Y eksenleri olarak veriyorum; Unity Z ekseni ters çevrilebilir. Görsel 1 m başına eşit ölçek kullanır.

| Alan | Başlangıç / ölçü | İşlev / varlıklar |
|---|---|---|
| Salon | 0,0 / 48×32 m | Tek döşeme, dış kabuk, kolonlar, açık makine hatları |
| İşçi alanı | 0,0 / 12.4×6.8 m | Dolaplar, bank, kayıt masası, işçi N1 (7.5,3.7) |
| Bakım | 14,0 / 21×7 m | Açık tezgâhlar, yedek parça, alet panosu, teknisyen N2 (23.5,5.2) |
| Sorumlu ofisi | 36,0 / 12×6.8 m | Cam bölme, masa, arşiv, N3 (42.3,3.5) |
| Pres P-03 | 16.2,12 / 7.2×6.2 m | Ana görsel odak, olay yeri güney yüzü |
| Merdiven | 40.4,24.3 / 7.6×7.7 m | Kilitli giriş, fiziksel üst kat geçişi |
| Spawn | 2,29 | Açık giriş, kameraya uygun görüş hattı |

Eski sahnedeki 16×18 m birbirinden bağımsız dört oda ve 48 m boyunca koridor, yeni planın ana alanları için mimari olarak kullanılmayacak. Mevcut assetler ve görev modülleri yeni konumlarına taşınırken etkileşim kökleri/kimlikleri, collider ve envanter referansları korunmalı. Vardiya sorumlusu ofise taşınır; mekanizma bakım bölümüne yerleşir. Önceden hazırlanmış oda bazlı kamera değişimleri açık salonun görüş ve kadraj yapısıyla yeniden ayarlanmalı.

Kamera planı: salonda tek, daha yakın takip kadrajı; işçi alanında ve ofiste belirli sabit kadrajlar; presin yanında inceleme kompozisyonu; bakımda tezgâh odağı. Açık bölgelerde görünmez oda sınırları kameranın sık sık kesmesine neden olmamalı.

## 5. Blockout kabul ölçütleri

1. Yeni plan üzerinde giriş, pres, çalışanlar, bakım ve merdiven ilk bakışta veya kısa keşifle bulunabilir.
2. Tüm ana etkileşimlerin yaklaşım noktasına en az bir gerçek NavMesh rotası var; merkez hattının iki tarafı dolaşılabilir.
3. Üst kat kilidi yürüyüş veya tıklama yoluyla atlanamaz. Gerekli deliller kilit öncesinde erişilebilir.
4. İşçi alanı ve cam ofisin kapı geçişi/çıkışı kamerada okunur; açık üretim alanı gereksiz kamera geçişi üretmez.
5. Oyuncu testlerinde gereksiz yürüyüş süresi ve geri dönülmek zorunda kalınan noktalar kaydedilir. 15–20 dk hedefi, geometrik uzaklıkla değil araştırmanın içeriğiyle sağlanır.
6. Üretim hattında forklift/palet bölgeleri, makineler, ışık ve kişisel eşyalar kullanılarak gerçek işlev okunabilir; koridor etiketleri zorunlu yön bulma aracı olmaz.

Durum: araştırma ve ölçekli öneri tamamlandı. Unity sahnesi bu tasarıma göre henüz yeniden oluşturulmadı; yeni blockout ayrı sahnede uygulanıp NavMesh, tıklama ve kamera testinden geçecek.
