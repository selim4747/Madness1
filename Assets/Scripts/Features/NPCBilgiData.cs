// NPCBilgiData.cs — Gunduz 2.0 V2: NPC dosyasi, dinamik samimiyet tavani, 10 sirali olay, 5 genel sohbet ve tek seferlik secimli diyaloglar
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using System;
using System.Collections.Generic;

public enum NPCBilgiAlani
{
    NotEkle = 0,
    Meslek = 1,
    Lakap = 2,
    AileVeAkraba = 3,
    KitapZevki = 4,
    GercekKimlik = 5
}

[Serializable]
public class SamimiyetTavanKurali
{
    [Tooltip("Bu gune ulasildiginda NPC'nin maksimum samimiyet tavani yukselir. Orn: Feil icin 48.")]
    public int tetiklenmeGunu = 48;
    [Tooltip("Yeni maksimum samimiyet puani. Orn: Feil icin 250.")]
    public int yeniMaxSamimiyet = 250;
}

[Serializable]
public class SiraliOlayBlogu
{
    [Tooltip("Benzersiz olay kimligi. Orn: 'afor_olay_01'")]
    public string olayId = "";
    [Tooltip("Bu sirali diyalogun acilmasi icin gereken minimum samimiyet puani (0-25 arasi ilk test surumu).")]
    public int gerekenSamimiyet = 0;

    [TextArea(2, 4)]
    [Tooltip("Sirasiyla gosterilecek diyalog satirlari (3 veya daha fazla satir tek konusma hakki sayilir).")]
    public List<string> satirlar = new List<string>();

    [Header("PC Dosyasina Islenecek Bilgi")]
    public NPCBilgiAlani acilanAlan = NPCBilgiAlani.NotEkle;
    [TextArea(1, 3)]
    [Tooltip("Olay bitince PC'deki musteri dosyasina eklenecek bilgi/ipucu metni.")]
    public string pcBilgiNotu = "";
}

[Serializable]
public class SecimliDiyalogSecenegi
{
    public string secenekMetni = "";
    [TextArea(2, 3)]
    public string tepkiMetni = "";
    [Tooltip("Secime gore samimiyet degisimi (+ veya -).")]
    public int samimiyetDegisimi = 0;
    [Tooltip("Opsiyonel: Bu secim yapilinca PC dosyasina dusecek ozel not.")]
    public string pcNotu = "";
}

[Serializable]
public class SecimliOlayBlogu
{
    [Tooltip("Benzersiz kimlik — oyun boyunca yalnizca 1 kez tetiklenir. Orn: 'afor_ne_giyeyim'")]
    public string olayId = "";
    [Tooltip("Bu tek seferlik secimli diyalogun acilmasi icin gereken samimiyet puani.")]
    public int gerekenSamimiyet = 10;
    [TextArea(2, 4)]
    public string soruMetni = "";
    public List<SecimliDiyalogSecenegi> secenekler = new List<SecimliDiyalogSecenegi>();
}

[CreateAssetMenu(fileName = "YeniNPCBilgi", menuName = "Delilik/NPC Bilgi Dosyasi (V2)")]
public class NPCBilgiData : ScriptableObject
{
    [Header("Kimlik")]
    [Tooltip("NPCKimligi.musteriIsmi ile birebir ayni olmali.")]
    public string npcIsmi = "";
    public string gorunenAd = "";
    public Sprite portre;

    [Header("PC Dosyasi — Kilitli Bilgiler")]
    public string lakap = "";
    public string meslek = "";
    public string aileAdi = "";
    public List<string> akrabalar = new List<string>();
    public string kitapZevki = "";
    [TextArea(2, 4)]
    [Tooltip("Yeterli ipucu/olay acilinca PC'de ortaya cikacak gizli gercek kimlik.")]
    public string gercekKimlik = "";

    [Header("Dinamik Samimiyet Tavani")]
    [Tooltip("Baslangic maksimum samimiyet puani (Orn: siradan 25, Saek 40, Feil 60, ana karakter 100).")]
    public int baslangicMaxSamimiyet = 25;
    public List<SamimiyetTavanKurali> tavanGenislemeKurallari = new List<SamimiyetTavanKurali>();

    [Header("1) Sirali Olay Diyaloglari (Ilk test icin 10 adet)")]
    public List<SiraliOlayBlogu> siraliOlaylar = new List<SiraliOlayBlogu>();

    [Header("2) Genel Sohbetler (Ilk test icin 5 adet)")]
    [TextArea(2, 3)]
    public List<string> genelSohbetler = new List<string>();

    [Header("3) Gunluk Limit Dolunca Sikilma Cumlesi")]
    [TextArea(1, 3)]
    public string sikilmaCumlesi = "Bugunluk bu kadar sohbet yeter, biraz kitaplara bakayim.";

    [Header("4) Tek Seferlik Secimli Diyaloglar (Orn: Afor ne giyeyim?)")]
    public List<SecimliOlayBlogu> tekSeferlikSecimliOlaylar = new List<SecimliOlayBlogu>();

    /// <summary>Verilen gune gore bu NPC'nin ulasabilecegi guncel maksimum samimiyet puanini doner.</summary>
    public int GuncelMaxSamimiyetAl(int aktifGun)
    {
        int max = Mathf.Max(1, baslangicMaxSamimiyet);
        if (tavanGenislemeKurallari == null) return max;

        for (int i = 0; i < tavanGenislemeKurallari.Count; i++)
        {
            SamimiyetTavanKurali k = tavanGenislemeKurallari[i];
            if (k != null && aktifGun >= k.tetiklenmeGunu && k.yeniMaxSamimiyet > max)
                max = k.yeniMaxSamimiyet;
        }
        return max;
    }
}
