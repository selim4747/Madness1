// OzelKitapSaticisi.cs — Ozel kitap (+5 samimiyet) ve Joker kitap (+3 samimiyet) satan seyyar satici
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using Madness.Mods;
using System;
using System.Collections.Generic;

[Serializable]
public class SaticiKitapTeklifi
{
    public string kitapAdi = "Özel Kitap";
    public bool ozelKitapMi = true; // true = Ozel (+5), false = Joker (+3)
    public string hedefNpcIsmi = ""; // Sadece Ozel kitap ise dolu
    public int fiyat = 250;
    public int gunlukStok = 1;
    [NonSerialized] public int kalanStok;
}

public class OzelKitapSaticisi : MonoBehaviour
{
    public static OzelKitapSaticisi Instance { get; private set; }

    [Header("Satici Katalogu")]
    [SerializeField] private List<SaticiKitapTeklifi> katalog = new List<SaticiKitapTeklifi>();

    private readonly List<SaticiKitapTeklifi> aktifKatalog = new List<SaticiKitapTeklifi>();

    public IReadOnlyList<SaticiKitapTeklifi> Katalog { get { return aktifKatalog; } }
    public int JokerKitapStogu { get; private set; }
    public event Action OnStokDegisti;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        KataloguOlusturVeYenile();
    }

    private void Start()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnDayChanged += HandleYeniGun;

        if (ModRuntime.Instance != null)
        {
            ModRuntime.Instance.OnModsChanged += KataloguOlusturVeYenile;
            KataloguOlusturVeYenile();
        }
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnDayChanged -= HandleYeniGun;

        if (ModRuntime.Instance != null)
            ModRuntime.Instance.OnModsChanged -= KataloguOlusturVeYenile;
    }

    private void HandleYeniGun(int gun)
    {
        StoklariYenile();
    }

    public void KataloguOlusturVeYenile()
    {
        aktifKatalog.Clear();

        if (katalog != null)
        {
            for (int i = 0; i < katalog.Count; i++)
                if (katalog[i] != null) aktifKatalog.Add(katalog[i]);
        }

        // JSON / MadModder ile eklenen kitaplari canli olarak saticiya dahil et
        IReadOnlyList<ModExpandedBookDto> modKitaplar = ModExpandedLoader.LoadedBooks;
        if (modKitaplar != null)
        {
            for (int i = 0; i < modKitaplar.Count; i++)
            {
                ModExpandedBookDto b = modKitaplar[i];
                if (b == null || string.IsNullOrWhiteSpace(b.kitapAdi)) continue;

                aktifKatalog.Add(new SaticiKitapTeklifi
                {
                    kitapAdi = b.kitapAdi.Trim(),
                    ozelKitapMi = b.ozelKitapMi,
                    hedefNpcIsmi = b.hedefNpcIsmi ?? "",
                    fiyat = Mathf.Max(1, b.fiyat),
                    gunlukStok = Mathf.Max(1, b.gunlukStok)
                });
            }
        }

        StoklariYenile();
    }

    public void StoklariYenile()
    {
        for (int i = 0; i < aktifKatalog.Count; i++)
            if (aktifKatalog[i] != null) aktifKatalog[i].kalanStok = Mathf.Max(0, aktifKatalog[i].gunlukStok);
        if (OnStokDegisti != null) OnStokDegisti();
    }

    /// <summary>UI butonundan cagrilir. Kitabi satin alir ve ilgili NPC'ye samimiyet kazandirir (veya Joker stoguna isler).</summary>
    public bool TrySatinAl(int index)
    {
        if (index < 0 || index >= aktifKatalog.Count) return false;
        SaticiKitapTeklifi teklif = aktifKatalog[index];
        if (teklif == null || teklif.kalanStok <= 0)
        {
            if (ToastNotification.Instance != null) ToastNotification.Instance.Show("Bu kitap bugün tükendi.", 2.5f);
            return false;
        }

        if (EconomyManager.Instance != null && !EconomyManager.Instance.TrySpendGold(teklif.fiyat))
        {
            if (ToastNotification.Instance != null) ToastNotification.Instance.Show("Yeterli Egça yok (" + teklif.fiyat + " gerekli).", 2.5f);
            return false;
        }

        teklif.kalanStok--;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayPurchase();

        string mesaj = teklif.kitapAdi + " satın alındı!";

        if (teklif.ozelKitapMi)
        {
            if (!string.IsNullOrWhiteSpace(teklif.hedefNpcIsmi) && SamimiyetVeBilgiYoneticisi.Instance != null)
            {
                SamimiyetVeBilgiYoneticisi.Instance.OzelKitapVerildi(teklif.hedefNpcIsmi);
                mesaj = teklif.kitapAdi + " satın alındı! " + teklif.hedefNpcIsmi + " ile samimiyet arttı.";
            }
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(teklif.hedefNpcIsmi) && SamimiyetVeBilgiYoneticisi.Instance != null)
            {
                SamimiyetVeBilgiYoneticisi.Instance.JokerKitapVerildi(teklif.hedefNpcIsmi);
                mesaj = teklif.kitapAdi + " satın alındı! " + teklif.hedefNpcIsmi + " ile samimiyet arttı.";
            }
            else
            {
                JokerKitapStogu++;
                mesaj = teklif.kitapAdi + " envantere eklendi! (Joker stok: " + JokerKitapStogu + ")";
            }
        }

        if (ToastNotification.Instance != null)
            ToastNotification.Instance.Show(mesaj, 3.5f);

        if (OnStokDegisti != null) OnStokDegisti();
        return true;
    }

    /// <summary>Stoktaki bir Joker kitabi secilen NPC'ye verip samimiyet kazandirir.</summary>
    public bool TryJokerKitapKullan(string npcIsmi)
    {
        if (JokerKitapStogu <= 0 || string.IsNullOrWhiteSpace(npcIsmi)) return false;
        JokerKitapStogu--;
        if (SamimiyetVeBilgiYoneticisi.Instance != null)
            SamimiyetVeBilgiYoneticisi.Instance.JokerKitapVerildi(npcIsmi);
        if (ToastNotification.Instance != null)
            ToastNotification.Instance.Show(npcIsmi + " için Joker kitap kullanıldı!", 3f);
        if (OnStokDegisti != null) OnStokDegisti();
        return true;
    }

    // ── Slot bazli SaveSystem koprusu ──

    public void ApplySave(SaveData data)
    {
        JokerKitapStogu = data != null ? Mathf.Max(0, data.ozelSaticiJokerStogu) : 0;
        if (OnStokDegisti != null) OnStokDegisti();
    }

    public void WriteToSave(SaveData data)
    {
        if (data == null) return;
        data.ozelSaticiJokerStogu = JokerKitapStogu;
    }

    public void Sifirla()
    {
        JokerKitapStogu = 0;
        StoklariYenile();
    }
}
