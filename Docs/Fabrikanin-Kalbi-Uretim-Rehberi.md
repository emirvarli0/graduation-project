# Fabrikanın Kalbi — Bölüm 1 üretim rehberi

**Güncel brief** [Bölüm 1: Rutin Kaza](Fabrikanin-Kalbi-Bolum-1-Tasarimi.pdf)

**Güncel oynanabilir sahne** `Assets/Scenes/FactoryRework.unity`

Bu rehber ekip üyeleri, Claude, Codex ve diğer yapay zekâ destekli geliştiriciler için ortak çalışma bağlamıdır. PDF hikâye ve tasarım kaynağıdır. Eski iş emri prototipi çalışır durumda tutulurken yeni brief'e geçilir.

## 1. Oyunun kimliği

Fabrikanın Kalbi, fabrikanın örttüğü bir cinayeti araştıran point-and-click macera oyunudur. Oyuncu bakım görevlisi olarak aletleri kullanır, mekanik sistemleri kurcalar, kanıtları karşılaştırır ve bürokratik prosedürleri kendi aleyhlerine çevirerek gerçeği ortaya çıkarır.

- **Temalar:** işçilerin yabancılaşması, kota ve terfi baskısı, şirket bürokrasisi, kara mizah, gizli üretim.
- **Bölüm 1 — Rutin Kaza:** hedef süre yaklaşık 18–25 dakika. İsteğe bağlı yan bulmacalar keşif süresini uzatır.
- **Oynanış:** gerçek 3D fabrikada izometrik takip kamerası, tıkla-yürü, yerinde nesne inceleme, araç tabanlı bulmaca, envanter, portreli diyalog, kanıt/çıkarım panosu.
- **Ton:** ciddi soruşturma, gündelik işçi dili ve karikatürize endüstriyel bürokrasi. Bilgiyi gözlem ve etkileşimle ver.
- **Gizem:** fabrika altındaki nefes benzeri uğultu ve Bölüm 0 / Merkez hakkındaki ipuçları merak uyandırır. Ahtapot Bölüm 1'de gösterilmez.

## 2. Mevcut teslim ve hedef brief arasındaki ayrım

| Durum | İçerik |
| --- | --- |
| Hazır | Keçi oyuncu modeli, tıkla-yürü ve kamera; R13 ana üretim holü ve P-03 olay yeri; 12 yeniden düzenlenmiş çevre odası; fiziksel navigasyon ve teknik kat geçişi. |
| Hazır | Rıfat, Nermin, Ziya 3D prefabları, kimlikleri, şeffaf diyalog portreleri ve uygun odalardaki yerleşimleri. |
| Hazır | Önceki oynanabilir WO-17 iş emri akışı, envanter, delil defteri, portreli konuşmalar, makine ve arşiv karşılaştırmaları, teknik erişim kilidi. |
| Yeni brief'e göre yapılacak | Kunduz Orhan soruşturması, yeni olay zamanı ve deliller, araçlar, mekanik bulmacalar, üç NPC'nin yeni konuşmaları, Form 42-B ve çıkarım panosu, Bölüm 2 erişim kartı. |
| Sonraki | Yeni brief'e göre erişim durumları, opsiyonel keşifler, art/rig ve ses cilası, gerçek oyuncuyla süre ve zorluk testi. |

Eski görevdeki P-03, DS-18/DS-47, WO-17 ve B-17 kayıtları mevcut prototipin sistem testi için korunmaktadır. Yeni hikâyede bunlar PDF'deki Bant 3 ve Orhan delil zinciriyle yer değiştirirken testler ve sahne etkileşimleri birlikte güncellenir.

## 3. Karakter kadrosu ve kesin tasarım dili

![Bölüm 1 NPC modelleri](../ArtSource/ChapterOneNPCs/ChapterOneNPCs_Lineup.png)

| Karakter | Tür / rol | Bölümdeki konum | Sabit kimlik |
| --- | --- | --- | --- |
| Ana karakter | Keçi / bakım görevlisi | Bakım atölyesi, tüm erişilebilir alanlar | Oynanabilir investigator |
| Şef Rıfat | Porsuk / vardiya amiri | Ana üretim alanı veya yemekhane | `NPC_SUPERVISOR` |
| Hemşire Nermin | Leylek / revir görevlisi | Revir | `NPC_MEDIC` |
| Usta Ziya | Kaplumbağa / kıdemli kazan ustası | Kazan dairesi | `NPC_TECHNICIAN` |
| Orhan | Kunduz / maktul, besin işleme işçisi | Hikâye ve deliller | Aktif NPC gerekmiyor |

