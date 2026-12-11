// AforIseAlmaYoneticisi.cs — 25. gunden sonra Afor'u yardimci gorevli olarak ise alma & 3 kademe yukseltme
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using System;
using Madness.Mods;

public class AforIseAlmaYoneticisi : MonoBehaviour
{
    public static AforIseAlmaYoneticisi Instance { get; private set; }

    [Header("Kilit & Maliyetler")]
    [SerializeField] private int acilmaGunu = 25;
    [SerializeField] private int iseAlmaUcreti = 600;
    [SerializeField] private int[] kademeYukseltmeUcretleri = { 800, 1400 }; // Kademe 2 (Raf), Kademe 3 (Hirsiz Gozcusu)
    [SerializeField] private int gunlukMaas = 45;

    [Header("Otomatik Calisma Araliklari (saniye)")]
    [SerializeField] private float kasaGecirmeAraligi = 6.5f;
    [SerializeField] private float rafDizmeAraligi = 10f;
    [SerializeField] private float hirsizYavaslatmaCarpani = 0.55f;

    [Header("25. Gun+ Sure Genislemesi")]
    [Tooltip("Afor ise alindiginda gunduz suresi otomatik 5 dakikaya (300 sn) genislesin mi?")]
    [SerializeField] private bool iseAlinincaBesDakikaYap = true;
    [SerializeField] private float genislemisGunSuresi = 300f;

    public bool IseAlindiMi { get; private set; }
    // 0 = Yok, 1 = Kasa Destegi, 2 = +Raf Dizme, 3 = +Hirsiz Gozcusu
    public int Kademe { get; private set; }
    public int AcilmaGunu { get { return acilmaGunu; } }
    public float GenislemisGunSuresi { get { return genislemisGunSuresi; } }
    public bool BesDakikaModuAktif { get { return iseAlinincaBesDakikaYap && IseAlindiMi; } }

    public event Action OnAforDurumuDegisti;

    private float kasaSayaci;
    private float rafSayaci;
    private float verimlilikCarpani = 1f;

    private const string PREF_HIRED = "Delilik_AforIseAlindi";
    private const string PREF_TIER = "Delilik_AforKademe";

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DurumuYukle();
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

    public bool IseAlinabilirMi()
    {
        int gun = GameManager.Instance != null ? GameManager.Instance.CurrentDay : 1;
        return !IseAlindiMi && gun >= acilmaGunu;
    }

    public int SonrakiYukseltmeUcreti()
    {
        if (!IseAlindiMi) return iseAlmaUcreti;
        int idx = Kademe - 1;
        if (kademeYukseltmeUcretleri == null || idx < 0 || idx >= kademeYukseltmeUcretleri.Length)
            return -1;
        return kademeYukseltmeUcretleri[idx];
    }

    public string KademeAdiAl()
    {
        switch (Kademe)
        {
            case 1: return "Kademe 1: Kasa Destegi";
            case 2: return "Kademe 2: Kasa + Otomatik Raf Dizme";
            case 3: return "Kademe 3: Tam Yardimci (+Hirsiz Gozcusu)";
            default: return "Ise Alinmadi";
        }
    }

    public bool TryAforIseAl()
    {
        if (!IseAlinabilirMi())
        {
            if (ToastNotification.Instance != null)
                ToastNotification.Instance.Show("Afor " + acilmaGunu + ". gunden sonra ise alinabilir.", 3f);
            return false;
        }

        StaffContext ctx = ModEventBus.Publish(new StaffContext
        {
            StaffType = "Afor",
            Cost = iseAlmaUcreti,
            Efficiency = 1f
        });
        if (ctx != null && ctx.Cancelled) return false;

        int finalCost = ctx != null ? Mathf.Max(0, ctx.Cost) : iseAlmaUcreti;
        verimlilikCarpani = (ctx != null && ctx.Efficiency > 0f) ? ctx.Efficiency : 1f;

        if (EconomyManager.Instance != null && !EconomyManager.Instance.TrySpendGold(finalCost))
        {
            if (ToastNotification.Instance != null)
                ToastNotification.Instance.Show("Yeterli Egca yok (" + finalCost + " gerekli).", 2.5f);
            return false;
        }

        IseAlindiMi = true;
        Kademe = 1;
        DurumuKaydet();

        if (AudioManager.Instance != null) AudioManager.Instance.PlayPurchase();
        if (ToastNotification.Instance != null)
            ToastNotification.Instance.Show("Afor artik kutuphane yardimcin! Disari ciktiginda kasaya o bakacak.", 4f);

        if (OnAforDurumuDegisti != null) OnAforDurumuDegisti();
        return true;
    }

