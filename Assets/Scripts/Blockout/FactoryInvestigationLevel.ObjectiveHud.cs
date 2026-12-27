using UnityEngine;

public sealed partial class FactoryInvestigationLevel
{
    private string objectiveHudId;
    private GUIStyle objectiveTitle, objectiveGuide, objectiveMeta, objectiveControl;

    private InvestigationChapterOneObjectives.Task CurrentHudObjective()
    {
        if (activeObjectives.Count == 0) return null;
        foreach (var task in activeObjectives) if (task.EvidenceId == objectiveHudId) return task;
        objectiveHudId = activeObjectives[0].EvidenceId;
        return activeObjectives[0];
    }

    private Rect ObjectiveHudRect()
    {
        float width = Mathf.Min(352f, Mathf.Max(238f, Screen.width * .28f));
        return new Rect(18f, 18f, width, width < 290f ? 164f : 142f);
    }

    private void EnsureObjectiveStyles()
    {
        if (objectiveTitle != null) return;
        objectiveTitle = IndustrialUiArt.StableText(new GUIStyle(GUI.skin.label)
        {
            fontSize = 17, fontStyle = FontStyle.Bold, wordWrap = true, alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(0,0,0,0), normal = { textColor = InvestigationHudSkin.Text }
        });
        objectiveGuide = IndustrialUiArt.StableText(new GUIStyle(GUI.skin.label)
        {
            fontSize = 13, wordWrap = true, alignment = TextAnchor.UpperLeft,
            padding = new RectOffset(0,0,0,0), normal = { textColor = InvestigationHudSkin.Text }
        });
        objectiveMeta = IndustrialUiArt.StableText(new GUIStyle(objectiveGuide)
        {
            font = IndustrialUiArt.Heading, fontSize = 11, alignment = TextAnchor.MiddleLeft,
            normal = { textColor = InvestigationHudSkin.Accent }
        });
        objectiveControl = IndustrialUiArt.StableText(new GUIStyle(objectiveGuide)
        {
            fontSize = 12, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold,
            normal = { textColor = InvestigationHudSkin.Text }
        });
    }

    private string ObjectiveAction(InvestigationChapterOneObjectives.Task task)
    {
        switch (task.EvidenceId)
        {
            case "orhan-note": return "Bakım atölyesine git. Tezgâha tıklayıp Orhan'ın notunu ve aletleri al.";
            case "turnstile-open": return "Çantadan İngiliz anahtarını seç, personel girişindeki kayıt makinesine tıkla.";
            case "shift-printout": return "Kayıt makinesini aç. Üç dişlinin işaretini üste getir.";
            case "rifat-statement": return "Bant 3 şeridinin girişinde duran Şef Rıfat'a tıklayıp kaza hakkında konuş.";
            case "rifat-left": return "Vardiya çıktısı elindeyken Rıfat'la yeniden konuş ve onu çaya yönlendir.";
            case "crane-trace": return "Ana holdeki vinç kumandasına tıkla. Kasaları A ve B park alanlarına kaydır.";
            case "bant3-powered": return "Sigorta panosunu aç. 100 A sınırında Bant 3'e güç aktar.";
            case "bant3-panel-open": return "Çantadan multimetreyi seç, Bant 3'ün arka paneline tıkla.";
            case "machine-log": return "Hafıza panelinde renkli kabloları ölçülen voltaja göre bağla.";
            case "samovar-fixed": return HasEvidence("samovar-gasket") ? "Semaveri aç. Orta ayarda çayı demle ve termosu doldur." : "Yedek basınç contasını çantadan seç ve yemekhanedeki semavere tıkla.";
            case "ziya-tea": return "Sıcak termos çayı çantadan seç, kazan dairesinde Usta Ziya'ya tıkla.";
            case "showers-steam": return "Ziya'nın yanındaki vana panosunu aç. Duş hattını 80 PSI'a getir.";
            case "quota-code": return "Yemekhanenin duvarındaki kota panosunu incele.";
            case "mirror-code": return "Soyunma odasının iç kapısından duşlara geç ve buharlı aynaya tıkla.";
            case "black-glove": return "İngiliz anahtarını seç. Duş kabinindeki gider ızgarasını kaldır.";
            case "service-key-copy": return "Üretim holündeki P-04 torna tezgâhına git. Kırık parçanın profilini eşleştir.";
            case "orhan-secret-notebook": return "Soyunma odasında Orhan'ın kilitli dolabına tıkla. Kota ve ayna notlarını birlikte kullan.";
            case "nermin-met": return "Revire git ve Nermin'e Orhan'ın sevk formunu sor.";
            case "form-stamped": return "Rıfat'a tekrar tıkla. Sayaç loguyla Form 42-B'yi imzalat.";
            case "true-medical-note": return "Nermin'e mühürlü formu göster. Rapordaki ifadeleri elindeki delillerle eşleştir.";
            case "deduction-complete": return "Defteri aç. Çıkarım Panosu sekmesinde beş kanıtı üç soruya bağla.";
            case "card-repaired": return "İlk notu aldığın bakım tezgâhına dön. Kırık kartın üç devresini lehimle.";
            case "chapter-one-complete": return "Onarılmış kartı çantadan seç. Arşiv veya laboratuvar kapısındaki okuyucuya ya da üst kat merdivenine tıkla.";
            case "upper-floor-reached": return "Üretim holündeki merdiven kapısına tıkla ve üst kata çık.";
            default: return task.Guidance;
        }
    }

    private void SelectNextObjective(int direction)
    {
        if (activeObjectives.Count == 0) return;
        var current = CurrentHudObjective();
        int index = activeObjectives.IndexOf(current);
        objectiveHudId = activeObjectives[(index + direction + activeObjectives.Count) % activeObjectives.Count].EvidenceId;
    }

