/// <summary>Player-facing goals of the implemented Rutin Kaza investigation.
/// Evidence IDs remain the source of progress; unavailable steps are not exposed.</summary>
internal static class InvestigationChapterOneObjectives
{
    internal sealed class Task
    {
        public readonly string EvidenceId;
        public readonly string Title;
        public readonly string Guidance;
        private readonly string[] prerequisites;

        public Task(string evidenceId, string title, string guidance, params string[] prerequisites)
        {
            EvidenceId = evidenceId;
            Title = title;
            Guidance = guidance;
            this.prerequisites = prerequisites;
        }

        public bool IsAvailable(FactoryInvestigationLevel level)
        {
            foreach (string prerequisite in prerequisites)
                if (!level.HasEvidence(prerequisite)) return false;
            return true;
        }
    }

    internal static readonly Task[] All =
    {
        new Task("orhan-note", "Bakım tezgâhını incele", "Bakım atölyesinde Orhan'ın notunu ve aletlerini ara."),
        new Task("turnstile-open", "Kayıt makinesini aç", "Personel girişindeki sıkışmış kayıt makinesini aletlerinle incele.", "orhan-note"),
        new Task("shift-printout", "Vardiya kaydını kurtar", "Kayıt makinesindeki dişlileri hizalayarak çıktıyı al.", "turnstile-open"),
        new Task("rifat-statement", "Rıfat'la konuş", "Bant 3'ün başındaki vardiya amirinden kazayı anlatmasını iste.", "shift-printout"),
        new Task("rifat-left", "Bant 3'e erişim sağla", "Rıfat'ın dikkatini dağıtarak paneli inceleyebileceğin bir fırsat yarat.", "shift-printout", "rifat-statement"),
        new Task("crane-trace", "Vinçle kasaları kaydır", "Üretim holündeki vinç kumandasıyla kasaları güvenli park alanlarına taşı.", "rifat-left"),
        new Task("bant3-powered", "Bant 3'e güç ver", "Üretim holündeki sigorta panosundan hafıza panelini besle.", "crane-trace"),
        new Task("bant3-panel-open", "Arka paneli incele", "Bant 3'ün arkasındaki paneli multimetre ile ölç.", "bant3-powered"),
        new Task("machine-log", "Sayaç logunu al", "Hafıza panelindeki bağlantıları kontrol edip makine kaydını çıkar.", "bant3-panel-open"),
        new Task("samovar-fixed", "Semaveri onar", "Yemekhanedeki semaveri incele; bir termos sıcak çay hazırla.", "orhan-note"),
        new Task("ziya-tea", "Ziya'ya çay götür", "Kazan dairesinde Usta Ziya ile konuşmayı dene.", "samovar-fixed"),
        new Task("showers-steam", "Buhar hattını dengele", "Kazan dairesindeki vana panosuyla Ziya'ya yardım et.", "ziya-tea"),
        new Task("quota-code", "Orhan'ın kota numarasını öğren", "Yemekhanedeki haftalık kota panosunu incele.", "orhan-note"),
        new Task("mirror-code", "Buharlı aynayı incele", "Soyunma odasından duşlara gir, aynadaki izleri incele.", "showers-steam"),
        new Task("black-glove", "Gider ızgarasını kaldır", "Duş kabinindeki gideri İngiliz anahtarıyla aç.", "showers-steam"),
        new Task("service-key-copy", "Servis anahtarını tornada üret", "Üretim holündeki torna tezgâhında kırık örneğe uygun profili kes.", "broken-service-key"),
        new Task("orhan-secret-notebook", "Orhan'ın dolabını aç", "Soyunma odasındaki koruma mandalını aç ve iki sayı ipucunu birleştir.", "quota-code", "mirror-code", "service-key-copy"),
        new Task("nermin-met", "Revir dosyasını sor", "Nermin'le konuş ve gerekli onayı öğren.", "form-draft"),
        new Task("form-stamped", "Rıfat'a sayaç kaydını göster", "Makine kaydıyla Rıfat'ı sıkıştır, Form 42-B'yi mühürlet.", "form-draft", "machine-log"),
        new Task("true-medical-note", "Muayene raporunu çürüt", "Revirde üç ifadeyi fiziksel kanıtlarla eşleştir.", "form-stamped", "black-glove", "machine-log"),
        new Task("deduction-complete", "Çıkarım panosunu tamamla", "Defterde açılan Çıkarım Panosu sekmesinde cinayeti çöz.", "clue-1", "clue-2", "clue-3"),
        new Task("card-repaired", "Erişim kartını lehimle", "Bakım tezgâhında üç bakır devreyi kesiştirmeden onar.", "deduction-complete", "broken-access-card"),
        new Task("chapter-one-complete", "Üst kat geçişini aç", "Arşiv veya laboratuvar kapısındaki kart okuyucusunu kullan.", "card-repaired"),
        new Task("upper-floor-reached", "Merdivenden üst kata çık", "Üretim holünün güneydoğusundaki merdiven artık açık. Yukarı çık.", "chapter-one-complete")
    };
}
