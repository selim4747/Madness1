// KaraKitapBildirimYoneticisi.cs — Kisiye Ozel Kara Kitap: Bildir -> Ertesi gun tam fiyata gelsin -> X gun gorunmesin
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using System;
using System.Collections.Generic;

[Serializable]
public class KaraKitapBildirimKaydi
{
    public string musteriIsmi = "";
    public string bookId = "";
    public int bildirilenGun = 0;
    public int gelisGunu = 0;
    public bool satildiMi = false;
    public int tekrarGorunmeGunu = 0;
}

public class KaraKitapBildirimYoneticisi : MonoBehaviour
{
    public static KaraKitapBildirimYoneticisi Instance { get; private set; }

    private readonly List<KaraKitapBildirimKaydi> kayitlar = new List<KaraKitapBildirimKaydi>();

    public event Action OnBildirimDegisti;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private int AktifGun() => GameManager.Instance != null ? GameManager.Instance.CurrentDay : 1;

    /// <summary>Oyuncu diyalogdan "Kitabi Bildir" secince cagrilir. NPC ertesi gun tam fiyata almaya gelir.</summary>
    public bool KitabiBildir(string musteriIsmi, KaraKitapOzelData kitap)
    {
        if (string.IsNullOrWhiteSpace(musteriIsmi) || kitap == null) return false;
        string temizMusteri = musteriIsmi.Trim();
        string temizKitap = kitap.bookId ?? kitap.kitapAdi;

        for (int i = 0; i < kayitlar.Count; i++)
        {
            if (string.Equals(kayitlar[i].musteriIsmi, temizMusteri, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(kayitlar[i].bookId, temizKitap, StringComparison.OrdinalIgnoreCase))
                return false;
        }

        int gun = AktifGun();
        kayitlar.Add(new KaraKitapBildirimKaydi
        {
            musteriIsmi = temizMusteri,
            bookId = temizKitap,
            bildirilenGun = gun,
            gelisGunu = gun + 1,
            satildiMi = false,
            tekrarGorunmeGunu = 0
        });

        if (ToastNotification.Instance != null)
            ToastNotification.Instance.Show(temizMusteri + " haberi aldı! Yarın kitabı tam fiyatından almaya gelecek.", 4f);

        OnBildirimDegisti?.Invoke();
        return true;
    }

    /// <summary>Kisiye ozel kitap satildiginda cagrilir; NPC X gun boyunca havuzdan gizlenir.</summary>
    public void SatisTamamlandi(KaraKitapOzelData kitap, string musteriIsmi)
    {
        if (kitap == null || string.IsNullOrWhiteSpace(musteriIsmi)) return;
        string temizMusteri = musteriIsmi.Trim();
        string temizKitap = kitap.bookId ?? kitap.kitapAdi;
        int gun = AktifGun();
        int donusGunu = gun + Mathf.Max(1, kitap.gorunmemeSuresiGun);

        KaraKitapBildirimKaydi kayit = null;
        for (int i = 0; i < kayitlar.Count; i++)
        {
            if (string.Equals(kayitlar[i].musteriIsmi, temizMusteri, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(kayitlar[i].bookId, temizKitap, StringComparison.OrdinalIgnoreCase))
            {
                kayit = kayitlar[i];
                break;
            }
        }

        if (kayit == null)
        {
            kayit = new KaraKitapBildirimKaydi { musteriIsmi = temizMusteri, bookId = temizKitap, bildirilenGun = gun, gelisGunu = gun };
            kayitlar.Add(kayit);
        }

        kayit.satildiMi = true;
        kayit.tekrarGorunmeGunu = donusGunu;
        OnBildirimDegisti?.Invoke();
    }

    /// <summary>NPC ozel kitabini okudugu icin X gun boyunca dukkan havuzunda cikmasin mi?</summary>
    public bool SuAnGorunmezMi(string musteriIsmi, int gun)
    {
        if (string.IsNullOrWhiteSpace(musteriIsmi)) return false;
        for (int i = 0; i < kayitlar.Count; i++)
        {
            KaraKitapBildirimKaydi k = kayitlar[i];
            if (k.satildiMi &&
                string.Equals(k.musteriIsmi, musteriIsmi.Trim(), StringComparison.OrdinalIgnoreCase) &&
                gun < k.tekrarGorunmeGunu)
                return true;
        }
        return false;
    }

    /// <summary>Bugun ozel kitabini almaya gelmesi beklenen NPC'lerin listesini doner.</summary>
    public List<string> BugunBeklenenAlicilar(int gun)
    {
        List<string> sonuc = new List<string>();
        for (int i = 0; i < kayitlar.Count; i++)
        {
            KaraKitapBildirimKaydi k = kayitlar[i];
            if (!k.satildiMi && gun >= k.gelisGunu)
                sonuc.Add(k.musteriIsmi);
        }
        return sonuc;
    }

    // ── Slot bazli SaveSystem koprusu ──

    public void Sifirla()
    {
        kayitlar.Clear();
        OnBildirimDegisti?.Invoke();
    }

    public void ApplySave(SaveData data)
    {
        kayitlar.Clear();
        if (data != null && data.karaKitapBildirimleri != null)
            kayitlar.AddRange(data.karaKitapBildirimleri);
        OnBildirimDegisti?.Invoke();
    }

    public void WriteToSave(SaveData data)
    {
        if (data == null) return;
        data.karaKitapBildirimleri = new List<KaraKitapBildirimKaydi>(kayitlar);
    }
}
