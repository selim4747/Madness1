// KaptanGulgekTezgahi.cs — Kaptan Gulgek (Kara Kitap Saticisi): Muzayededen bikmis ama yine de pahali ozel kitap & heykel tezgahi
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using System;
using System.Collections.Generic;

[Serializable]
public class GulgekHeykelTeklifi
{
    public string heykelId = "";
    public int muzayedeTabanFiyati = 900;
    public int gunlukStok = 1;
    [NonSerialized] public int kalanStok;
}

public class KaptanGulgekTezgahi : MonoBehaviour
{
    public static KaptanGulgekTezgahi Instance { get; private set; }

    [Header("Muzayede Fiyati (Biktigi icin biraz indirimli ama yine de pahali)")]
    [Range(0.5f, 1.5f)]
    [SerializeField] private float gulgekIndirimCarpani = 0.85f;

    [Header("Kaptan Gulgek Heykel Havuzu")]
    [SerializeField] private List<GulgekHeykelTeklifi> heykelTeklifleri = new List<GulgekHeykelTeklifi>();

    public IReadOnlyList<GulgekHeykelTeklifi> HeykelTeklifleri => heykelTeklifleri;
    public event Action OnTezgahDegisti;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        StoklariTazele();
    }

    private void Start()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnDayChanged += HandleYeniGun;
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnDayChanged -= HandleYeniGun;
    }

    private void HandleYeniGun(int gun)
    {
        StoklariTazele();
    }

    public bool BugunAcikMi()
    {
        if (BlackBookDealerManager.Instance != null)
            return BlackBookDealerManager.Instance.BugunGoruldu;
        return true;
    }

    public void StoklariTazele()
    {
        for (int i = 0; i < heykelTeklifleri.Count; i++)
            if (heykelTeklifleri[i] != null)
                heykelTeklifleri[i].kalanStok = Mathf.Max(0, heykelTeklifleri[i].gunlukStok);

        OnTezgahDegisti?.Invoke();
    }

    public int HeykelSatisFiyatiAl(GulgekHeykelTeklifi teklif)
    {
        if (teklif == null) return 0;
        int ham = teklif.muzayedeTabanFiyati;
        if (ham <= 0 && HeykelYoneticisi.Instance != null)
        {
            HeykelVerisi v = HeykelYoneticisi.Instance.HeykelVerisiAl(teklif.heykelId);
            if (v != null) ham = v.fiyat;
        }
        int indirimli = Mathf.Max(50, Mathf.RoundToInt(ham * gulgekIndirimCarpani));
        if (SatinAlmaEnflasyonYoneticisi.Instance != null)
            indirimli = SatinAlmaEnflasyonYoneticisi.Instance.UygulaVergi(indirimli);
        return indirimli;
    }

    public bool TryMuzayedeHeykeliAl(int teklifIndex)
    {
        if (!BugunAcikMi())
        {
            if (ToastNotification.Instance != null)
                ToastNotification.Instance.Show("Kaptan Gulgek bugün burada değil.", 2.5f);
            return false;
        }

        if (teklifIndex < 0 || teklifIndex >= heykelTeklifleri.Count) return false;
        GulgekHeykelTeklifi teklif = heykelTeklifleri[teklifIndex];
        if (teklif == null || teklif.kalanStok <= 0)
        {
            if (ToastNotification.Instance != null)
                ToastNotification.Instance.Show("Gulgek: 'Bu heykelden bugün kalmadı.'", 2.5f);
            return false;
        }

        HeykelVerisi veri = HeykelYoneticisi.Instance != null
            ? HeykelYoneticisi.Instance.HeykelVerisiAl(teklif.heykelId)
            : null;
        if (veri == null) return false;

        int fiyat = HeykelSatisFiyatiAl(teklif);
        if (EconomyManager.Instance == null || !EconomyManager.Instance.TrySpendGold(fiyat))
        {
            if (ToastNotification.Instance != null)
                ToastNotification.Instance.Show("Gulgek: 'Müzayede malı bu, " + fiyat + " Egça lazım.'", 3f);
            return false;
        }

        if (EnvanterYoneticisi.Instance != null)
        {
            int sigmayan = EnvanterYoneticisi.Instance.EsyaEkle(veri.EsyaKimligiAl(), 1);
            if (sigmayan > 0)
            {
                EconomyManager.Instance.AddGold(fiyat);
                if (ToastNotification.Instance != null)
                    ToastNotification.Instance.Show("Envanter dolu! Önce yer aç.", 3f);
                return false;
            }
        }

        teklif.kalanStok--;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayPurchase();
        if (SatinAlmaEnflasyonYoneticisi.Instance != null) SatinAlmaEnflasyonYoneticisi.Instance.SatinAlmaKaydet();

        if (ToastNotification.Instance != null)
            ToastNotification.Instance.Show("Gulgek: 'Al götür, gözüm görmesin.' (" + veri.heykelAdi + " envantere eklendi)", 3.5f);

        OnTezgahDegisti?.Invoke();
        return true;
    }
}
