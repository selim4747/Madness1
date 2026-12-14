// CaddeNpcVeRutinSistemi.cs — 6 gunluk hafta takvimi + 256x512 caddede yuruyen ozel & mod NPC rutinleri
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using UnityEngine.AI;
using Madness.Mods;
using System;
using System.Collections.Generic;
using Random = UnityEngine.Random;

/// <summary>1 hafta = 6 gun takvim yardimcisi (haftalik zorunlu ritim/hava durumu yok).</summary>
public static class TakvimYardimcisi
{
    public const int HaftaGunSayisi = 6;

    public static int HaftaninGunu(int toplamGun)
    {
        if (toplamGun < 1) return 1;
        return ((toplamGun - 1) % HaftaGunSayisi) + 1;
    }

    public static int HaftaNumarasi(int toplamGun)
    {
        if (toplamGun < 1) return 1;
        return ((toplamGun - 1) / HaftaGunSayisi) + 1;
    }
}

public class CaddeNpcYoneticisi : MonoBehaviour
{
    public static CaddeNpcYoneticisi Instance { get; private set; }

    [Header("Cadde Uclari (256x512 Yol)")]
    [SerializeField] private Transform caddeBaslangicA;
    [SerializeField] private Transform caddeBitisB;
    [SerializeField] private Transform kutuphaneDisKapiNoktasi;

    [Header("Prefab & Havuzlar")]
    [SerializeField] private GameObject caddeNpcPrefab;
    [SerializeField] private List<CustomerData> npcHavuzlari = new List<CustomerData>();

    [Header("Rutin & Spawn Ayarlari")]
    [SerializeField] private int maksCaddeNpc = 8;
    [SerializeField] private float spawnAraligi = 4.5f;
    [Range(0f, 1f)] [SerializeField] private float varsayilanKutuphaneSansi = 0.35f;

    private readonly List<CaddeNpcController> aktifYuruyenler = new List<CaddeNpcController>();
    private readonly List<RutinDurakNoktasi> tumDuraklar = new List<RutinDurakNoktasi>();
    private float spawnSayaci;