    public bool TryKademeYukselt()
    {
        if (!IseAlindiMi) return TryAforIseAl();

        int ucret = SonrakiYukseltmeUcreti();
        if (ucret < 0)
        {
            if (ToastNotification.Instance != null)
                ToastNotification.Instance.Show("Afor maksimum kademede!", 2.5f);
            return false;
        }

        if (EconomyManager.Instance != null && !EconomyManager.Instance.TrySpendGold(ucret))
        {
            if (ToastNotification.Instance != null)
                ToastNotification.Instance.Show("Yeterli Egca yok (" + ucret + " gerekli).", 2.5f);
            return false;
        }

        Kademe++;
        DurumuKaydet();

        if (AudioManager.Instance != null) AudioManager.Instance.PlayPurchase();
        if (ToastNotification.Instance != null)
            ToastNotification.Instance.Show("Afor yukseltildi: " + KademeAdiAl(), 3.5f);

        if (OnAforDurumuDegisti != null) OnAforDurumuDegisti();
        return true;
    }

    private void HandleYeniGun(int gun)
    {
        kasaSayaci = kasaGecirmeAraligi;
        rafSayaci = rafDizmeAraligi;

        if (!IseAlindiMi)
        {
            if (gun == acilmaGunu && ToastNotification.Instance != null)
                ToastNotification.Instance.Show("25. Gun! Artik Afor'u ise alabilir ve mahalle dedikodularini kesfedebilirsin.", 4.5f);
            return;
        }

        // Gunluk maas odemesi
        if (gunlukMaas > 0 && EconomyManager.Instance != null)
        {
            EconomyManager.Instance.TrySpendGold(gunlukMaas);
            if (ToastNotification.Instance != null)
                ToastNotification.Instance.Show("Afor gunluk maasi odendi (-" + gunlukMaas + " Egca).", 2.5f);
        }
    }

    private void Update()
    {
        if (!IseAlindiMi) return;
        if (GameManager.Instance != null && GameManager.Instance.CurrentPhase != GamePhase.Day) return;

        float dt = Time.deltaTime * verimlilikCarpani;

        // Kademe 1+: Kasada bekleyen musteriyi otomatik gecir
        if (Kademe >= 1)
        {
            kasaSayaci -= dt;
            if (kasaSayaci <= 0f)
            {
                kasaSayaci = kasaGecirmeAraligi;
                KasaYardimiYap();
            }
        }

        // Kademe 2+: Bosalan raflari otomatik kontrol et
        if (Kademe >= 2)
        {
            rafSayaci -= dt;
            if (rafSayaci <= 0f)
            {
                rafSayaci = rafDizmeAraligi;
                RafYardimiYap();
            }
        }
    }

    private void KasaYardimiYap()
    {
        // CounterController varsa kasadaki siradaki musteriye otomatik hizmet verir
        CounterController kasa = FindFirstObjectByType<CounterController>();
        if (kasa != null)
            kasa.SendMessage("ServeNextCustomer", SendMessageOptions.DontRequireReceiver);
    }

    private void RafYardimiYap()
    {
        // RestockSystem varsa bos raflara ufak bir destek tetikler
        RestockSystem restock = FindFirstObjectByType<RestockSystem>();
        if (restock != null)
            restock.SendMessage("AutoRestockOne", SendMessageOptions.DontRequireReceiver);
    }

    /// <summary>Hirsiz girdiginde ThiefController bu metodu sorup yavaslama alabilir.</summary>
    public float HirsizHizCarpaniAl()
    {
        return (IseAlindiMi && Kademe >= 3) ? hirsizYavaslatmaCarpani : 1f;
    }

    public void HirsizUyarisiVer()
    {
        if (IseAlindiMi && Kademe >= 3 && ToastNotification.Instance != null)
            ToastNotification.Instance.Show("Afor bagiriyor: 'Necale! Dukkana hirsiz girdi, onu oyaliyorum!'", 3.5f);
    }

    private void DurumuKaydet()
    {
        PlayerPrefs.SetInt(PREF_HIRED, IseAlindiMi ? 1 : 0);
        PlayerPrefs.SetInt(PREF_TIER, Kademe);
        PlayerPrefs.Save();
    }

    private void DurumuYukle()
    {
        IseAlindiMi = PlayerPrefs.GetInt(PREF_HIRED, 0) == 1;
        Kademe = PlayerPrefs.GetInt(PREF_TIER, 0);
    }

    public void Sifirla()
    {
        IseAlindiMi = false;
        Kademe = 0;
        DurumuKaydet();
    }
}
