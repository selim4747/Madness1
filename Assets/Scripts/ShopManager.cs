// ShopManager.cs — Raf, toptan koli, tur bazli stok ve Afor otomatik raf destegi
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using System;
using System.Collections.Generic;
using UnityEngine;

public class ShopManager : MonoBehaviour
{
    public static ShopManager Instance;

    public int stokYenilemeFiyati = 200;
    public int eklenecekKitapMiktari = 30;
    public int yeniRafFiyati = 500;

    public List<ShelfController> AllShelves
    {
        get
        {
            List<ShelfController> list = new List<ShelfController>();
            if (KasaEtkilesim.Instance != null)
            {
                foreach (var raf in KasaEtkilesim.Instance.tumRaflar)
                {
                    if (raf != null)
                    {
                        var c = raf.GetComponentInChildren<ShelfController>();
                        if (c != null) list.Add(c);
                    }
                }
            }
            return list;
        }
    }

    public List<ShelfController> UnlockedShelves
    {
        get
        {
            List<ShelfController> list = new List<ShelfController>();
            if (KasaEtkilesim.Instance != null)
            {
                foreach (var raf in KasaEtkilesim.Instance.tumRaflar)
                {
                    if (raf != null && raf.activeInHierarchy)
                    {
                        var c = raf.GetComponentInChildren<ShelfController>();
                        if (c != null) list.Add(c);
                    }
                }
            }
            return list;
        }
    }

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public int GuncelYeniRafFiyati
    {
        get
        {
            int ham = yeniRafFiyati;
            if (SatinAlmaEnflasyonYoneticisi.Instance != null)
                ham = SatinAlmaEnflasyonYoneticisi.Instance.UygulaVergi(ham);
            return ham;
        }
    }

    public int GuncelStokYenilemeFiyati
    {
        get
        {
            float fiyat = stokYenilemeFiyati;
            if (GunlukOlayYoneticisi.Instance != null)
                fiyat *= GunlukOlayYoneticisi.Instance.StokMaliyetCarpaniAl();
            if (HeykelYoneticisi.Instance != null)
                fiyat *= HeykelYoneticisi.Instance.StokMaliyetCarpaniAl();
            return Mathf.Max(1, Mathf.RoundToInt(fiyat));
        }
    }

    public void StokKolisSatinAl()
    {
        if (KasaEtkilesim.Instance == null) return;

        int fiyat = GuncelStokYenilemeFiyati;
        if (EconomyManager.Instance != null && EconomyManager.Instance.TrySpendGold(fiyat))
        {
            List<BookData> mevcutKitaplar = new List<BookData>(KasaEtkilesim.Instance.kitapStoklari.Keys);

            if (mevcutKitaplar.Count > 0)
            {
                for (int i = 0; i < eklenecekKitapMiktari; i++)
                {
                    BookData rastgeleKitap = mevcutKitaplar[UnityEngine.Random.Range(0, mevcutKitaplar.Count)];
                    KasaEtkilesim.Instance.kitapStoklari[rastgeleKitap] += 1;
                }
            }
        }
    }

