// ModArsaSistemi.cs — Modlanabilir bos ev/dukkan arsalari (hazir sablon YOK — her mod kendi sprite & katlarini kurar)
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using Madness.Mods;
using Madness.Store;
using System;
using System.Collections.Generic;

/// <summary>
/// 512x512 -> 2000x2000 haritadaki her bos/girilmez ev veya dukkan arsasina eklenir.
/// Mod yoksa kilitli kalir; bir mod bu arsaId'yi sahiplenirse dis sprite'i degisir,
/// Ic Mekan Cebinde (Y=+2000+) katmanli odalari kurulur ve kapi acilir.
/// </summary>
public class ModArsaNoktasi : MonoBehaviour
{
    [Header("Arsa Kimligi")]
    [Tooltip("Mod paketindeki buildings[].arsaId ile BIREBIR ayni olmali (orn. 'arsa_01', 'dukkan_01').")]
    [SerializeField] private string arsaId = "arsa_01";

    [Header("Dis Gorunum Referanslari")]
    [SerializeField] private SpriteRenderer disBinaRenderer;
    [SerializeField] private Sprite bosArsaVarsayilanSprite;
    [SerializeField] private BinaKapisi disKapi;
    [SerializeField] private Transform disCikisNoktasi;

    public string ArsaId => arsaId;
    public Transform DisCikisNoktasi => disCikisNoktasi != null ? disCikisNoktasi : transform;
    public bool ModIleAcildiMi { get; private set; }
    public string AktifBinaAdi { get; private set; } = "";
    public string AktifBinaTipi { get; private set; } = "";

    private GameObject olusturulanIcMekanKoku;

    private void Awake()
    {
        if (disBinaRenderer == null) disBinaRenderer = GetComponent<SpriteRenderer>();
        if (disKapi == null) disKapi = GetComponentInChildren<BinaKapisi>(true);
        if (bosArsaVarsayilanSprite == null && disBinaRenderer != null)
            bosArsaVarsayilanSprite = disBinaRenderer.sprite;
    }

    private void Start()
    {
        if (ModArsaYoneticisi.Instance != null)
            ModArsaYoneticisi.Instance.ArsaKaydet(this);
        else
            BosHaleDondur();
    }

    public void BosHaleDondur()
    {
        if (olusturulanIcMekanKoku != null)
        {
            Destroy(olusturulanIcMekanKoku);
            olusturulanIcMekanKoku = null;
        }

        ModIleAcildiMi = false;
        AktifBinaAdi = "";
        AktifBinaTipi = "";

        if (disBinaRenderer != null && bosArsaVarsayilanSprite != null)
            disBinaRenderer.sprite = bosArsaVarsayilanSprite;

        if (disKapi != null)
            disKapi.KapiyiYapilandir(null, BinaGecisYoneticisi.DisDunyaId, 0, kilitli: true, mesaj: "Boş bina — şu an girilemez.");
    }

