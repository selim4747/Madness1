// MusteriKitapGecmisiYoneticisi.cs — Musteri bazli alinan kitap takibi + Kasada Baska Kitap Oner mantigi
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using System;
using System.Collections.Generic;

[Serializable]
public class MusteriKitapGecmisiKaydi
{
    public string musteriIsmi = "";
    public List<string> alinanKitapIdleri = new List<string>();
}

public enum OneriSonucuTipi
{
    KabulSevdigi = 0,
    KabulNotr = 1,
    RedZatenAldi = 2,
    RedSevmedi = 3,
    RedIlgilenmedi = 4
}

public class MusteriKitapGecmisiYoneticisi : MonoBehaviour
{
    public static MusteriKitapGecmisiYoneticisi Instance { get; private set; }

    private readonly Dictionary<string, HashSet<string>> alinanlar =
        new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public void KitapAlindiKaydet(string musteriIsmi, string bookId)
    {
        if (string.IsNullOrWhiteSpace(musteriIsmi) || string.IsNullOrWhiteSpace(bookId)) return;
        string mKey = musteriIsmi.Trim();
        if (!alinanlar.TryGetValue(mKey, out HashSet<string> set))
        {
            set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            alinanlar[mKey] = set;
        }
        set.Add(bookId.Trim());
    }

    public bool DahaOnceAldiMi(string musteriIsmi, string bookId)
    {
        if (string.IsNullOrWhiteSpace(musteriIsmi) || string.IsNullOrWhiteSpace(bookId)) return false;
        return alinanlar.TryGetValue(musteriIsmi.Trim(), out HashSet<string> set) && set.Contains(bookId.Trim());
    }

    /// <summary>
    /// Musterinin raf secerken kullanabilecegi filtre: sevdigi kitaplardan HENUZ ALMADIGI en az bir tane varsa
    /// sadece almadiklarini doner; hepsini zaten almissa bos liste doner (boylece kasada 'Baska Kitap Oner' devreye girer).
    /// </summary>
    public List<ShelfController> MusteriIcinUygunRaflariFiltrele(NPCKimligi kimlik, IReadOnlyList<ShelfController> aktifRaflar)
    {
        List<ShelfController> sonuc = new List<ShelfController>();
        if (kimlik == null || aktifRaflar == null) return sonuc;

        for (int i = 0; i < aktifRaflar.Count; i++)
        {
            ShelfController raf = aktifRaflar[i];
            if (raf == null || !raf.gameObject.activeInHierarchy || raf.DevrilmisMi || !raf.HasStock) continue;
            BookData kitap = raf.raftakiKitap;
            if (kitap == null) continue;
            if (!kimlik.KitabiSeverMi(kitap)) continue;
            if (DahaOnceAldiMi(kimlik.musteriIsmi, kitap.bookId)) continue;

            sonuc.Add(raf);
        }
        return sonuc;
    }

    /// <summary>Kasada oyuncunun onerdigi alternatif kitabi musterinin zevki, gecmisi ve samimiyetine gore degerlendirir.</summary>
    public OneriSonucuTipi AlternatifKitapDegerlendir(NPCKimligi kimlik, BookData onerilenKitap, out float fiyatCarpani, out int samimiyetEtkisi)
    {
        fiyatCarpani = 1f;
        samimiyetEtkisi = 0;

        if (kimlik == null || onerilenKitap == null)
            return OneriSonucuTipi.RedIlgilenmedi;

        if (DahaOnceAldiMi(kimlik.musteriIsmi, onerilenKitap.bookId))
            return OneriSonucuTipi.RedZatenAldi;

        if (kimlik.KitabiSevmezMi(onerilenKitap))
        {
            samimiyetEtkisi = -1;
            return OneriSonucuTipi.RedSevmedi;
        }

        if (kimlik.KitabiSeverMi(onerilenKitap))
        {
            fiyatCarpani = 1f;
            samimiyetEtkisi = 2;
            return OneriSonucuTipi.KabulSevdigi;
        }

        // Notr kitap: samimiyet arttikca kabul sansi yukselir (%45 .. %85)
        int samimiyet = SamimiyetVeBilgiYoneticisi.Instance != null
            ? SamimiyetVeBilgiYoneticisi.Instance.SamimiyetAl(kimlik.musteriIsmi)
            : 0;
        float kabulSansi = Mathf.Clamp(0.45f + samimiyet * 0.015f, 0.45f, 0.85f);

        if (UnityEngine.Random.value <= kabulSansi)
        {
            fiyatCarpani = 0.90f;
            samimiyetEtkisi = 1;
            return OneriSonucuTipi.KabulNotr;
        }

        return OneriSonucuTipi.RedIlgilenmedi;
    }

    // ── Slot bazli SaveSystem koprusu ──

    public void Sifirla()
    {
        alinanlar.Clear();
    }

    public void ApplySave(SaveData data)
    {
        alinanlar.Clear();
        if (data == null || data.musteriKitapGecmisleri == null) return;

        for (int i = 0; i < data.musteriKitapGecmisleri.Count; i++)
        {
            MusteriKitapGecmisiKaydi k = data.musteriKitapGecmisleri[i];
            if (k == null || string.IsNullOrWhiteSpace(k.musteriIsmi)) continue;
            HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (k.alinanKitapIdleri != null)
            {
                for (int b = 0; b < k.alinanKitapIdleri.Count; b++)
                    if (!string.IsNullOrWhiteSpace(k.alinanKitapIdleri[b]))
                        set.Add(k.alinanKitapIdleri[b].Trim());
            }
            alinanlar[k.musteriIsmi.Trim()] = set;
        }
    }

    public void WriteToSave(SaveData data)
    {
        if (data == null) return;
        data.musteriKitapGecmisleri = new List<MusteriKitapGecmisiKaydi>();
        foreach (var kv in alinanlar)
        {
            data.musteriKitapGecmisleri.Add(new MusteriKitapGecmisiKaydi
            {
                musteriIsmi = kv.Key,
                alinanKitapIdleri = new List<string>(kv.Value)
            });
        }
    }
}
