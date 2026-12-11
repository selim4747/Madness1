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

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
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
            case 1: return "Kademe 1: Kasa Desteği";
            case 2: return "Kademe 2: Kasa + Otomatik Raf Dizme";
            case 3: return "Kademe 3: Tam Yardımcı (+Hırsız Gözcüsü)";
            default: return "İşe Alınmadı";
        }
    }

    public bool TryAforIseAl()
    {
        if (!IseAlinabilirMi())
        {
            if (ToastNotification.Instance != null)
                ToastNotification.Instance.Show("Afor " + acilmaGunu + ". günden sonra işe alınabilir.", 3f);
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
                ToastNotification.Instance.Show("Yeterli Egça yok (" + finalCost + " gerekli).", 2.5f);
            return false;
        }

        IseAlindiMi = true;
        Kademe = 1;

        if (AudioManager.Instance != null) AudioManager.Instance.PlayPurchase();
        if (ToastNotification.Instance != null)
            ToastNotification.Instance.Show("Afor artık kütüphane yardımcın! Dışarı çıktığında kasaya o bakacak.", 4f);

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
                ToastNotification.Instance.Show("Yeterli Egça yok (" + ucret + " gerekli).", 2.5f);
            return false;
        }

        Kademe++;

        if (AudioManager.Instance != null) AudioManager.Instance.PlayPurchase();
        if (ToastNotification.Instance != null)
            ToastNotification.Instance.Show("Afor yükseltildi: " + KademeAdiAl(), 3.5f);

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
                ToastNotification.Instance.Show(acilmaGunu + ". Gün! Artık Afor'u işe alabilir ve mahalle dedikodularını keşfedebilirsin.", 4.5f);
            return;
        }

        // Gunluk maas odemesi
        if (gunlukMaas > 0 && EconomyManager.Instance != null)
        {
            if (EconomyManager.Instance.TrySpendGold(gunlukMaas))
            {
                if (ToastNotification.Instance != null)
                    ToastNotification.Instance.Show("Afor günlük maaşı ödendi (-" + gunlukMaas + " Egça).", 2.5f);
            }
            else if (ToastNotification.Instance != null)
            {
                ToastNotification.Instance.Show("Afor'un günlük maaşı ödenemedi (yetersiz bakiye).", 3f);
            }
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
        CounterController kasa = FindAnyObjectByType<CounterController>();
        if (kasa != null)
            kasa.SendMessage("ServeNextCustomer", SendMessageOptions.DontRequireReceiver);
    }

    private void RafYardimiYap()
    {
        RestockSystem restock = FindAnyObjectByType<RestockSystem>();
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
            ToastNotification.Instance.Show("Afor bağırıyor: 'Necale! Dükkana hırsız girdi, onu oyalıyorum!'", 3.5f);
    }

    // ── Slot bazli SaveSystem koprusu ──

    public void ApplySave(SaveData data)
    {
        if (data == null) { Sifirla(); return; }
        IseAlindiMi = data.aforIseAlindi;
        Kademe = Mathf.Clamp(data.aforKademe, 0, 3);
        if (OnAforDurumuDegisti != null) OnAforDurumuDegisti();
    }

    public void WriteToSave(SaveData data)
    {
        if (data == null) return;
        data.aforIseAlindi = IseAlindiMi;
        data.aforKademe = Kademe;
    }

    public void Sifirla()
    {
        IseAlindiMi = false;
        Kademe = 0;
        if (OnAforDurumuDegisti != null) OnAforDurumuDegisti();
    }
}