    private void DrawObjectiveHud()
    {
        var task = CurrentHudObjective();
        if (task == null) return;
        EnsureObjectiveStyles();
        Rect rect = ObjectiveHudRect();
        InvestigationHudSkin.Panel(rect);
        PaperRect(new Rect(rect.x + 6, rect.y + 12, 3, 40), InvestigationHudSkin.Accent);
        int index = activeObjectives.IndexOf(task);
        IndustrialUiArt.Label(new Rect(rect.x + 15, rect.y + 8, rect.width - 78, 18), "GÜNCEL HEDEF  ·  " + (index + 1) + "/" + activeObjectives.Count, objectiveMeta);
        IndustrialUiArt.Label(new Rect(rect.x + 15, rect.y + 30, rect.width - 28, 39), task.Title, objectiveTitle);
        IndustrialUiArt.Label(new Rect(rect.x + 15, rect.y + 73, rect.width - 28, rect.height - 98f), ObjectiveAction(task), objectiveGuide);
        Rect go = new Rect(rect.x + 12, rect.yMax - 26, 142, 21);
        bool hasMarker = blueprintGoals.TryGetValue(task.EvidenceId, out InvestigationSpot spot) && spot != null;
        InvestigationHudSkin.Slot(go, false, go.Contains(Event.current.mousePosition));
        IndustrialUiArt.Label(go, hasMarker ? "HARİTADA GÖSTER" : "DEFTERİ AÇ", objectiveControl);
        if (GUI.Button(go, GUIContent.none, GUIStyle.none))
        {
            player.Stop(); openSpot = null;
            if (hasMarker)
            {
                notebookOpen = false; mapOpen = true;
                Vector3 goal = spot.approach != null ? spot.approach.position : spot.transform.position;
                mapFloor = Mathf.Clamp(Mathf.RoundToInt(goal.y / FloorHeight), -1, 1);
            }
            else
            {
                mapOpen = false;
                if (!notebookOpen) ToggleNotebook();
                notebookSection = task.EvidenceId == "deduction-complete" ? NotebookSection.Deduction : NotebookSection.Tasks;
            }
        }
        if (activeObjectives.Count > 1)
        {
            Rect previous = new Rect(rect.xMax - 67, rect.yMax - 26, 26, 21);
            Rect next = new Rect(rect.xMax - 35, previous.y, 26, 21);
            InvestigationHudSkin.Slot(previous, false, previous.Contains(Event.current.mousePosition));
            InvestigationHudSkin.Slot(next, false, next.Contains(Event.current.mousePosition));
            IndustrialUiArt.Label(previous, "←", objectiveControl);
            IndustrialUiArt.Label(next, "→", objectiveControl);
            if (GUI.Button(previous, GUIContent.none, GUIStyle.none)) SelectNextObjective(-1);
            if (GUI.Button(next, GUIContent.none, GUIStyle.none)) SelectNextObjective(1);
        }
    }

    private void DrawWorldUseHint(InvestigationSpot spot, Vector2 pointer, string held)
    {
        EnsureObjectiveStyles();
        string hint;
        var use = spot.GetComponent<InvestigationItemUse>();
        var pickup = spot.GetComponent<InvestigationPickup>();
        var puzzle = spot.GetComponent<InvestigationPuzzlePanel>();
        if (use != null && !use.Used && !string.IsNullOrEmpty(use.requiredItem))
            hint = held == use.requiredItem ? "Sol tık · " + held + " kullan" : "Çantadan seç: " + use.requiredItem;
        else if (!string.IsNullOrEmpty(held)) hint = held + " ile kullan";
        else if (pickup != null && !pickup.Taken) hint = "Sol tık · İncele ve al";
        else if (spot.kind == InvestigationSpot.SpotKind.Witness) hint = "Sol tık · Konuş";
        else if (puzzle != null && !puzzle.Solved)
        {
            hint = "Sol tık · Bulmacayı aç";
            if (!string.IsNullOrEmpty(puzzle.requiredEvidence) && !HasEvidence(puzzle.requiredEvidence))
            {
                hint = "Önce ilgili görevi tamamla";
                foreach (var task in InvestigationChapterOneObjectives.All)
                    if (task.EvidenceId == puzzle.requiredEvidence) { hint = "Önce: " + task.Title; break; }
            }
        }
        else if (spot.kind == InvestigationSpot.SpotKind.Stairs) hint = "Sol tık · Geç";
        else hint = "Sol tık · İncele";
        float longest = Mathf.Max(objectiveTitle.CalcSize(new GUIContent(spot.title)).x, objectiveGuide.CalcSize(new GUIContent(hint)).x);
        float width = Mathf.Min(360f, Screen.width - 16f, Mathf.Max(185f, longest + 24f));
        float titleHeight = Mathf.Clamp(objectiveTitle.CalcHeight(new GUIContent(spot.title), width - 20), 23f, 42f);
        float hintHeight = Mathf.Max(22f, objectiveGuide.CalcHeight(new GUIContent(hint), width - 20));
        float height = titleHeight + hintHeight + 5f;
        Rect rect = new Rect(Mathf.Clamp(pointer.x + 18, 8, Screen.width - width - 8),
            Mathf.Clamp(Screen.height - pointer.y + 15, 8, Screen.height - height - 8), width, height);
        InvestigationHudSkin.Panel(rect);
        IndustrialUiArt.Label(new Rect(rect.x + 10, rect.y + 3, rect.width - 20, titleHeight), spot.title, objectiveTitle);
        IndustrialUiArt.Label(new Rect(rect.x + 10, rect.y + titleHeight + 5, rect.width - 20, hintHeight), hint, objectiveGuide);
    }
}