Keçi ve NPC'lerin tasarım dili **storybook hissi veren stilize 3D**. Boya renkleri soluk ve sıcak, gölge iki kademeli, çizgi ince koyu ve anatomik parçalar mümkün olduğunca bütünlüklüdür. İş kıyafetleri mesleği anlatır ve silüetler farklıdır. Porsuk geniş ve otoriter, leylek uzun ince ve kuralcı, kaplumbağa kısa ve eskimiş iş tulumlu emektardır. Yeni modelleri aynı stil, ölçek ve kamera koşullarında kontrol et.

- Keçi kaynağı: `ArtSource/GoatFactoryWorker_Storybook.blend`, `ArtSource/BuildStorybookGoat.py`.
- NPC kaynağı: `ArtSource/ChapterOneNPCs/ChapterOneNPCs.blend`, `ArtSource/BuildChapterOneNPCs.py`.
- NPC Unity prefabları: `Assets/Characters/ChapterOneNPCs/Prefabs/`.
- Ortak toon ve ink shader'ları: `Assets/Characters/GoatFactoryWorker/Shaders/`; `GoatWorkerSetup` ve `ChapterOneNpcSetup` prefab üretimini yapar.
- Portre üretimi: `ArtSource/RenderChapterOneNpcPortraits.py`. Hazır PNG'ler `Assets/Resources/Portraits/` altındadır. `InvestigationNpcDefinition.dialoguePortrait` konuşan karakteri belirler.
- Karakterler şu an sabit pozlu 3D modeller. Oyuncunun mevcut hareket görünümü çalışır. Rig ve eklemli animasyon ayrı bir sonraki iş paketidir.

## 4. Mekân düzeni ve hierarchy

![Güncel zemin kat planı](Current-Factory-Layout.png)

Mevcut fabrika toplam 82 × 64 m dış zarfı içindedir. Ana üretim holü R13 46 × 30 m ve onaylanmış makine/olay yeri konumlarını korur. Çevre odaları orta ölçektedir; amaç karakterin içeri girebilmesi, NPC ile konuşabilmesi ve nesnelere rahat yaklaşabilmesidir.

| Oda | Güncel ölçü | Yerleşim |
| --- | --- | --- |
| R01 Personel giriş | 18 × 12 m | Kayıt masası, turnike sırası, boş giriş rotası |
| R02 Soyunma | 18 × 14 m | Kenar dolaplar, banklar, açık merkez |
| R03 Duş/WC | 18 × 10 m | Duş kabinleri, tuvaletler, lavabo; tek bağlantı soyunma |
| R04 Yemekhane | 18 × 12 m | Çevrede masalar ve semaver; Rıfat için açık sohbet alanı |
| R05 İdari ofis | 18 × 16 m | Masa, sandalyeler, dosya rafları |
| R06 Kontrol/güvenlik | 15 × 16 m | Konsollar, kayıt ve karşılaştırma masaları |
| R07 Arşiv | 15 × 16 m | Raflar, iki kayıt masası ve erişim alanı |
| R08 Revir | 16 × 16 m | Yataklar, hemşire masası, dolap ve Nermin |
| R09 Laboratuvar/kalite | 18 × 27 m | Duvar hattında kontrol tezgâhları ve konsollar |
| R10 Depo/sevkiyat | 18 × 37 m | Raflar, sandıklar, açık servis yolu |
| R11 Bakım | 13 × 18 m | Tezgâhlar, takım rafı ve yedek parça alanı |
| R12 Kazan | 13 × 18 m | Kazanlar arkada, Ziya için açık ön alan |
| R13 Üretim | 46 × 30 m | Onaylanan üretim ve olay yeri |
| R14/T01 Teknik geçiş | Mevcut fiziksel merdiven | Kilitli geçiş ve teknik kat varış noktası |

