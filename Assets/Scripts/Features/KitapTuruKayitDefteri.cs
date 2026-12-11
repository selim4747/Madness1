// KitapTuruKayitDefteri.cs — Yerlesik 10 kitap turu + modlarin ekledigi yeni turler
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class KitapTuruTanimi
{
    public string turId = "";
    public string gorunenAd = "";
    public string modSahibi = "";
    public bool yerlesikMi = false;
}

public static class KitapTuruKayitDefteri
{
    private static readonly Dictionary<string, KitapTuruTanimi> turler =
        new Dictionary<string, KitapTuruTanimi>(StringComparer.OrdinalIgnoreCase);
    private static readonly List<KitapTuruTanimi> siraliListe = new List<KitapTuruTanimi>();
    private static bool baslatildi = false;

    public static void Baslat()
    {
        if (baslatildi) return;
        baslatildi = true;

        YerlesikEkle(KitapTuru.Roman, "Roman");
        YerlesikEkle(KitapTuru.Tarih, "Tarih");
        YerlesikEkle(KitapTuru.Felsefe, "Felsefe");
        YerlesikEkle(KitapTuru.Polisiye, "Polisiye");
        YerlesikEkle(KitapTuru.Fantastik, "Fantastik");
        YerlesikEkle(KitapTuru.Bilim, "Bilim");
        YerlesikEkle(KitapTuru.Korku, "Korku");
        YerlesikEkle(KitapTuru.Siir, "Şiir");
        YerlesikEkle(KitapTuru.Biyografi, "Biyografi");
        YerlesikEkle(KitapTuru.CizgiRoman, "Çizgi Roman");
    }

    private static void YerlesikEkle(KitapTuru tur, string ad)
    {
        string id = tur.ToString();
        KitapTuruTanimi t = new KitapTuruTanimi
        {
            turId = id,
            gorunenAd = ad,
            modSahibi = "",
            yerlesikMi = true
        };
        turler[id] = t;
        siraliListe.Add(t);
    }

    /// <summary>Modlar (JSON veya C#) bu metotla yeni kitap turu kaydeder. Enum sirasini bozmaz.</summary>
    public static bool YeniTurKaydet(string turId, string gorunenAd, string modSahibi = "")
    {
        Baslat();
        if (string.IsNullOrWhiteSpace(turId)) return false;
        string temizId = turId.Trim();
        string temizAd = string.IsNullOrWhiteSpace(gorunenAd) ? temizId : gorunenAd.Trim();

        if (turler.TryGetValue(temizId, out KitapTuruTanimi mevcut))
        {
            if (!mevcut.yerlesikMi) mevcut.gorunenAd = temizAd;
            return true;
        }

        KitapTuruTanimi yeni = new KitapTuruTanimi
        {
            turId = temizId,
            gorunenAd = temizAd,
            modSahibi = modSahibi ?? "",
            yerlesikMi = false
        };
        turler[temizId] = yeni;
        siraliListe.Add(yeni);
        return true;
    }

    public static void ModTurleriniTemizle(string modSahibi)
    {
        Baslat();
        if (string.IsNullOrWhiteSpace(modSahibi)) return;

        for (int i = siraliListe.Count - 1; i >= 0; i--)
        {
            KitapTuruTanimi t = siraliListe[i];
            if (!t.yerlesikMi && string.Equals(t.modSahibi, modSahibi, StringComparison.OrdinalIgnoreCase))
            {
                turler.Remove(t.turId);
                siraliListe.RemoveAt(i);
            }
        }
    }

    public static IReadOnlyList<KitapTuruTanimi> TumTurler()
    {
        Baslat();
        return siraliListe;
    }

    public static bool TurVarMi(string turId)
    {
        Baslat();
        return !string.IsNullOrWhiteSpace(turId) && turler.ContainsKey(turId.Trim());
    }

    public static string GorunenAdAl(string turId)
    {
        Baslat();
        if (string.IsNullOrWhiteSpace(turId)) return "Bilinmiyor";
        if (turler.TryGetValue(turId.Trim(), out KitapTuruTanimi t))
            return t.gorunenAd;
        return turId.Trim();
    }

    public static string GorunenAdAl(KitapTuru tur)
    {
        return GorunenAdAl(tur.ToString());
    }

    public static string RastgeleTurIdAl()
    {
        Baslat();
        if (siraliListe.Count == 0) return KitapTuru.Roman.ToString();
        return siraliListe[UnityEngine.Random.Range(0, siraliListe.Count)].turId;
    }
}
