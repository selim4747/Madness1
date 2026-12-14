// HeykelSistemi.cs — Raf gibi satin alinip gorunur olan heykel kaideleri ve pasif dukkan bonuslari (SaveSlot uyumlu)
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using Madness.Mods;
using System;
using System.Collections.Generic;

public enum HeykelBonusTipi
{
    SatisFiyatiYuzde = 0,     // Orn: 0.10 = +%10 satis fiyati
    MusteriSabriYuzde = 1,    // Orn: 0.15 = +%15 sabir
    StokIndirimiYuzde = 2,    // Orn: 0.10 = -%10 stok maliyeti
    HirsizYavaslatmaYuzde = 3,// Orn: 0.15 = -%15 hirsiz hizi
    GeceHasarYuzde = 4,       // Orn: 0.10 = +%10 gece hasari
    SamimiyetBonus = 5        // Orn: 1 = +1 ekstra samimiyet
}

[CreateAssetMenu(fileName = "YeniHeykel", menuName = "Delilik/Heykel Verisi")]
public class HeykelVerisi : ScriptableObject
{
    [Header("Kimlik")]
    public string heykelId = "heykel_01";
    public string heykelAdi = "Bilgelik Heykeli";
    [TextArea(2, 4)]
    public string aciklama = "Dükkanın havasını değiştirir ve pasif bonus sağlar.";
    public Sprite gorsel;
    public int fiyat = 600;

    [Header("Pasif Bonus")]
    public HeykelBonusTipi bonusTipi = HeykelBonusTipi.SatisFiyatiYuzde;
    [Tooltip("Yuzdelik bonuslar icin 0.10 = %10. SamimiyetBonus icin tam sayi (1 = +1).")]
    public float bonusDegeri = 0.10f;

    [Tooltip("Envanterdeki karsilik gelen esyaId (bos birakilirsa heykelId kullanilir).")]
    public string envanterEsyaId = "";

    public string EsyaKimligiAl() => string.IsNullOrWhiteSpace(envanterEsyaId) ? heykelId : envanterEsyaId.Trim();
}

[Serializable]
public class HeykelKaideKaydi
{
    public string kaideId = "";
    public bool acikMi = false;
    public string atananHeykelId = "";
}

/// <summary>
/// Sahnede raf gibi yerlestirilir. Baslangicta gizli/kilitli durur; satin alindiginda gorunur olur
/// ve envanterden/magazadan bir Heykel ataninca pasif bonusu devreye girer.
/// </summary>
