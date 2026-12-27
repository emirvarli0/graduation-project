using UnityEngine;

public sealed partial class FactoryInvestigationLevel
{
    private static readonly string[] DeductionCardTitles = { "Vardiya çıktısı", "Sayaç logu", "Siyah eldiven", "Orhan'ın cep defteri", "Gerçek muayene notu" };
    private static readonly string[] DeductionCardNotes = { "22:12 — elektrik kesintisi.", "Bant 3, 22:11'de durdu.", "Tuzlu siyah kalıntı; üst düzey üniforma.", "500 kasa üretildi, 120 kasa şehre çıktı.", "Yanık izi yok; ensede sert darbe." };
    private static readonly string[] DeductionQuestions = { "Orhan nasıl öldü?", "Katilin bıraktığı iz ne?", "Orhan neden susturuldu?" };
    private static readonly string[] DeductionPrompts =
    {
        "Saatleri, bant kaydını ve gerçek muayene bulgusunu karşılaştır.",
        "Duşlarda izini silen kişinin bıraktığı fiziksel delili ara.",
        "Orhan'ın bulduğu kayıp sevkiyat kaydını hatırla."
    };
    private static readonly string[] DeductionConclusions =
    {
        "Orhan, bant durdurulduktan sonra elektrik kesintisi sırasında darbeyle öldürüldü.",
        "Üst yönetim veya güvenlik erişimli biri duşta siyah bir kalıntıyı temizledi.",
        "Orhan 380 kasanın Bölüm 0 – Merkez'e aktarıldığını keşfettiği için hedef alındı."
    };
    private static readonly int[] DeductionAnswer = { 0, 0, 1, 2, 0 };
    private static readonly int[] DeductionRequired = { 3, 1, 1 };
    private readonly int[] deductionLinks = { -1, -1, -1, -1, -1 };
    private readonly float[] noteLift = new float[5], linkTimes = new float[5];
    private static readonly float[] NoteTilt = { -2.1f, 1.7f, 1.4f, -1.8f, -.9f };
    private static readonly Color[] NoteTints = { new Color(1f,.97f,.73f), new Color(.93f,.99f,.85f), new Color(1f,.88f,.73f), new Color(1f,.96f,.79f), new Color(.89f,.97f,.87f) };
    private int pinnedEvidence = -1, deductionQuestion;
    private string deductionFeedback = "";
    private bool deductionFeedbackGood;
    private static readonly Color DeductionInk = new Color32(37, 49, 49, 255);
    private static readonly Color DeductionRed = new Color32(155, 49, 42, 255);
    private static readonly Color DeductionGreen = new Color32(62, 109, 79, 255);
    private static readonly Color DeductionGold = new Color32(183, 122, 47, 255);

    private int CountLinked(int question)
    {
        int count = 0;
        foreach (int link in deductionLinks) if (link == question) count++;
        return count;
    }

    private int CountAllLinks()
    {
        int count = 0;
        for (int i = 0; i < deductionLinks.Length; i++) if (deductionLinks[i] == DeductionAnswer[i]) count++;
        return count;
    }

    private void ConnectEvidence()
    {
        if (pinnedEvidence < 0)
        {
            deductionFeedback = "Önce sol sayfadaki kanıtlardan birini seç.";
            deductionFeedbackGood = false;
            return;
        }
        if (DeductionAnswer[pinnedEvidence] != deductionQuestion)
        {
            deductionFeedback = "Bu kanıt başka bir soruyu açıklıyor. İpucunu tekrar oku.";
            deductionFeedbackGood = false;
            return;
        }
        deductionLinks[pinnedEvidence] = deductionQuestion;
        linkTimes[pinnedEvidence] = Time.unscaledTime;
        pinnedEvidence = -1;
        deductionFeedbackGood = true;
        deductionFeedback = CountLinked(deductionQuestion) == DeductionRequired[deductionQuestion]
            ? "Bu soru çözüldü. Sonraki soruya geçebilirsin." : "Kanıt doğru bağlandı. Kalan boş yuvayı doldur.";
        PlayNotebookPaper();
    }

