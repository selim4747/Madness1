// CustomerSpawner.cs — GunlukOlay (Buz Firtinasi/Trend) ve MusteriTekrarHosgeldin baglantili
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using System.Collections.Generic;
using UnityEngine;
using Madness.Mods;

public class CustomerSpawner : MonoBehaviour
{
    public static CustomerSpawner Instance;

    [Header("Müşteri Tipleri Data")]
    public CustomerData normalCustomerData;
    public CustomerData zenginCustomerData;
    public CustomerData vipCustomerData;
    public CustomerData ogrenciCustomerData;

    [Header("Prefablar")]
    public GameObject normalPrefab;
    public GameObject zenginPrefab;
    public GameObject vipPrefab;
    public GameObject ogrenciPrefab;

    [Header("2. Duzey Ogrenci Ihtimali")]
    [Tooltip("Musteri uretilirken yuzde kac ihtimalle 2. Duzey ogrenci gelsin.")]
    [Range(0f, 50f)]
    public float ogrenciSpawnSansi = 15f;

    [Header("Noktalar")]
    public Transform kapiNoktasi;
    public Transform gecitNoktasi;
    public Transform kasaNoktasi;
    public List<Transform> raflar = new List<Transform>();

    [Header("Spawn Ayarları")]
    public float spawnAriligi = 5f;
    public int ayniAndaMaxMusteri = 6;

    [Header("Dükkandaki Müşteriler")]
    public List<CustomerController> aktifMusteriler = new List<CustomerController>();

