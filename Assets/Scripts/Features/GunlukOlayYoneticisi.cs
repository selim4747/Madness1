// GunlukOlayYoneticisi.cs — Gunduz 2.0: 6 farkli kuralli rastgele gunluk olay sistemi
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using System;
using Madness.Mods;
using Random = UnityEngine.Random;

public enum GunlukOlayTipi
{
    Yok = 0,
    SinavHaftasi = 1,
    BuzFirtinasi = 2,
    SehirdeTrend = 3,
    HirsizCetesiGunu = 4,
    YayinciIndirimi = 5,
    UstKatlardanSesler = 6
}

public class GunlukOlayYoneticisi : MonoBehaviour
{
    public static GunlukOlayYoneticisi Instance { get; private set; }

    [Header("Olasilik")]
    [Range(0f, 1f)] public float olaySansi = 0.40f;

    [Header("Genel Carpanlar (Varsayilanlar)")]
    public float musteriCarpani = 1.3f;
    public float vipCarpani = 1.5f;

    [Header("Olay Bazli Ayarlar")]
    [SerializeField] private float sinavOgrenciHizCarpani = 2.0f;
    [SerializeField] private float buzFirtinasiMusteriCarpani = 0.55f;
    [SerializeField] private float buzFirtinasiVipCarpani = 2.2f;
    [SerializeField] private float trendFiyatCarpani = 2.0f;
    [SerializeField] private float hirsizOdulCarpani = 2.0f;
    [SerializeField] private float yayinciStokIndirimCarpani = 0.65f;
    [SerializeField] private float ustKatGeceOdulCarpani = 2.0f;
    [SerializeField] private float ustKatGeceZorlukCarpani = 1.35f;

    public GunlukOlayTipi AktifOlay { get; private set; } = GunlukOlayTipi.Yok;
    public bool BugunOlayVar { get { return AktifOlay != GunlukOlayTipi.Yok; } }
    public string BugunOlayAdi { get; private set; } = "";
    public string BugunOlayAciklamasi { get; private set; } = "";

    // Sehirde Trend olayi icin secilen kitap turu indeksi (KitapTuru enum'ina karsilik gelir)
    public int TrendKitapTuruIndex { get; private set; } = -1;

    // Dedikodu 2.0 tarafindan bir sonraki gun icin zorla tetiklenen olay varsa burada tutulur
    private GunlukOlayTipi yarinZorunluOlay = GunlukOlayTipi.Yok;
    private int yarinZorunluTrendTuru = -1;

    public event Action<GunlukOlayTipi, string> OnOlayDegisti;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    /// <summary>Dedikodu veya mahalle olayi ertesi gun belirli bir olayi garanti etmek isterse cagirir.</summary>
    public void YarinIcinOlayPlanla(GunlukOlayTipi olay, int trendTurIndex = -1)
    {
        yarinZorunluOlay = olay;
        yarinZorunluTrendTuru = trendTurIndex;
    }

    public void YeniGun(int gun)
    {
        AktifOlay = GunlukOlayTipi.Yok;
        BugunOlayAdi = "";
        BugunOlayAciklamasi = "";
        TrendKitapTuruIndex = -1;

        if (yarinZorunluOlay != GunlukOlayTipi.Yok)
        {
            AktifOlay = yarinZorunluOlay;
            TrendKitapTuruIndex = yarinZorunluTrendTuru;
            yarinZorunluOlay = GunlukOlayTipi.Yok;
            yarinZorunluTrendTuru = -1;
        }
        else if (Random.value < olaySansi)
        {
            // 1..6 arasindan rastgele olay sec
            AktifOlay = (GunlukOlayTipi)Random.Range(1, 7);
        }

        if (AktifOlay == GunlukOlayTipi.SehirdeTrend && TrendKitapTuruIndex < 0)
        {
            // 0..6 arasi kitap turu (Roman, Tarih, Bilim, Polisiye, Gezi, Arastirma, Biyografi)
            TrendKitapTuruIndex = Random.Range(0, 7);
        }

        OlayMetinleriniHazirla();

        // Mod sistemi hook'u (ModContextsExtra -> EventContext)
        if (BugunOlayVar)
        {
            EventContext ctx = ModEventBus.Publish(new EventContext
            {
                EventId = AktifOlay.ToString(),
                Duration = 0f,
                CustomerMultiplier = MusteriCarpaniAl(),
                GoldMultiplier = FiyatCarpaniAl(-1)
            });

            if (ctx != null && ctx.Cancelled)
            {
                AktifOlay = GunlukOlayTipi.Yok;
                BugunOlayAdi = "";
                BugunOlayAciklamasi = "";
            }
        }

        if (BugunOlayVar && ToastNotification.Instance != null)
        {
            ToastNotification.Instance.Show("Bugun: " + BugunOlayAdi + " — " + BugunOlayAciklamasi, 4f);
        }

        if (OnOlayDegisti != null) OnOlayDegisti(AktifOlay, BugunOlayAdi);
    }

