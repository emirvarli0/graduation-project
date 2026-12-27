# Fabrikanın Kalbi — Bölüm 1 geliştirme notları

Tarih: 27 Aralık 2026 · Branch: `feature/item-use` · Commit: `0cd7a53` (henüz push edilmedi)

> **Spoiler:** Bu notta bulmaca çözümleri var.

## 1. Kontroller

| İşlem | Nasıl |
| --- | --- |
| Yürü / incele | Sol tık |
| Dur | Sağ tık |
| Yakınlaştır | Fare tekerleği |
| Harita / Defter | M / Tab |
| Eşya seç | Envanterde eşyaya tıkla |
| Eşyayı bırak | Tekrar tıkla, sağ tık ya da Esc |
| Eşyayı kullan | Eşya seçiliyken nesneye tıkla |

Eşya seçiliyken nesnenin üstüne gelince `Conta → Çay semaveri` gibi yazar. Eşya uymuyorsa "burada işe yaramaz" uyarısı çıkar ve eşya seçili kalır.

## 2. Şu an oynanabilen zincir

Sahne: `Assets/Scenes/FactoryRework.unity`

1. **Bakım atölyesi:** Montaj tezgâhına tıkla. Orhan'ın notunu okursun; İngiliz anahtarı, multimetre ve yedek basınç contası envantere gelir.
2. **Yemekhane:** Semavere tıklarsan buhar kaçırdığını öğrenirsin. **Conta**'yı seçip semavere tıkla; **Termos çay** gelir.
3. **Kazan dairesi:** **Termos çay**'ı seçip Usta Ziya'ya tıkla.
4. **Vana panosu** (kazan dairesi duvarı): Basınçları dengele. Ziya o geceyi anlatır ve duşlara buhar gider.

## 3. İpuçları ve çözümler

### Vana bulmacası

Hedef: Duşlar **80**, Üretim Isıtma **60** PSI. Merkez Tahliye **90**'ı geçemez.

| Vana | Etkilediği hatlar |
| --- | --- |
| 1 | Üretim Isıtma + Duşlar |
| 2 | Duşlar + Merkez Tahliye |
| 3 | Üretim Isıtma + Merkez Tahliye |

Başlangıç: Üretim 50, Duşlar 30, Merkez 70.

| Sıra | Hamle | Üretim | Duşlar | Merkez |
| --- | --- | --- | --- | --- |
| 1 | 3. vanayı iki kez kıs | 30 | 30 | 50 |
| 2 | 1. vanayı üç kez aç | 60 | 60 | 50 |
| 3 | 2. vanayı iki kez aç | 60 | 80 | 70 |

- Sınırı aşan hamle geri çevrilir, ceza yoktur.
- **Sıfırla** düğmesi başlangıca döndürür.
- 60 saniye takılınca oyunda ipucu çıkar.

### Orhan'ın dolabı (PDF'de var, henüz yapılmadı)

Şifre **0521**: yemekhane kota panosundaki `0419` + duş aynasındaki `+102`.

## 4. Henüz yapılmayanlar

| Adım | Eksik |
| --- | --- |
| Turnike | Kayıt makinesi, üç dişli, vardiya çıktısı |
| Bant 3 | Multimetre bulmacası, sayaç logu |
| Yemekhane | 0419 kota panosu, semaver sıcaklık düğmesi |
| Duş | Buhar yazısı, ayak izleri, gider, eldiven |
| Dolap | 0521 kilidi, gizli defter, yarım Form 42-B |
| Rıfat | Sayaç loguyla sıkıştırma, Form 42-B |
| Revir | Nermin'le üç çelişki sorgusu |
| Final | Çıkarım panosu, kart lehimleme, arşiv kapısı |

Ayrıca: Bölüm 2 oda kilitleri, kayıt sistemi, ses, ek ve opsiyonel mekanikler.

## 5. PDF'de netleşmesi gerekenler

1. Vinç, sigorta ve torna "Ana Akış" işaretli ama 10 adımlık tabloda yok. Torna parçasının kullanım yeri yazmıyor.
2. Bant 3'e güç vermenin iki yolu anlatılmış (multimetre eşleştirme ve sigorta panosu). İlişkileri belli değil.
3. Lehim havyasının nereden alınacağı yazmıyor.
4. Kart tamiri "opsiyonel" bölümde listelenmiş ama bölümü bitirmek için zorunlu.

## 6. Yeni nesne bağlama

Nesnede `InvestigationSpot`, tetikleyici bir collider ve yaklaşma noktası olmalı. Üstüne ihtiyaca göre:

| Bileşen | Ne yapar |
| --- | --- |
| `InvestigationPickup` | İlk incelemede eşya verir |
| `InvestigationItemUse` | Seçili eşyayı kabul eder; tüketme, ön koşul kanıt, ödül eşya ayarlanır |
| `InvestigationValvePuzzle` | Vana panelini açar |

Envanter eşya adları birebir eşleşmeli: `İngiliz anahtarı`, `Multimetre`, `Yedek basınç contası`, `Sıcak termos çay`.

## 7. Dikkat edilecekler

- **Ziya** artık eski WO-17 iş emrini vermiyor; iş emri atölyedeki noktadan alınıyor.
- Eski WO-17 görev paneli hâlâ ekranda.
- Sahne kaydında Unity iki yeni etkileşimin yanında 13 ışık bileşeni daha ekledi (büyük ihtimalle URP ışık verisi). Sahneyi aynı anda düzenleyen varsa koordinasyon gerekir.
- Vinç bulmacası ana üretim holüne dokunur; `AGENTS.md` gereği yerleşim değişikliği için ekip onayı lazım.
- Konsoldaki `ClaudeBridge` hatası 58888 portunun dolu olmasından; büyük ihtimalle başka bir Unity penceresi açık.
- Proje OneDrive klasöründe. Dosya kilidi ya da yavaşlık olursa OneDrive dışına taşı.

## 8. Test durumu

- Play modunda zincir koddan çalıştırıldı ve geçti.
- Eski görevin yürüme testi (`rework-smoke`) geçti.
- Vana panelinin görünümü ekran görüntüsüyle kontrol edildi.
- **Denenmedi:** envantere ve panel düğmelerine fareyle tıklama, rota doğrulaması (`Validate Rework`).

## 9. Unity MCP kurulumu

Paket: MCP for Unity v9.7.3. Unity'de **Window > MCP for Unity** → Transport **HTTP**, adres `http://127.0.0.1:8080` → sunucuyu başlat.

## 10. Commit dışında kalanlar

`ProjectSettings/EditorBuildSettings.asset`, `ProjectSettings/ShaderGraphSettings.asset`, `.vscode/`, `graduation-project.slnx`
