// OzelKitapSaticisi.cs — Ozel kitap (+5 samimiyet) ve Joker kitap (+3 samimiyet) satan seyyar satici
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using System;
using System.Collections.Generic;

[Serializable]
public class SaticiKitapTeklifi
{
    public string kitapAdi = "Ozel Kitap";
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

    public IReadOnlyList<SaticiKitapTeklifi> Katalog { get { return katalog; } }
    public event Action OnStokDegisti;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        StoklariYenile();
    }

    private void Start()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnDayChanged += _ => StoklariYenile();
    }

    public void StoklariYenile()
    {
        for (int i = 0; i < katalog.Count; i++)
            if (katalog[i] != null) katalog[i].kalanStok = Mathf.Max(0, katalog[i].gunlukStok);
        if (OnStokDegisti != null) OnStokDegisti();
    }

    /// <summary>UI butonundan cagrilir. Kitabi satin alir ve ilgili NPC'ye samimiyet kazandirir (veya stoga isler).</summary>
    public bool TrySatinAl(int index)
    {
        if (index < 0 || index >= katalog.Count) return false;
        SaticiKitapTeklifi teklif = katalog[index];
        if (teklif == null || teklif.kalanStok <= 0)
        {
            if (ToastNotification.Instance != null) ToastNotification.Instance.Show("Bu kitap bugun tukendi.", 2.5f);
            return false;
        }

        if (EconomyManager.Instance != null && !EconomyManager.Instance.TrySpendGold(teklif.fiyat))
        {
            if (ToastNotification.Instance != null) ToastNotification.Instance.Show("Yeterli Egca yok (" + teklif.fiyat + " gerekli).", 2.5f);
            return false;
        }

        teklif.kalanStok--;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayPurchase();

        if (ToastNotification.Instance != null)
            ToastNotification.Instance.Show(teklif.kitapAdi + " satin alindi!", 3f);

        if (OnStokDegisti != null) OnStokDegisti();
        return true;
    }
}