    private void NextDeductionQuestion()
    {
        for (int i = 1; i <= DeductionRequired.Length; i++)
        {
            int next = (deductionQuestion + i) % DeductionRequired.Length;
            if (CountLinked(next) < DeductionRequired[next])
            {
                deductionQuestion = next;
                deductionFeedback = "";
                return;
            }
        }
    }

    private void DrawDeductionPages(Rect paper, float binding)
    {
        bool solved = HasEvidence("deduction-complete");
        if (solved) for (int i = 0; i < deductionLinks.Length; i++) deductionLinks[i] = DeductionAnswer[i];
        Rect left = new Rect(paper.x + 14,paper.y + 10,binding-paper.x-40,paper.height-20);
        Rect right = new Rect(binding+27,paper.y+10,paper.xMax-binding-41,paper.height-20);
        float fontScale = Mathf.Clamp(paper.width/980f,.75f,1f);
        GUIStyle Hand(int size,Color color,TextAnchor anchor=TextAnchor.UpperLeft)
        {
            return IndustrialUiArt.StableText(new GUIStyle(GUI.skin.label) { font=IndustrialUiArt.Handwritten,
                fontSize=Mathf.Max(13,Mathf.RoundToInt(size*fontScale)),wordWrap=true,alignment=anchor,
                padding=new RectOffset(0,0,0,0),normal={textColor=color} });
        }
        var heading=Hand(28,DeductionInk);
        var writing=Hand(19,DeductionInk);
        var caption=Hand(17,new Color32(102,84,62,255));
        var redWriting=Hand(18,DeductionRed);
        var greenWriting=Hand(17,DeductionGreen);
        var noteName=Hand(20,DeductionInk);
        var noteBody=Hand(19,new Color32(55,52,42,255));
        int total=CountAllLinks();

        // Handwritten page headings sit directly on the notebook grid.
        IndustrialUiArt.Label(new Rect(left.x+3,left.y,left.width-72,34),"Topladığım deliller",heading);
        IndustrialUiArt.Label(new Rect(left.xMax-82,left.y+7,82,25),total+" / 5 bağlı",greenWriting);
        PencilUnderline(new Vector2(left.x+4,left.y+34),new Vector2(left.x+Mathf.Min(205,left.width*.55f),left.y+34),DeductionRed,1.7f);
        IndustrialUiArt.Label(new Rect(left.x+4,left.y+40,left.width-8,30),"Bir notu seç, sağdaki sorunun boş yerine bağla.",caption);

        // Five individual slips are arranged in three staggered rows, leaving visible graph paper around them.
        float gap=16f, cardW=(left.width-gap-16f)*.5f;
        float gridTop=left.y+77f, gridBottom=left.yMax-49f;
        float row=Mathf.Max(76f,(gridBottom-gridTop)/3f);
        Rect[] cards=new Rect[5];
        for(int i=0;i<cards.Length;i++)
        {
            float width=i==4?Mathf.Min(left.width-32,cardW*1.38f):cardW;
            float x=i==4?left.center.x-width*.5f:left.x+5+(i%2)*(cardW+gap);
            float y=gridTop+(i/2)*row+(i==1||i==2?5:0);
            Rect rest=new Rect(x,y,width,row-17f);
            float target=pinnedEvidence==i?3.5f:rest.Contains(Event.current.mousePosition)?1.8f:0f;
            if(Event.current.type==EventType.Repaint)noteLift[i]=Mathf.Lerp(noteLift[i],target,1f-Mathf.Exp(-18f*Time.unscaledDeltaTime));
            cards[i]=new Rect(rest.x,rest.y-noteLift[i],rest.width,rest.height);
        }

        // The right margin has three small paper bookmarks, not separate overlay panels.
        float tabWidth=(right.width-18f)/3f;
        string[] shortNames={"Ölüm", "İz", "Neden"};
        for(int i=0;i<3;i++)
        {
            Rect tab=new Rect(right.x+i*(tabWidth+9),right.y+2,tabWidth,33f);
            bool selected=i==deductionQuestion;
            int count=CountLinked(i);
            if(selected) StickyPaper(tab,new Color(1f,.96f,.69f),.75f,false);
            else if(tab.Contains(Event.current.mousePosition)) PaperRect(tab,new Color32(210,185,137,55));
            IndustrialUiArt.Label(new Rect(tab.x+4,tab.y+1,tab.width-8,tab.height-2), (i+1)+". "+shortNames[i]+(count==DeductionRequired[i]?" ✓":""),selected?Hand(21,DeductionRed,TextAnchor.MiddleCenter):Hand(19,DeductionInk,TextAnchor.MiddleCenter));
            if(selected)PencilUnderline(new Vector2(tab.x+9,tab.yMax-3),new Vector2(tab.xMax-9,tab.yMax-3),DeductionRed,1.2f);
            if(GUI.Button(tab,GUIContent.none,GUIStyle.none)){deductionQuestion=i;deductionFeedback="";}
        }
        int linked=CountLinked(deductionQuestion), needed=DeductionRequired[deductionQuestion];
        float questionY=right.y+51f;
        IndustrialUiArt.Label(new Rect(right.x+4,questionY,right.width-8,41),DeductionQuestions[deductionQuestion],Hand(30,DeductionInk));
        float underline=Mathf.Min(right.width-18f,Hand(30,DeductionInk).CalcSize(new GUIContent(DeductionQuestions[deductionQuestion])).x+6f);
        PencilUnderline(new Vector2(right.x+5,questionY+37),new Vector2(right.x+5+underline,questionY+37),DeductionRed,1.9f);
        IndustrialUiArt.Label(new Rect(right.x+5,questionY+46,right.width-10,45),DeductionPrompts[deductionQuestion],writing);
        IndustrialUiArt.Label(new Rect(right.x+5,questionY+92,right.width-10,25),linked+" / "+needed+" delil ilişkilendirildi",linked==needed?greenWriting:caption);

        float slotsTop=questionY+122f;
        float actionY=right.yMax-49f;
        float slotH=Mathf.Clamp((actionY-slotsTop-82f-(needed-1)*9f)/needed,36f,56f);
        Rect[] slots=new Rect[needed];int[] slotCards=new int[needed];
        for(int i=0;i<slotCards.Length;i++)slotCards[i]=-1;
        int slotIndex=0;for(int i=0;i<deductionLinks.Length;i++)if(deductionLinks[i]==deductionQuestion&&slotIndex<slotCards.Length)slotCards[slotIndex++]=i;
        for(int i=0;i<slots.Length;i++)
        {
            Rect r=new Rect(right.x+19+((i%2)*5),slotsTop+i*(slotH+9f),right.width-36,slotH);
            slots[i]=r;
            if(slotCards[i]>=0)
            {
                int card=slotCards[i];
                Vector2 from=EvidencePin(cards[card]),to=SlotPin(r);
                float reveal=linkTimes[card]<=0?1f:Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.unscaledTime-linkTimes[card])/.28f));
                DrawPaperThread(from,to,binding,reveal);
            }
        }

        // Draw the slips over the thread ends, with tape at the top and a pin at the right edge.
        for(int i=0;i<cards.Length;i++)
        {
            Rect card=cards[i];bool selected=pinnedEvidence==i,bound=deductionLinks[i]>=0;
            Matrix4x4 before=GUI.matrix;
            GUIUtility.RotateAroundPivot(NoteTilt[i],card.center);
            StickyPaper(card,selected?new Color(1f,.94f,.64f):NoteTints[i],noteLift[i],true);
            Rect icon=new Rect(card.x+9,card.y+15,32*fontScale,32*fontScale);
            if(i==2)DrawGloveSketch(icon);else IndustrialUiArt.DrawHudIcon(icon,i==0?4:i==1?5:8);
            float tx=icon.xMax+6;
            IndustrialUiArt.Label(new Rect(tx,card.y+12,card.xMax-tx-11,43),DeductionCardTitles[i],noteName);
            IndustrialUiArt.Label(new Rect(card.x+11,card.y+53,card.width-22,Mathf.Max(21,card.height-66)),DeductionCardNotes[i],noteBody);
            if(selected)PencilUnderline(new Vector2(card.x+8,card.yMax-7),new Vector2(card.xMax-12,card.yMax-8),DeductionRed,2);
            if(bound)IndustrialUiArt.Label(new Rect(card.x+9,card.yMax-18,card.width-20,17),""+(deductionLinks[i]+1)+". soruya bağlı ✓",Hand(15,DeductionGreen,TextAnchor.MiddleRight));
            GUI.matrix=before;
            DrawPin(EvidencePin(card),selected?DeductionGold:DeductionRed,bound||selected);
            if(!solved&&GUI.Button(card,GUIContent.none,GUIStyle.none))
            {
                pinnedEvidence=i;
                deductionFeedback=bound?"Bu delil zaten bir soruya bağlı.":DeductionCardTitles[i]+" seçildi. Boş yere tıkla.";
                deductionFeedbackGood=bound;
                PlayNotebookPaper();
            }
        }
        for(int i=0;i<slots.Length;i++)
        {
            Rect r=slots[i];int card=slotCards[i];
            if(card>=0)
            {
                StickyPaper(r,NoteTints[card],0f,false);
                IndustrialUiArt.Label(new Rect(r.x+20,r.y+1,r.width-27,r.height-2),DeductionCardTitles[card]+"  ✓",Hand(20,DeductionInk,TextAnchor.MiddleLeft));
                DrawPin(SlotPin(r),DeductionRed,true);
            }
            else
            {
                DrawPin(SlotPin(r),pinnedEvidence>=0?DeductionGold:new Color32(137,114,84,255),false);
                IndustrialUiArt.Label(new Rect(r.x+20,r.y+3,r.width-26,r.height-10),pinnedEvidence>=0?"Seçili notu buraya iliştir":"Delil için boş yer",Hand(19,new Color32(127,105,75,255),TextAnchor.MiddleLeft));
                for(float x=r.x+18;x<r.xMax-4;x+=10f)IndustrialPuzzleUi.Line(new Vector2(x,r.yMax-5),new Vector2(Mathf.Min(x+6,r.xMax-4),r.yMax-5),1.1f,new Color32(148,115,75,130));
                if(!solved&&GUI.Button(r,GUIContent.none,GUIStyle.none))ConnectEvidence();
            }
        }
        float resultY=slots[slots.Length-1].yMax+13f;
        float resultH=Mathf.Max(0,actionY-resultY-28f);
        if(linked==needed&&resultH>25f)
        {
            // A conclusion is a hand-written note in the margin, not a rectangular UI result card.
            Rect conclusion=new Rect(right.x+12,resultY,right.width-24,Mathf.Min(85f,resultH));
            if(conclusion.height>28f)
            {
                StickyPaper(conclusion,new Color(.97f,1f,.82f),0f,true);
                IndustrialUiArt.Label(new Rect(conclusion.x+10,conclusion.y+9,conclusion.width-20,conclusion.height-13),DeductionConclusions[deductionQuestion],Hand(18,DeductionGreen));
            }
        }
        else if(resultH>25f)
        {
            string guide=pinnedEvidence>=0?"Seçili not: "+DeductionCardTitles[pinnedEvidence]:"Soldan bir delil seç.";
            IndustrialUiArt.Label(new Rect(right.x+5,resultY,right.width-10,Mathf.Min(resultH,35)),guide,redWriting);
        }

        string message=solved?"Cinayet çıkarımı tamamlandı. Kartı atölyede onar.":deductionFeedback;
        if(!string.IsNullOrEmpty(message))IndustrialUiArt.Label(new Rect(right.x+4,actionY-24,right.width-8,28),message,deductionFeedbackGood||solved?greenWriting:redWriting);
        if(!solved)
        {
            Rect erase=new Rect(left.x+5,left.yMax-32,125,28);
            IndustrialUiArt.Label(erase,"Bağları sil",Hand(19,DeductionRed,TextAnchor.MiddleLeft));
            if(erase.Contains(Event.current.mousePosition))PencilUnderline(new Vector2(erase.x,erase.yMax-3),new Vector2(erase.x+75,erase.yMax-3),DeductionRed,1f);
            if(GUI.Button(erase,GUIContent.none,GUIStyle.none))
            {
                for(int i=0;i<deductionLinks.Length;i++){deductionLinks[i]=-1;linkTimes[i]=0;}
                pinnedEvidence=-1;deductionQuestion=0;deductionFeedback="";
            }
            Rect action=new Rect(right.x+5,actionY+6,Mathf.Min(230,right.width-128),33f);
            string actionText=total==5?"Çıkarımı onayla ✓":linked==needed?"Sonraki soru →":"Seçili kanıtı bağla";
            StickyPaper(action,new Color(1f,.93f,.67f),action.Contains(Event.current.mousePosition)?1.5f:.3f,false);
            IndustrialUiArt.Label(new Rect(action.x+5,action.y+1,action.width-10,action.height-2),actionText,Hand(20,DeductionInk,TextAnchor.MiddleCenter));
            if(GUI.Button(action,GUIContent.none,GUIStyle.none))
            {
                if(CountAllLinks()==5)
                {
                    RecordEvidence("deduction-complete","Cinayet çıkarımı tamamlandı","Orhan durdurulmuş bant başında darbeyle öldürüldü. Yönetim erişimli biri duşlarda izleri yıkadı. Orhan, üretimin Bölüm 0'a aktarılmasını keşfettiği için susturuldu.");
                    deductionFeedback="Çıkarım tamamlandı. Erişim kartını onar.";deductionFeedbackGood=true;
                }
                else if(linked==needed)NextDeductionQuestion();else ConnectEvidence();
            }
        }
    }

    private static Vector2 EvidencePin(Rect rect)=>new Vector2(rect.xMax-5,rect.y+rect.height*.42f);
    private static Vector2 SlotPin(Rect rect)=>new Vector2(rect.x+6,rect.center.y);

    private static void StickyPaper(Rect rect,Color tint,float lift,bool tape)
    {
        // Soft contact shadow and a slightly curled lower edge: the note is pasted to the paper page.
        PaperRect(new Rect(rect.x+1,rect.y+2+lift*.25f,rect.width,rect.height),new Color(.26f,.18f,.09f,.10f));
        PaperRect(new Rect(rect.x+2,rect.y+3+lift*.4f,rect.width,rect.height-1),new Color(.24f,.16f,.07f,.09f));
        IndustrialUiArt.Draw(rect,IndustrialUiArt.Surface.Paper,tint);
        PaperRect(new Rect(rect.x+1,rect.y+1,rect.width-2,1.2f),new Color(1f,.96f,.78f,.42f));
        PaperRect(new Rect(rect.x+2,rect.yMax-2,rect.width-4,1.2f),new Color(.37f,.27f,.12f,.14f));
        // A small folded corner is drawn with a triangular pencil crease.
        Vector2 corner=new Vector2(rect.xMax-1,rect.yMax-1);
        for(int i=0;i<8;i++) PaperRect(new Rect(corner.x-i,corner.y-8+i, i+1,1f),new Color(1f,.97f,.81f,.2f));
        if(!tape)return;
        Rect strip=new Rect(rect.center.x-19f,rect.y-4,38f,12f);
        Matrix4x4 matrix=GUI.matrix;
        GUIUtility.RotateAroundPivot(-6f,strip.center);
        PaperRect(new Rect(strip.x+1,strip.y+1,strip.width,strip.height),new Color(.34f,.23f,.10f,.12f));
        PaperRect(strip,new Color32(225,204,156,177));
        PaperRect(new Rect(strip.x+1,strip.y+1,strip.width-2,1f),new Color(1,.98f,.86f,.38f));
        GUI.matrix=matrix;
    }

    private static void PencilUnderline(Vector2 from,Vector2 to,Color color,float width)
    {
        Vector2 middle=Vector2.Lerp(from,to,.48f)+Vector2.up*.8f;
        IndustrialPuzzleUi.Line(from,middle,width,color);IndustrialPuzzleUi.Line(middle,to,width*.8f,color);
    }

    private static void DrawPin(Vector2 p,Color color,bool attached)
    {
        if(attached)
        {
            IndustrialPuzzleUi.Disc(p+new Vector2(1.2f,1.7f),4.8f,new Color(.19f,.12f,.08f,.25f));
            IndustrialPuzzleUi.Disc(p,4.4f,new Color32(92,46,35,255));
            IndustrialPuzzleUi.Disc(p,3.4f,color);
            IndustrialPuzzleUi.Disc(p+new Vector2(-1.15f,-1.4f),1.2f,new Color(1f,.91f,.75f,.73f));
        }
        else
        {
            IndustrialPuzzleUi.Disc(p,3.7f,color);IndustrialPuzzleUi.Disc(p,2.2f,new Color32(236,217,177,255));
        }
    }

    private static void DrawPaperThread(Vector2 start,Vector2 finish,float binding,float reveal)
    {
        Vector2 previous=start;const int segments=20;
        Vector2 c1=new Vector2(binding-12,start.y+12),c2=new Vector2(binding+12,finish.y+10);
        for(int i=1;i<=segments;i++)
        {
            float t=Mathf.Min(i/(float)segments,reveal),u=1-t;
            Vector2 next=u*u*u*start+3*u*u*t*c1+3*u*t*t*c2+t*t*t*finish;
            IndustrialPuzzleUi.Line(previous+new Vector2(.8f,1.4f),next+new Vector2(.8f,1.4f),2.6f,new Color(.19f,.10f,.06f,.19f));
            IndustrialPuzzleUi.Line(previous,next,1.65f,DeductionRed);
            previous=next;if(t>=reveal)break;
        }
    }
    private static void DrawGloveSketch(Rect rect)
    {
        Color glove = new Color32(54,60,57,255);Color edge = new Color32(24,35,34,255);
        Rect palm = new Rect(rect.x+rect.width*.43f, rect.y+rect.height*.37f, rect.width*.37f, rect.height*.44f);
        PaperRect(palm,edge);PaperRect(new Rect(palm.x+2,palm.y+1,palm.width-4,palm.height-2),glove);
        for(int i=0;i<4;i++)
        {
            float x=rect.x+rect.width*(.43f+.085f*i);float h=rect.height*(.30f+((i == 1 || i == 2) ? .07f : 0f));
            PaperRect(new Rect(x, palm.y-h, rect.width*.10f, h+4),edge);
            PaperRect(new Rect(x+1,palm.y-h+1,rect.width*.10f-2,h+2),glove);
        }
        IndustrialPuzzleUi.Line(new Vector2(palm.x+4,palm.center.y),new Vector2(rect.x+rect.width*.24f,palm.center.y-rect.height*.19f),5,edge);
        PaperRect(new Rect(palm.x+1,palm.yMax-3,palm.width-2,rect.height*.14f),new Color32(110,91,66,255));
    }
}