    public void ModBinasiniKur(ModExpandedBuildingDto dto, int cepIndeksi)
    {
        BosHaleDondur();
        if (dto == null) return;

        ModIleAcildiMi = true;
        AktifBinaAdi = string.IsNullOrWhiteSpace(dto.binaAdi) ? arsaId : dto.binaAdi;
        AktifBinaTipi = string.IsNullOrWhiteSpace(dto.binaTipi) ? "Ev" : dto.binaTipi;

        // 1) Modcunun kendi cizdigi dis bina sprite'ini uygula
        if (disBinaRenderer != null &&
            ModContentOverride.TryGet<Sprite>("building_ext_" + dto.arsaId.Trim(), out Sprite disSprite) &&
            disSprite != null)
        {
            disBinaRenderer.sprite = disSprite;
        }

        // 2) Ic mekan cebi (dis haritadan tamamen uzak guvenli koordinat: Y = +2000+)
        olusturulanIcMekanKoku = new GameObject("ModIcMekan_" + dto.arsaId.Trim());
        Vector3 cepTaban = new Vector3(0f, 2000f + cepIndeksi * 150f, 0f);
        olusturulanIcMekanKoku.transform.position = cepTaban;

        int katSayisi = (dto.katlar != null && dto.katlar.Count > 0) ? dto.katlar.Count : 1;
        List<Transform> katGirisNoktalari = new List<Transform>();
        List<StoreFloor> olusturulanKatlar = new List<StoreFloor>();

        for (int k = 0; k < katSayisi; k++)
        {
            ModBinaKatDto katDto = (dto.katlar != null && k < dto.katlar.Count) ? dto.katlar[k] : new ModBinaKatDto { katIndex = k };
            Vector3 katMerkez = cepTaban + new Vector3(k * 90f, 0f, 0f);

            GameObject katObj = new GameObject("Kat_" + k);
            katObj.transform.SetParent(olusturulanIcMekanKoku.transform, false);
            katObj.transform.position = katMerkez;

            // Kat gorseli (modcunun kendi cizdigi ic mekan PNG'si)
            SpriteRenderer sr = katObj.AddComponent<SpriteRenderer>();
            sr.sortingOrder = -5;
            string katKey = "building_floor_" + dto.arsaId.Trim() + "_" + k;
            if (ModContentOverride.TryGet<Sprite>(katKey, out Sprite katSprite) && katSprite != null)
                sr.sprite = katSprite;

            // Coklu kat servisine uyumlu StoreFloor bileseni
            StoreFloor floorComp = katObj.AddComponent<StoreFloor>();
            olusturulanKatlar.Add(floorComp);

            // Giris noktasi
            GameObject girisObj = new GameObject("GirisNoktasi");
            girisObj.transform.SetParent(katObj.transform, false);
            girisObj.transform.localPosition = new Vector3(katDto.girisOffsetX, katDto.girisOffsetY, 0f);
            katGirisNoktalari.Add(girisObj.transform);

            // Duvar carpismalari (mod tanimli kutular)
            if (katDto.duvarKutulari != null)
            {
                for (int w = 0; w < katDto.duvarKutulari.Count; w++)
                {
                    ModKutuDto box = katDto.duvarKutulari[w];
                    if (box == null) continue;
                    GameObject duvar = new GameObject("Duvar_" + w);
                    duvar.transform.SetParent(katObj.transform, false);
                    duvar.transform.localPosition = new Vector3(box.x, box.y, 0f);
                    BoxCollider2D col = duvar.AddComponent<BoxCollider2D>();
                    col.size = new Vector2(Mathf.Max(0.2f, box.w), Mathf.Max(0.2f, box.h));
                }
            }

            // Zemin katta (Kat 0) disariya cikis kapisi
            if (k == 0)
            {
                GameObject cikisKapiObj = new GameObject("DisariyaCikisKapisi");
                cikisKapiObj.transform.SetParent(katObj.transform, false);
                cikisKapiObj.transform.localPosition = new Vector3(katDto.cikisKapiX, katDto.cikisKapiY, 0f);
                BoxCollider2D col = cikisKapiObj.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(1.4f, 1.4f);

                BinaKapisi cikisKapi = cikisKapiObj.AddComponent<BinaKapisi>();
                cikisKapi.KapiyiYapilandir(DisCikisNoktasi, BinaGecisYoneticisi.DisDunyaId, 0, kilitli: false, geceKilit: true);
            }
        }

        // Katlar arasi merdiven kapilari (kat 0 <-> kat 1 <-> kat 2...)
        for (int k = 0; k < katSayisi; k++)
        {
            ModBinaKatDto katDto = (dto.katlar != null && k < dto.katlar.Count) ? dto.katlar[k] : null;
            Transform katTransform = olusturulanIcMekanKoku.transform.GetChild(k);

            if (k + 1 < katSayisi && katDto != null)
            {
                GameObject yukari = new GameObject("MerdivenYukari");
                yukari.transform.SetParent(katTransform, false);
                yukari.transform.localPosition = new Vector3(katDto.merdivenYukariX, katDto.merdivenYukariY, 0f);
                BoxCollider2D col = yukari.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(1.2f, 1.2f);
                BinaKapisi kapi = yukari.AddComponent<BinaKapisi>();
                kapi.KapiyiYapilandir(katGirisNoktalari[k + 1], dto.arsaId.Trim(), k + 1, kilitli: false, geceKilit: false);
            }

            if (k - 1 >= 0 && katDto != null)
            {
                GameObject asagi = new GameObject("MerdivenAsagi");
                asagi.transform.SetParent(katTransform, false);
                asagi.transform.localPosition = new Vector3(katDto.merdivenAsagiX, katDto.merdivenAsagiY, 0f);
                BoxCollider2D col = asagi.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(1.2f, 1.2f);
                BinaKapisi kapi = asagi.AddComponent<BinaKapisi>();
                kapi.KapiyiYapilandir(katGirisNoktalari[k - 1], dto.arsaId.Trim(), k - 1, kilitli: false, geceKilit: false);
            }
        }

        // 3) Dis kapiyi ac ve Kat 0 girisine bagla
        if (disKapi != null && katGirisNoktalari.Count > 0)
        {
            disKapi.KapiyiYapilandir(katGirisNoktalari[0], dto.arsaId.Trim(), 0, kilitli: false, geceKilit: true);
        }
    }
}

public class ModArsaYoneticisi : MonoBehaviour
{
    public static ModArsaYoneticisi Instance { get; private set; }

    private readonly Dictionary<string, ModArsaNoktasi> arsalar =
        new Dictionary<string, ModArsaNoktasi>(StringComparer.OrdinalIgnoreCase);

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        ModArsaNoktasi[] sahnedekiler = FindObjectsByType<ModArsaNoktasi>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < sahnedekiler.Length; i++) ArsaKaydet(sahnedekiler[i]);

        if (ModRuntime.Instance != null)
            ModRuntime.Instance.OnModsChanged += ModBinalariniUygula;

        ModBinalariniUygula();
    }

    private void OnDestroy()
    {
        if (ModRuntime.Instance != null)
            ModRuntime.Instance.OnModsChanged -= ModBinalariniUygula;
    }

    public void ArsaKaydet(ModArsaNoktasi arsa)
    {
        if (arsa == null || string.IsNullOrWhiteSpace(arsa.ArsaId)) return;
        arsalar[arsa.ArsaId.Trim()] = arsa;
    }

    public void ModBinalariniUygula()
    {
        foreach (var kv in arsalar)
            if (kv.Value != null) kv.Value.BosHaleDondur();

        IReadOnlyList<ModExpandedBuildingDto> modBinalar = ModExpandedLoader.LoadedBuildings;
        if (modBinalar == null) return;

        int cepIndex = 0;
        for (int i = 0; i < modBinalar.Count; i++)
        {
            ModExpandedBuildingDto b = modBinalar[i];
            if (b == null || string.IsNullOrWhiteSpace(b.arsaId)) continue;
            if (arsalar.TryGetValue(b.arsaId.Trim(), out ModArsaNoktasi arsa) && arsa != null)
            {
                arsa.ModBinasiniKur(b, cepIndex);
                cepIndex++;
            }
        }
    }

    public List<ModArsaNoktasi> AcikModArsalariniAl()
    {
        List<ModArsaNoktasi> liste = new List<ModArsaNoktasi>();
        foreach (var kv in arsalar)
            if (kv.Value != null && kv.Value.ModIleAcildiMi) liste.Add(kv.Value);
        return liste;
    }
}