    public IReadOnlyList<CaddeNpcController> AktifYuruyenler => aktifYuruyenler;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        DuraklariTara();
        if (GameManager.Instance != null)
            GameManager.Instance.OnPhaseChanged += HandleFazDegisti;
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnPhaseChanged -= HandleFazDegisti;
    }

    public void DuraklariTara()
    {
        tumDuraklar.Clear();
        RutinDurakNoktasi[] bulunanlar = FindObjectsByType<RutinDurakNoktasi>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < bulunanlar.Length; i++)
            if (bulunanlar[i] != null) tumDuraklar.Add(bulunanlar[i]);
    }

    private void HandleFazDegisti(GamePhase faz)
    {
        if (faz == GamePhase.DayToNight || faz == GamePhase.Night)
            TumCaddeNpcleriniTemizle();
    }

    private void Update()
    {
        if (GameManager.Instance == null ||
            GameManager.Instance.CurrentPhase != GamePhase.Day ||
            GameManager.Instance.IsDayTimeUp) return;

        if (caddeNpcPrefab == null || caddeBaslangicA == null || caddeBitisB == null) return;

        spawnSayaci += Time.deltaTime;
        if (spawnSayaci >= spawnAraligi)
        {
            spawnSayaci = 0f;
            if (aktifYuruyenler.Count < maksCaddeNpc)
                CaddeNpcUret();
        }
    }

    private void CaddeNpcUret()
    {
        NPCKimligi secilen = UygunOzelNpcSec();
        if (secilen == null) return;

        bool soldanSaga = Random.value < 0.5f;
        Transform baslangic = soldanSaga ? caddeBaslangicA : caddeBitisB;
        Transform bitis = soldanSaga ? caddeBitisB : caddeBaslangicA;

        float kutuphaneSansi = secilen.kutuphaneyeUgramaSansi >= 0f ? secilen.kutuphaneyeUgramaSansi : varsayilanKutuphaneSansi;
        bool kutuphaneyeGirecek = kutuphaneDisKapiNoktasi != null && Random.value < kutuphaneSansi;

        RutinDurakNoktasi araDurak = null;
        if (!kutuphaneyeGirecek && tumDuraklar.Count > 0 && Random.value < 0.5f)
            araDurak = UygunDurakSec(secilen);

        List<Vector3> yol = new List<Vector3>();
        if (kutuphaneyeGirecek && kutuphaneDisKapiNoktasi != null)
        {
            yol.Add(kutuphaneDisKapiNoktasi.position);
        }
        else
        {
            if (araDurak != null) yol.Add(araDurak.transform.position);
            yol.Add(bitis.position);
        }

        GameObject go = Instantiate(caddeNpcPrefab, baslangic.position, Quaternion.identity);
        CaddeNpcController ctrl = go.GetComponent<CaddeNpcController>();
        if (ctrl == null) ctrl = go.AddComponent<CaddeNpcController>();

        ctrl.OnCaddeTamamlandi += HandleNpcTamamlandi;
        aktifYuruyenler.Add(ctrl);
        ctrl.Baslat(secilen, yol, araDurak, kutuphaneyeGirecek, kutuphaneDisKapiNoktasi);
    }

    private RutinDurakNoktasi UygunDurakSec(NPCKimligi kimlik)
    {
        if (kimlik != null && kimlik.gunlukRutinDuraklari != null && kimlik.gunlukRutinDuraklari.Count > 0)
        {
            string hedefId = kimlik.gunlukRutinDuraklari[Random.Range(0, kimlik.gunlukRutinDuraklari.Count)];
            for (int i = 0; i < tumDuraklar.Count; i++)
                if (string.Equals(tumDuraklar[i].DurakId, hedefId, StringComparison.OrdinalIgnoreCase))
                    return tumDuraklar[i];
        }

        List<RutinDurakNoktasi> disDuraklar = new List<RutinDurakNoktasi>();
        for (int i = 0; i < tumDuraklar.Count; i++)
            if (!tumDuraklar[i].KutuphaneGirisiMi) disDuraklar.Add(tumDuraklar[i]);

        return disDuraklar.Count > 0 ? disDuraklar[Random.Range(0, disDuraklar.Count)] : null;
    }

    private NPCKimligi UygunOzelNpcSec()
    {
        int gun = GameManager.Instance != null ? GameManager.Instance.CurrentDay : 1;
        List<NPCKimligi> adaylar = new List<NPCKimligi>();
        HashSet<string> eklenenler = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int h = 0; h < npcHavuzlari.Count; h++)
        {
            CustomerData d = npcHavuzlari[h];
            if (d == null || d.karakterHavuzu == null) continue;
            for (int i = 0; i < d.karakterHavuzu.Count; i++)
                AdayEkle(d.karakterHavuzu[i], gun, adaylar, eklenenler);
        }

        // MOD NPC'LERI: MadModder paketlerinden gelen ozel NPC'ler de caddede yurur!
        List<NPCKimligi> modNpcler = ModExpandedLoader.GetModNpcKimlikleri();
        for (int i = 0; i < modNpcler.Count; i++)
            AdayEkle(modNpcler[i], gun, adaylar, eklenenler);

        if (adaylar.Count == 0) return null;
        return adaylar[Random.Range(0, adaylar.Count)];
    }

    private void AdayEkle(NPCKimligi k, int gun, List<NPCKimligi> adaylar, HashSet<string> eklenenler)
    {
        if (k == null || string.IsNullOrWhiteSpace(k.musteriIsmi)) return;
        string ad = k.musteriIsmi.Trim();
        if (!eklenenler.Add(ad)) return;
        if (!k.BuGunGelebilirMi(gun)) return;
        if (SuAnSahnedeVarMi(ad)) return;
        adaylar.Add(k);
    }

    public bool SuAnSahnedeVarMi(string npcIsmi)
    {
        if (string.IsNullOrWhiteSpace(npcIsmi)) return false;

        for (int i = 0; i < aktifYuruyenler.Count; i++)
        {
            if (aktifYuruyenler[i] != null && aktifYuruyenler[i].Kimlik != null &&
                string.Equals(aktifYuruyenler[i].Kimlik.musteriIsmi, npcIsmi, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        if (CustomerSpawner.Instance != null && CustomerSpawner.Instance.aktifMusteriler != null)
        {
            for (int i = 0; i < CustomerSpawner.Instance.aktifMusteriler.Count; i++)
            {
                CustomerController c = CustomerSpawner.Instance.aktifMusteriler[i];
                if (c != null && c.SecilenKimlik != null &&
                    string.Equals(c.SecilenKimlik.musteriIsmi, npcIsmi, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
        }

        return false;
    }

    public void NpcKutuphaneyeGirdi(NPCKimligi kimlik)
    {
        if (kimlik == null) return;
        DevLog.Info("[CADDE -> KUTUPHANE] " + kimlik.musteriIsmi + " caddeden kutuphaneye girdi.");
        if (BinaGecisYoneticisi.Instance != null && BinaGecisYoneticisi.Instance.DisDunyadaMi && ToastNotification.Instance != null)
            ToastNotification.Instance.Show(kimlik.musteriIsmi + " kütüphaneye girdi.", 2f);
    }

    private void HandleNpcTamamlandi(CaddeNpcController npc)
    {
        aktifYuruyenler.Remove(npc);
    }

    public void TumCaddeNpcleriniTemizle()
    {
        for (int i = aktifYuruyenler.Count - 1; i >= 0; i--)
        {
            if (aktifYuruyenler[i] != null) Destroy(aktifYuruyenler[i].gameObject);
        }
        aktifYuruyenler.Clear();
        spawnSayaci = 0f;
    }
}