    private void OlayMetinleriniHazirla()
    {
        switch (AktifOlay)
        {
            case GunlukOlayTipi.SinavHaftasi:
                BugunOlayAdi = "Sinav Haftasi";
                BugunOlayAciklamasi = "Ogrenci masalari hizla dolar, Bilim ve Arastirma kitaplari ekstra kazandirir.";
                break;
            case GunlukOlayTipi.BuzFirtinasi:
                BugunOlayAdi = "Buz Firtinasi";
                BugunOlayAciklamasi = "Daha az musteri gelir ama VIP ve Zengin orani yukselir.";
                break;
            case GunlukOlayTipi.SehirdeTrend:
                BugunOlayAdi = "Sehirde Trend";
                BugunOlayAciklamasi = "Secilen kitap turu bugun 2 kat fiyata satilir!";
                break;
            case GunlukOlayTipi.HirsizCetesiGunu:
                BugunOlayAdi = "Hirsiz Cetesi Gunu";
                BugunOlayAciklamasi = "Hirsizlar daha sik gelir, yakalama odulu 2 katina cikar!";
                break;
            case GunlukOlayTipi.YayinciIndirimi:
                BugunOlayAdi = "Yayinci Indirimi";
                BugunOlayAciklamasi = "Bugun stok yenileme maliyetleri %35 indirimli!";
                break;
            case GunlukOlayTipi.UstKatlardanSesler:
                BugunOlayAdi = "Ust Katlardan Sesler";
                BugunOlayAciklamasi = "Gece dalgasi daha zorlu olacak ama oduller 2 katina cikar.";
                break;
        }
    }

    // ── Diger sistemlerin sorgulayacagi carpanlar (geriye uyumlu) ──

    public float MusteriCarpaniAl()
    {
        switch (AktifOlay)
        {
            case GunlukOlayTipi.SinavHaftasi: return 0.85f;
            case GunlukOlayTipi.BuzFirtinasi: return buzFirtinasiMusteriCarpani;
            case GunlukOlayTipi.SehirdeTrend: return musteriCarpani;
            default: return 1f;
        }
    }

    public float VipCarpaniAl()
    {
        if (AktifOlay == GunlukOlayTipi.BuzFirtinasi) return buzFirtinasiVipCarpani;
        return 1f;
    }

    public float OgrenciMasaHizCarpaniAl()
    {
        return AktifOlay == GunlukOlayTipi.SinavHaftasi ? sinavOgrenciHizCarpani : 1f;
    }

    public float FiyatCarpaniAl(int kitapTuruIndex)
    {
        if (AktifOlay == GunlukOlayTipi.SehirdeTrend && kitapTuruIndex >= 0 && kitapTuruIndex == TrendKitapTuruIndex)
            return trendFiyatCarpani;
        if (AktifOlay == GunlukOlayTipi.SinavHaftasi && (kitapTuruIndex == 2 || kitapTuruIndex == 5))
            return 1.35f; // Bilim (2) ve Arastirma (5)
        return 1f;
    }

    public float HirsizSpawnCarpaniAl()
    {
        return AktifOlay == GunlukOlayTipi.HirsizCetesiGunu ? 2.0f : 1f;
    }

    public float HirsizOdulCarpaniAl()
    {
        return AktifOlay == GunlukOlayTipi.HirsizCetesiGunu ? hirsizOdulCarpani : 1f;
    }

    public float StokMaliyetCarpaniAl()
    {
        return AktifOlay == GunlukOlayTipi.YayinciIndirimi ? yayinciStokIndirimCarpani : 1f;
    }

    public float GeceZorlukCarpaniAl()
    {
        return AktifOlay == GunlukOlayTipi.UstKatlardanSesler ? ustKatGeceZorlukCarpani : 1f;
    }

    public float GeceOdulCarpaniAl()
    {
        return AktifOlay == GunlukOlayTipi.UstKatlardanSesler ? ustKatGeceOdulCarpani : 1f;
    }
}
