// NPCBilgiData.cs — Gunduz 2.0 V2.2: Paylasilan NPC Bilgi veri tipleri (Artik dogrudan CustomerData -> NPCKimligi icinde kullanilir)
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
    GercekKimlik = 5,
    Isim = 6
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
    [Tooltip("BOS birakirsan bu konusan NPC'nin dosyasi acilir. BASKA bir NPC'nin musteriIsmi'ni yazarsan o kisi hic gelmeden onun PC dosyasi acilir!")]
    public string hedefNpcIsmi = "";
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
    [Tooltip("Opsiyonel: Baska bir NPC hakkinda bilgi acacaksa o kisinin musteriIsmi (bos = bu NPC).")]
    public string hedefNpcIsmi = "";
    public NPCBilgiAlani acilanAlan = NPCBilgiAlani.NotEkle;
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
