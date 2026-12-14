// EnvanterSistemi.cs — 6x4 = 24 slotlu, maks 25 stack'li envanter sistemi (SaveSlot uyumlu)
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using Madness.Mods;
using System;
using System.Collections.Generic;

public enum EnvanterEsyaKategorisi
{
    Genel = 0,
    Heykel = 1,
    Tuketilebilir = 2,
    OzelKitap = 3,
    Materyal = 4
}

[CreateAssetMenu(fileName = "YeniEsya", menuName = "Delilik/Envanter Esyasi")]
public class EnvanterEsyaData : ScriptableObject
{
    [Header("Kimlik")]
    public string esyaId = "esya_001";
    public string esyaAdi = "İsimsiz Eşya";
    [TextArea(2, 4)]
    public string aciklama = "";
    public Sprite ikon;

    [Header("Kural")]
    public EnvanterEsyaKategorisi kategori = EnvanterEsyaKategorisi.Genel;
    [Range(1, EnvanterYoneticisi.MaksStack)]
    public int maksStack = EnvanterYoneticisi.MaksStack;
    public int satisFiyati = 50;

    [Header("Opsiyonel Baglanti")]
    [Tooltip("Eger kategori = Heykel ise ilgili HeykelVerisi.heykelId degeri.")]
    public string bagliHeykelId = "";
}

[Serializable]
public class EnvanterSlotKaydi
{
    public int slotIndex;
    public string esyaId = "";
    public int adet = 0;

    public bool BosMu => string.IsNullOrWhiteSpace(esyaId) || adet <= 0;
}
