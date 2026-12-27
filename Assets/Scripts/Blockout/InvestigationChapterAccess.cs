using UnityEngine;

/// <summary>Chapter transition reader. The repaired physical card releases both chapter-two doors.</summary>
public sealed class InvestigationChapterAccess : MonoBehaviour
{
    public GameObject[] gates;
    public void Read(FactoryInvestigationLevel level,FactoryAdventureSystem inventory)
    {
        var spot=GetComponent<InvestigationSpot>();
        if(!level.HasEvidence("card-repaired")){inventory.ShowObservation(spot,"Arşiv ve laboratuvar geçişi üst kat erişim kartıyla kilitli.");return;}
        foreach(var gate in gates)if(gate!=null)gate.SetActive(false);
        if(level.HasEvidence("chapter-one-complete")){inventory.ShowObservation(spot,"Erişim onaylı. Arşiv ve laboratuvar kapıları açık.");return;}
        level.RecordEvidence("chapter-one-complete","Bölüm 1 tamamlandı — Rutin Kaza","Onarılan kart arşiv ve laboratuvar kapılarını açtı. Ana borudan derin bir uğultu geldi; sanki boru nefes alıyordu. Bölüm 2: Kayıtların Ardındaki Üretim.");
        level.ShowToast("BÖLÜM 1 TAMAMLANDI · Kayıtların Ardındaki Üretim");
        inventory.ShowObservation(spot,"Kart yeşil ışık verdi. Arşiv ve laboratuvar açık.\n\nYerden derin bir uğultu yükseldi. Rıfat bunun bir kaza olduğunu söyledi. Nermin üst katın susturduğunu itiraf etti. Ama hangi makine nefes alır?");
    }
}