    private float spawnZamanSayaci = 0f;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnDayChanged += HandleNewDay;
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnDayChanged -= HandleNewDay;
    }

    private void HandleNewDay(int day)
    {
        MusteriKonusmaSinirlayici.GunuSifirla();
    }

    void Update()
    {
        if (GameManager.Instance == null ||
            GameManager.Instance.CurrentPhase != GamePhase.Day ||
            GameManager.Instance.IsDayTimeUp) return;

        float musteriCarpani = GunlukOlayYoneticisi.Instance != null
            ? Mathf.Max(0.25f, GunlukOlayYoneticisi.Instance.MusteriCarpaniAl())
            : 1f;
        float guncelAralik = Mathf.Max(0.8f, spawnAriligi / musteriCarpani);

        spawnZamanSayaci += Time.deltaTime;
        if (spawnZamanSayaci >= guncelAralik)
        {
            spawnZamanSayaci = 0f;

            if (aktifMusteriler.Count < ayniAndaMaxMusteri)
            {
                MusteriUret();
            }
        }
    }

    void MusteriUret()
    {
        if (kapiNoktasi == null || kasaNoktasi == null || raflar.Count == 0) return;

        CustomerData secilenData;
        GameObject uretilecekPrefab;

        float ogrenciSans = ogrenciSpawnSansi;
        if (GunlukOlayYoneticisi.Instance != null)
            ogrenciSans = Mathf.Min(65f, ogrenciSans * GunlukOlayYoneticisi.Instance.OgrenciMasaHizCarpaniAl());

        if (ogrenciCustomerData != null && ogrenciPrefab != null &&
            UnityEngine.Random.Range(0f, 100f) < ogrenciSans)
        {
            secilenData = ogrenciCustomerData;
            uretilecekPrefab = ogrenciPrefab;
        }
        else
        {
            secilenData = SansaGoreTipSec();
            if (secilenData == null) return;

            uretilecekPrefab = normalPrefab;
            if (secilenData == zenginCustomerData) uretilecekPrefab = zenginPrefab;
            else if (secilenData == vipCustomerData) uretilecekPrefab = vipPrefab;
        }

        if (uretilecekPrefab == null) return;

        string overrideId = secilenData == zenginCustomerData ? "customer_rich" :
                            secilenData == vipCustomerData ? "customer_vip" :
                            secilenData == ogrenciCustomerData ? "customer_student" : "customer_normal";
        uretilecekPrefab = ModContentOverride.GetPrefab(overrideId, uretilecekPrefab);

        List<Transform> aktifRaflar = new List<Transform>();
        foreach (var raf in raflar)
        {
            if (raf != null && raf.gameObject.activeInHierarchy)
                aktifRaflar.Add(raf);
        }

        if (aktifRaflar.Count == 0) return;

        Transform secilenRaf = aktifRaflar[UnityEngine.Random.Range(0, aktifRaflar.Count)];
        CustomerSpawnContext spawnContext = ModEventBus.Publish(new CustomerSpawnContext
        { Profile = secilenData, Prefab = uretilecekPrefab, SpawnPosition = kapiNoktasi.position, TargetPosition = secilenRaf.position });
        if (spawnContext.Cancelled || spawnContext.CancelSpawn || spawnContext.Prefab == null || spawnContext.Profile == null) return;

        secilenData = spawnContext.Profile;
        uretilecekPrefab = spawnContext.Prefab;
        GameObject yeniMusteri = Instantiate(uretilecekPrefab, spawnContext.SpawnPosition, Quaternion.identity);
        CustomerController controller = yeniMusteri.GetComponent<CustomerController>();

        if (controller != null)
        {
            controller.Baslat(kapiNoktasi, kasaNoktasi, secilenRaf, this, secilenData, gecitNoktasi);
            controller.SetModdedTargetPosition(spawnContext.TargetPosition);
            aktifMusteriler.Add(controller);

            if (MusteriTekrarHosgeldin.Instance != null && controller.SecilenKimlik != null)
                MusteriTekrarHosgeldin.Instance.MusteriGeldi(controller.SecilenKimlik.musteriIsmi);
        }
    }

    CustomerData SansaGoreTipSec()
    {
        float vipCarpani = GunlukOlayYoneticisi.Instance != null
            ? Mathf.Max(0.5f, GunlukOlayYoneticisi.Instance.VipCarpaniAl())
            : 1f;

        float vipAgirlik = 10f * vipCarpani;
        float zenginAgirlik = 30f * Mathf.Lerp(1f, vipCarpani, 0.5f);
        float normalAgirlik = 60f;
        float toplam = normalAgirlik + zenginAgirlik + vipAgirlik;

        float rnd = UnityEngine.Random.Range(0f, toplam);
        if (rnd < normalAgirlik) return normalCustomerData;
        if (rnd < normalAgirlik + zenginAgirlik) return zenginCustomerData;
        return vipCustomerData;
    }

    public void MusteriAyrildi(CustomerController musteri)
    {
        if (aktifMusteriler.Contains(musteri))
            aktifMusteriler.Remove(musteri);
    }

    public void ClearAllCustomers()
    {
        for (int i = 0; i < aktifMusteriler.Count; i++)
        {
            if (aktifMusteriler[i] != null) Destroy(aktifMusteriler[i].gameObject);
        }

        aktifMusteriler.Clear();
        spawnZamanSayaci = 0f;
    }

    public void SetSimultaneousLimit(int yeniLimit)
    {
        ayniAndaMaxMusteri = yeniLimit;
    }

    public void AddCapacityBonus(int bonusMiktari)
    {
        ayniAndaMaxMusteri += bonusMiktari;
    }

    public void DEBUG_MusteriSayisiniArtir()
    {
        ayniAndaMaxMusteri += 5;
        spawnAriligi = Mathf.Max(0.5f, spawnAriligi - 1f);
        DevLog.Info("[TEST] Musteri kapasitesi: " + ayniAndaMaxMusteri + ", spawn araligi: " + spawnAriligi + "sn");
    }

    public List<CustomerSaveEntry> TumMusterileriKaydet()
    {
        List<CustomerSaveEntry> liste = new List<CustomerSaveEntry>();

        for (int i = 0; i < aktifMusteriler.Count; i++)
        {
            CustomerController m = aktifMusteriler[i];
            if (m == null) continue;

            int tip = 0;
            if (m.Profile == zenginCustomerData) tip = 1;
            else if (m.Profile == vipCustomerData) tip = 2;
            else if (m.Profile == ogrenciCustomerData) tip = 3;

            liste.Add(m.DurumuKaydet(tip));
        }

        return liste;
    }

    public void TumMusterileriGeriYukle(List<CustomerSaveEntry> liste)
    {
        ClearAllCustomers();
        if (liste == null) return;

        for (int i = 0; i < liste.Count; i++)
        {
            CustomerSaveEntry e = liste[i];

            GameObject prefab = normalPrefab;
            CustomerData profil = normalCustomerData;
            if (e.prefabTipi == 1) { prefab = zenginPrefab; profil = zenginCustomerData; }
            else if (e.prefabTipi == 2) { prefab = vipPrefab; profil = vipCustomerData; }
            else if (e.prefabTipi == 3) { prefab = ogrenciPrefab; profil = ogrenciCustomerData; }

            if (prefab == null) continue;

            GameObject go = Instantiate(prefab, new Vector3(e.x, e.y, 0f), Quaternion.identity);
            CustomerController m = go.GetComponent<CustomerController>();
            if (m == null) { Destroy(go); continue; }

            aktifMusteriler.Add(m);
            m.DurumuGeriYukle(e, profil, kapiNoktasi);
        }
    }
}