Yeni PDF'de Bölüm 1 erişimi bakım, üretim, personel girişi, soyunma/duş, yemekhane, kazan ve revir alanlarıyla sınırlıdır. Duşun yalnızca soyunmadan erişilmesi ve revirin tek girişi bulmaca mantığının parçasıdır. Kontrol/güvenlik, arşiv, idari ofis, laboratuvar ve sevkiyatın arka çıkışı Bölüm 2'ye ayrılır. Mevcut prototip bu erişim kilitlerini henüz yeni hikâyeye göre uygulamıyor.

### Scene Hierarchy

```text
Factory mission
  01 / ÜRETİM KATI
    00 / MİMARİ
      DIŞ KABUK
      ORTAK DUVARLAR VE KAPILAR
      ZEMİN YÜZEYLERİ
    01 / ÇEVRE ODALARI
      R04 / Yemekhane ve mola
        00 / ZEMİN
        01 / MOBİLYA
        02 / EKİPMAN
        04 / KARAKTERLER
          NPC / NPC_SUPERVISOR / Şef Rıfat
            Visual
            Approach
            Label
        05 / AYDINLATMA
        06 / TABELALAR
      R06 / Kontrol ve güvenlik
        03 / ETKİLEŞİMLER
          Makine sicili
            Approach
    02 / ANA ÜRETİM HOLÜ
      R13 / Ana üretim holü
    03 / TEKNİK GEÇİŞ
  02 / TEKNİK DENETİM GİRİŞİ
  PLAYER / goat investigator
  Main Camera
  UI / inventory and portrait dialogue
```

Yeni assetler kendi düzenlenebilir köklerinde, mümkün oldukça prefab instance şeklinde tutulur. Her mesh'i oda köküne yığma. Fizik collider'ları ve görev noktalarını görsel assetlerden ayır. Bir asset değişiminde mevcut etkileşim kökünü, NPC kimliğini, yaklaşma noktasını veya GUID'yi kaybetme.

## 5. Bölüm 1 zincirleme bulmaca akışı

Aşağıdaki özet PDF'deki ilerlemeyi uygulamak için referanstır. Hikâye metninin ve sonuçların tam ayrıntısı PDF'dedir. Bu zincirin tamamı henüz mevcut oynanabilir sahneye aktarılmadı.

| Sıra | Mekân ve eylem | Kazanım / bir sonraki kilit |
| --- | --- | --- |
| 1 | Bakım tezgâhını incele, Kunduz Orhan'ın notunu ve bakım araçlarını al. | İngiliz anahtarı, multimetre, yedek basınç contası; Bant 3 notu. |
| 2 | Turnike kayıt makinesinde sıkışan kâğıdı aç, üç dişliyi düzenle. | 22:08 gizli Merkez yetkili kartı; 22:12–22:15 voltaj düşüşü. |
| 3 | Bant 3 yedek hafızasını multimetre ile enerjilendir, sayaç logunu oku. | Bant 22:11'de durdurulmuş; Rıfat'ın 22:15'te çalıştığı iddiası çelişiyor. Kanıt #1. |
| 4 | Yemekhane semaverini conta ile tamir et; termosa çay al ve kota listesini incele. | Sıcak termos çay ve Orhan'ın 0419 kota numarası. |
| 5 | Ziya'ya çay ver, üç bağlı basınç vanasını dengele. | Duş hattı 80 PSI, üretim hattı stabil; Ziya'nın tanıklığı ve duşlara buhar. |
| 6 | Soyunma odasından duşa ulaş. Buharlı aynayı ve gideri incele. | Ayna +102 şifre ipucu, siyah yağlı/tuzlu iz, siyah lekeli eldiven parçası. |
| 7 | Orhan'ın dolabını 0419 + 102 = 0521 ile aç. | Gizli sevkiyat defteri, yarım Form 42-B. Üretimin Bölüm 0 / Merkez'e aktarılması. Kanıt #2. |
| 8 | Makine sayacı çelişkisiyle Rıfat'tan imzalı ve mühürlü Form 42-B al. | Revir dosyasına erişim. |
| 9 | Nermin'e formu ver ve otopsi raporundaki üç çelişkiyi delillerle eşleştir. | Gerçek ölüm sebebi, üst kat örtbas emri, kırık erişim kartı. Kanıt #3. |
| 10 | Üç ana kanıtı çıkarım panosunda birleştir; atölyede erişim kartını lehimle. | Arşiv/laboratuvar geçişi açılır. Bölüm 1, fabrikanın altındaki uğultu ve ikinci bölüme geçişle kapanır. |