    public bool TurIcinAcikRafVarMi(string turId)
    {
        if (string.IsNullOrWhiteSpace(turId)) return false;
        List<ShelfController> aciklar = UnlockedShelves;
        for (int i = 0; i < aciklar.Count; i++)
        {
            if (aciklar[i] != null && aciklar[i].raftakiKitap != null &&
                string.Equals(aciklar[i].raftakiKitap.AktifTurId(), turId.Trim(), StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    /// <summary>Sadece belirtilen turdeki (yerlesik veya mod turu) acik raflara stok ekler.</summary>
    public int TurBazliStokEkle(string turId, int adet)
    {
        if (KasaEtkilesim.Instance == null || string.IsNullOrWhiteSpace(turId) || adet <= 0) return 0;

        List<BookData> uygunKitaplar = new List<BookData>();
        List<ShelfController> aciklar = UnlockedShelves;
        for (int i = 0; i < aciklar.Count; i++)
        {
            ShelfController r = aciklar[i];
            if (r != null && r.raftakiKitap != null &&
                string.Equals(r.raftakiKitap.AktifTurId(), turId.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                if (!uygunKitaplar.Contains(r.raftakiKitap)) uygunKitaplar.Add(r.raftakiKitap);
            }
        }

        if (uygunKitaplar.Count == 0) return 0;

        for (int i = 0; i < adet; i++)
        {
            BookData secilen = uygunKitaplar[UnityEngine.Random.Range(0, uygunKitaplar.Count)];
            if (!KasaEtkilesim.Instance.kitapStoklari.ContainsKey(secilen))
                KasaEtkilesim.Instance.kitapStoklari[secilen] = 0;
            KasaEtkilesim.Instance.kitapStoklari[secilen] += 1;
        }

        return adet;
    }

    /// <summary>En az stogu olan acik rafa belirtilen adet ekler (Afor Kademe 2 yardimi icin).</summary>
    public void OtomatikBosRafDoldur(int adet = 1)
    {
        if (KasaEtkilesim.Instance == null || adet <= 0) return;
        List<ShelfController> aciklar = UnlockedShelves;
        ShelfController enAzRaf = null;
        int enAzStok = int.MaxValue;

        for (int i = 0; i < aciklar.Count; i++)
        {
            ShelfController r = aciklar[i];
            if (r == null || r.raftakiKitap == null || r.DevrilmisMi) continue;
            if (r.CurrentStock < ShelfController.MaxStock && r.CurrentStock < enAzStok)
            {
                enAzStok = r.CurrentStock;
                enAzRaf = r;
            }
        }

        if (enAzRaf != null)
        {
            BookData kitap = enAzRaf.raftakiKitap;
            if (!KasaEtkilesim.Instance.kitapStoklari.ContainsKey(kitap))
                KasaEtkilesim.Instance.kitapStoklari[kitap] = 0;
            KasaEtkilesim.Instance.kitapStoklari[kitap] = Mathf.Min(ShelfController.MaxStock, KasaEtkilesim.Instance.kitapStoklari[kitap] + adet);
        }
    }

    public void YeniRafSatinAl()
    {
        if (KasaEtkilesim.Instance == null) return;

        foreach (var rafObj in KasaEtkilesim.Instance.tumRaflar)
        {
            if (rafObj != null && !rafObj.activeInHierarchy)
            {
                int fiyat = GuncelYeniRafFiyati;
                if (EconomyManager.Instance != null && EconomyManager.Instance.TrySpendGold(fiyat))
                {
                    rafObj.SetActive(true);

                    if (SatinAlmaEnflasyonYoneticisi.Instance != null)
                        SatinAlmaEnflasyonYoneticisi.Instance.SatinAlmaKaydet();

                    ShelfController c = rafObj.GetComponentInChildren<ShelfController>();
                    if (c != null && KasaEtkilesim.Instance.oyundakiTumKitaplar.Count > 0)
                    {
                        List<BookData> kullanilmamisKitaplar = new List<BookData>();
                        foreach (var kitap in KasaEtkilesim.Instance.oyundakiTumKitaplar)
                        {
                            if (!KasaEtkilesim.Instance.kesfedilenKitaplar.Contains(kitap))
                                kullanilmamisKitaplar.Add(kitap);
                        }

                        BookData secilenKitap = kullanilmamisKitaplar.Count > 0
                            ? kullanilmamisKitaplar[UnityEngine.Random.Range(0, kullanilmamisKitaplar.Count)]
                            : KasaEtkilesim.Instance.oyundakiTumKitaplar[UnityEngine.Random.Range(0, KasaEtkilesim.Instance.oyundakiTumKitaplar.Count)];

                        c.KitapAta(secilenKitap);

                        if (!KasaEtkilesim.Instance.kitapStoklari.ContainsKey(secilenKitap))
                            KasaEtkilesim.Instance.kitapStoklari[secilenKitap] = 0;

                        KasaEtkilesim.Instance.kitapStoklari[secilenKitap] += 15;

                        if (!KasaEtkilesim.Instance.kesfedilenKitaplar.Contains(secilenKitap))
                            KasaEtkilesim.Instance.kesfedilenKitaplar.Add(secilenKitap);
                    }
                }
                break;
            }
        }
    }

    public int GetTotalStock()
    {
        if (KasaEtkilesim.Instance == null) return 0;
        int toplam = 0;
        foreach (var stok in KasaEtkilesim.Instance.kitapStoklari.Values) toplam += stok;
        return toplam;
    }

    public void DistributeRandomCopies(int amount = 1)
    {
        if (KasaEtkilesim.Instance == null || amount <= 0) return;
        List<BookData> mevcutKitaplar = new List<BookData>(KasaEtkilesim.Instance.kitapStoklari.Keys);
        if (mevcutKitaplar.Count == 0) return;

        for (int i = 0; i < amount; i++)
        {
            BookData rastgele = mevcutKitaplar[UnityEngine.Random.Range(0, mevcutKitaplar.Count)];
            KasaEtkilesim.Instance.kitapStoklari[rastgele] += 1;
        }
    }

    public ShelfController FindRandomStockedShelf()
    {
        List<ShelfController> list = UnlockedShelves;
        if (list.Count > 0) return list[UnityEngine.Random.Range(0, list.Count)];
        return null;
    }

    public void ApplySave(SaveData data) { }
    public void WriteToSave(SaveData currentData) { }
}
