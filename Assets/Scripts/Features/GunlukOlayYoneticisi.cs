// GunlukOlayYoneticisi.cs — Gunduz 2.0: 6 farkli kuralli rastgele gunluk olay sistemi (Mod Turleri + SaveSlot)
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

[Serializable]
public class GunlukOlayKaydi
{
    public int aktifOlay = 0;
    public int trendKitapTuruIndex = -1;
    public string trendTurId = "";
    public int yarinZorunluOlay = 0;
    public int yarinZorunluTrendTuru = -1;
    public int sonIslenenGun = -1;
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

    public int TrendKitapTuruIndex { get; private set; } = -1;
    public string TrendTurId { get; private set; } = "";

    private GunlukOlayTipi yarinZorunluOlay = GunlukOlayTipi.Yok;
    private int yarinZorunluTrendTuru = -1;
    private int sonIslenenGun = -1;

    public event Action<GunlukOlayTipi, string> OnOlayDegisti;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnDayChanged += YeniGun;
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnDayChanged -= YeniGun;
    }

    public void YarinIcinOlayPlanla(GunlukOlayTipi olay, int trendTurIndex = -1)
    {
        yarinZorunluOlay = olay;
        yarinZorunluTrendTuru = trendTurIndex;
    }

    public void YeniGun(int gun)
    {
        if (gun == sonIslenenGun) return;
        sonIslenenGun = gun;

        AktifOlay = GunlukOlayTipi.Yok;
        BugunOlayAdi = "";
        BugunOlayAciklamasi = "";
        TrendKitapTuruIndex = -1;
        TrendTurId = "";

        if (yarinZorunluOlay != GunlukOlayTipi.Yok)
        {
            AktifOlay = yarinZorunluOlay;
            TrendKitapTuruIndex = yarinZorunluTrendTuru;
            yarinZorunluOlay = GunlukOlayTipi.Yok;
            yarinZorunluTrendTuru = -1;
        }
        else if (Random.value < olaySansi)
        {
            AktifOlay = (GunlukOlayTipi)Random.Range(1, 7);
        }

        if (AktifOlay == GunlukOlayTipi.SehirdeTrend)
        {
            if (TrendKitapTuruIndex >= 0 && Enum.IsDefined(typeof(KitapTuru), TrendKitapTuruIndex))
            {
                TrendTurId = ((KitapTuru)TrendKitapTuruIndex).ToString();
            }
            else
            {
                TrendTurId = KitapTuruKayitDefteri.RastgeleTurIdAl();
                if (Enum.TryParse(TrendTurId, true, out KitapTuru parsed))
                    TrendKitapTuruIndex = (int)parsed;
            }
        }

        OlayMetinleriniHazirla();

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
            ToastNotification.Instance.Show("Bugün: " + BugunOlayAdi + " — " + BugunOlayAciklamasi, 4f);
        }

        if (OnOlayDegisti != null) OnOlayDegisti(AktifOlay, BugunOlayAdi);
    }

    private void OlayMetinleriniHazirla()
    {
        switch (AktifOlay)
        {
            case GunlukOlayTipi.SinavHaftasi:
                BugunOlayAdi = "Sınav Haftası";
                BugunOlayAciklamasi = "Öğrenci masaları hızla dolar, Bilim ve Felsefe kitapları ekstra kazandırır.";
                break;
            case GunlukOlayTipi.BuzFirtinasi:
                BugunOlayAdi = "Buz Fırtınası";
                BugunOlayAciklamasi = "Daha az müşteri gelir ama VIP ve Zengin oranı yükselir.";
                break;
            case GunlukOlayTipi.SehirdeTrend:
                BugunOlayAdi = "Şehirde Trend";
                string turAdi = !string.IsNullOrWhiteSpace(TrendTurId)
                    ? KitapTuruKayitDefteri.GorunenAdAl(TrendTurId)
                    : "Seçilen türdeki";
                BugunOlayAciklamasi = turAdi + " kitapları bugün 2 kat fiyata satılır!";
                break;
            case GunlukOlayTipi.HirsizCetesiGunu:
                BugunOlayAdi = "Hırsız Çetesi Günü";
                BugunOlayAciklamasi = "Hırsızlar daha sık gelir, yakalama ödülü 2 katına çıkar!";
                break;
            case GunlukOlayTipi.YayinciIndirimi:
                BugunOlayAdi = "Yayıncı İndirimi";
                BugunOlayAciklamasi = "Bugün stok yenileme maliyetleri %35 indirimli!";
                break;
            case GunlukOlayTipi.UstKatlardanSesler:
                BugunOlayAdi = "Üst Katlardan Sesler";
                BugunOlayAciklamasi = "Gece dalgası daha zorlu olacak ama ödüller 2 katına çıkar.";
                break;
        }
    }

    // ── Diger sistemlerin sorgulayacagi carpanlar ──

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
        if (AktifOlay == GunlukOlayTipi.SinavHaftasi &&
            (kitapTuruIndex == (int)KitapTuru.Felsefe || kitapTuruIndex == (int)KitapTuru.Bilim))
            return 1.35f;
        return 1f;
    }

    public float FiyatCarpaniAl(string turId)
    {
        if (string.IsNullOrWhiteSpace(turId)) return 1f;
        string temiz = turId.Trim();

        if (AktifOlay == GunlukOlayTipi.SehirdeTrend &&
            !string.IsNullOrWhiteSpace(TrendTurId) &&
            string.Equals(TrendTurId, temiz, StringComparison.OrdinalIgnoreCase))
            return trendFiyatCarpani;

        if (AktifOlay == GunlukOlayTipi.SinavHaftasi &&
            (string.Equals(temiz, KitapTuru.Felsefe.ToString(), StringComparison.OrdinalIgnoreCase) ||
             string.Equals(temiz, KitapTuru.Bilim.ToString(), StringComparison.OrdinalIgnoreCase)))
            return 1.35f;

        return 1f;
    }

    public float HirsizSpawnCarpaniAl() => AktifOlay == GunlukOlayTipi.HirsizCetesiGunu ? 2.0f : 1f;
    public float HirsizOdulCarpaniAl() => AktifOlay == GunlukOlayTipi.HirsizCetesiGunu ? hirsizOdulCarpani : 1f;
    public float StokMaliyetCarpaniAl() => AktifOlay == GunlukOlayTipi.YayinciIndirimi ? yayinciStokIndirimCarpani : 1f;
    public float GeceZorlukCarpaniAl() => AktifOlay == GunlukOlayTipi.UstKatlardanSesler ? ustKatGeceZorlukCarpani : 1f;
    public float GeceOdulCarpaniAl() => AktifOlay == GunlukOlayTipi.UstKatlardanSesler ? ustKatGeceOdulCarpani : 1f;

    // ── Slot bazli SaveSystem koprusu ──

    public void Sifirla()
    {
        AktifOlay = GunlukOlayTipi.Yok;
        BugunOlayAdi = "";
        BugunOlayAciklamasi = "";
        TrendKitapTuruIndex = -1;
        TrendTurId = "";
        yarinZorunluOlay = GunlukOlayTipi.Yok;
        yarinZorunluTrendTuru = -1;
        sonIslenenGun = -1;
    }

    public void ApplySave(SaveData data)
    {
        if (data == null || data.gunlukOlayKaydi == null) { Sifirla(); return; }
        GunlukOlayKaydi k = data.gunlukOlayKaydi;
        AktifOlay = (GunlukOlayTipi)k.aktifOlay;
        TrendKitapTuruIndex = k.trendKitapTuruIndex;
        TrendTurId = k.trendTurId ?? "";
        yarinZorunluOlay = (GunlukOlayTipi)k.yarinZorunluOlay;
        yarinZorunluTrendTuru = k.yarinZorunluTrendTuru;
        sonIslenenGun = k.sonIslenenGun;
        OlayMetinleriniHazirla();
        if (OnOlayDegisti != null) OnOlayDegisti(AktifOlay, BugunOlayAdi);
    }

    public void WriteToSave(SaveData data)
    {
        if (data == null) return;
        data.gunlukOlayKaydi = new GunlukOlayKaydi
        {
            aktifOlay = (int)AktifOlay,
            trendKitapTuruIndex = TrendKitapTuruIndex,
            trendTurId = TrendTurId,
            yarinZorunluOlay = (int)yarinZorunluOlay,
            yarinZorunluTrendTuru = yarinZorunluTrendTuru,
            sonIslenenGun = sonIslenenGun
        };
    }
}