Katil kimliğini uydurma. Bölüm 1'in netleşen sonuçları, Orhan'ın kaza sonucu ölmediği, üst yönetim/güvenlik erişimli birinin iz temizlediği ve Orhan'ın gizli sevkiyatı keşfettiği için susturulduğudur.

### Ek mekanikler

- **Ana akış:** tavan vinciyle X/Y sandık kaydırma, 100A sınırına göre sigorta yükü dengeleme, torna tezgâhında servis parçası şekillendirme.
- **Opsiyonel:** kota otomatı plinko/kanalları, üç halkalı paslı dolap kilidi, mekanik ecza şurup ölçümü (8–5–3 ml ile 4 ml), boruları dinleme, delikli vardiya kartını ışık masasında hizalama.
- **Final tamiri:** 5×5 devre kartında Güç–Veri–Toprak çiftlerini yanmış kareleri aşarak, yolları kesiştirmeden köprüleme.

Bulmacalarda tek tuşla sıfırlama ve hata cezası olmaması, 60 saniye sonra bakım el kitabındaki kademeli ipucu, tatmin edici metal tıkı/buhar/sigorta geri bildirimi gibi PDF kurallarını koru.

## 6. Teknik sistem haritası

| Sistem | Ana dosyalar |
| --- | --- |
| Güncel sahne | `Assets/Scenes/FactoryRework.unity` |
| Point-and-click hareket ve ekran seçimi | `Assets/Scripts/Blockout/InvestigationPlayerController.cs`, `InvestigationInput.cs` |
| Kat/kamera, evidence kaydı, not defteri, harita | `FactoryInvestigationLevel.cs`, `InvestigationRoom.cs` |
| Etkileşim ve NPC kimliği | `InvestigationSpot.cs`, `InvestigationNpcIdentity.cs`, `InvestigationNpcDefinition.cs` |
| Mevcut görev prototipi | `FactoryMaintenanceInvestigation.cs` |
| Portreli diyalog, envanter, bildirim ve eski panel altyapısı | `FactoryAdventureSystem.cs`, `FactoryGame.cs` |
| Oda üretim ve yerleşim araçları | `Assets/Editor/FactoryReworkBuilder.cs`, `FactoryReworkPeripheralBuilder.cs` |
| R13 sanat kurulumu | `FactoryProductionArtInstaller.cs`, `FactoryPressArtInstaller.cs` |
| NPC kurulumu ve prefab üretimi | `FactoryChapterOneNpcInstaller.cs`, `ChapterOneNpcSetup.cs`, `GoatWorkerSetup.cs` |
| Mevcut QA | `FactoryReworkPlayValidation.cs`, `FactoryInvestigationEditorJobs.cs` |

Sistem eklemeden önce mevcut sınıfı oku ve normal giriş noktasını kullan. Örneğin oyuncu tıklandığında mevcut `InvestigationSpot.Interact()` işleyicisinin çalışması gerekir. Yeni kanıt, karakter veya bulmaca ID'lerini sahnedeki görsellerle karıştırma.

## 7. Takım için yol haritası

### A. Hikâye ve durum makinesi — öncelik 1

1. PDF'nin 10 adımını yürütülebilir bir durum akışı olarak tasarla; eski görev akışını hemen silme.
2. Orhan, Bant 3, Merkez yetkili kartı, Form 42-B ve üç kanıt için tutarlı sabit ID'ler belirle.
3. Bölüm 1 kilitlerini uygula; önceki prototipte açık olan Bölüm 2 odalarına yeni hikâye başlamadan geçilemesin.
4. Başlangıçtan finale kadar kanıt ve konuşma ön koşullarını doğrula. Aynı etkileşim ikinci kez çalıştırıldığında eşya çoğalmasın, görev bozulmasın.

### B. Mekanik bulmacalar ve envanter — öncelik 1

1. Mevcut tıkla-incele ve envanterle bütünleşen İngiliz anahtarı, multimetre ve conta seçimlerini bağla.
2. Turnike, sayaç, semaver, vana, dolap ve revir raporu bulmacalarını küçük ve ayrı UI bileşenleri halinde yap.
3. Her mini bulmacaya geri dönülebilir durum, sıfırlama ve ipucu mekanizması ekle.
4. Kanıt panosu ve erişim kartı lehimleme ile Bölüm 1 sonunu birleştir.

### C. Mekân ve art — öncelik 2

1. Onaylı R13 merkezi ve yeni çevre oda ölçülerini koruyarak ihtiyaç olan makine, vana, dolap ve semaverin görsel ayrıntılarını tamamla.
2. Yeni dekor assetlerini kapıların önüne, gözlem veya yaklaşma alanlarına taşırma.
3. İhtiyaç olduğunda mevcut toon karakter pipeline'ı ile rig, animasyon ve poz düzeni geliştir.
4. Her görsel değişikliği güncel prefab ve normal oyun kamerasında değerlendir.

### D. Diyalog ve sunum — öncelik 2

1. Porsuk Rıfat'ın kota/terfi takıntısını, Nermin'in prosedür ve korkusunu, Ziya'nın tecrübesini yansıtan konuşma zincirleri yaz.
2. Konuşan karakterin sabit kimliğine bağlı doğru portrenin sağda, oyuncunun solda çıkmasını koru.
3. Envanter/kanıt metinleri, UI okunabilirliği ve erişilebilir butonları test et.

### E. Entegrasyon ve QA — her adım

- Tek sahnede aynı anda bir ana düzenleme sahibi olsun. Diğer ekip üyeleri kendi prefab, UI ve C# dosyalarında ayrı branch'lerde çalışabilir.
- Önce küçük, çalışır bir zincir halkasını tamamla; ardından diğer halkalara geç. Her değişiklik ilgili normal oynanış yoluyla doğrulansın.
- Yanlış cevaplar, tekrar etkileşim, eşya eksikliği, pencere kapanması ve kilitli kapı durumlarını dene.
- Oyun baştan sona yeni PDF'nin gerektirdiği akışta oynanabildiğinde süreyi gerçek oyuncuyla ölç.

## 8. GitHub ve doğrulama

- Unity Hub'da repo kökünü **6000.3.8f1** ile aç. Unity'nin indirdiği paketler ve ürettiği Library cache'i Git'e eklenmemelidir.
- Yeni işler için güncel `main` üzerinden feature branch aç; ekip arkadaşının değişikliklerinin üzerine eski yerel dosya yükleme. PR'da kısa amaç, değişen dosyalar ve test sonucu ver.
- Unity `.meta` GUID'leri sahne ve prefablarda ilişkileri taşır. Asset dosyası oluşturduğunda meta dosyasını da commit et.
- Büyük sahne dosyalarında değişiklikleri koordineli yap. Görsel, hiyerarşi, script ve NavMesh değişiklikleri gerekiyorsa tek tutarlı teslim oluştur.
- `Tools > Crew > Vize > Validate Rework` rota kontrollerini yapar. Mevcut Play görev kontrolü yerel editor mailbox'ta `rework-smoke` ile yürütülür.
- Uygulama veya yeni AI'lar için `AGENTS.md` kök çalışma sözleşmesidir; `CLAUDE.md` aynı sözleşmeye yönlendirir.

### Son doğrulanan temel

26 Aralık 2026'da 32/32 rota/erişim kontrolü, üç NPC'nin kamera tıklanabilirliği ve mevcut WO-17 prototipinin gerçek yürüyüş, oyuncu seçimi, yanlış cevap iyileştirme ve teknik kata varış testi başarıyla tamamlandı. Üç NPC için konuşma ekranları Play modunda doğru portre ile doğrulandı. Bu doğrulamalar mevcut prototipe aittir; yeni PDF'nin henüz uygulanmamış bulmacaları için tamamlandı ibaresi kullanılmamalıdır.

Doğrulama kopyaları: [rota raporu](Validation/FactoryRework-routes.txt), [Play görev raporu](Validation/FactoryRework-playtest.txt), [oda düzeni](Validation/PeripheralRooms.txt), [NPC yerleşimi](Validation/NPC-placement.txt).
