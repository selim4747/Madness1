// CaddeNpcVeRutinSistemi.cs — 6 gunluk hafta takvimi + 256x512 caddede baslangictan sona yuruyen ozel NPC rutinleri
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using UnityEngine.AI;
using System;
using System.Collections.Generic;
using Random = UnityEngine.Random;

/// <summary>1 hafta = 6 gun takvim yardimcisi (haftalik zorunlu ritim/hava durumu yok).</summary>
public static class TakvimYardimcisi
{
    public const int HaftaGunSayisi = 6;

    /// <summary>1..6 arasi haftanin gununu doner.</summary>
    public static int HaftaninGunu(int toplamGun)
    {
        if (toplamGun < 1) return 1;
        return ((toplamGun - 1) % HaftaGunSayisi) + 1;
    }

    /// <summary>Kacinci haftada olundugunu doner (1'den baslar).</summary>
    public static int HaftaNumarasi(int toplamGun)
    {
        if (toplamGun < 1) return 1;
        return ((toplamGun - 1) / HaftaGunSayisi) + 1;
    }
}

/// <summary>Haritada NPC'lerin ugrayabilecegi rutin noktasi (kutuphane dis kapisi, park banki, mod binasi onunde vb.).</summary>
public class RutinDurakNoktasi : MonoBehaviour
{
    [SerializeField] private string durakId = "kutuphane_on_kapi";
    [SerializeField] private bool kutuphaneGirisiMi = false;
    [SerializeField] private float minBeklemeSaniye = 3f;
    [SerializeField] private float maxBeklemeSaniye = 8f;

    public string DurakId => durakId;
    public bool KutuphaneGirisiMi => kutuphaneGirisiMi;
    public float RastgeleBeklemeSuresi() => Random.Range(minBeklemeSaniye, Mathf.Max(minBeklemeSaniye, maxBeklemeSaniye));
}

/// <summary>Caddede baslangictan sona yuruyen tekil ozel NPC'nin yapay zekasi.</summary>
public class CaddeNpcController : MonoBehaviour, ISohbetHedefi, ISohbetDuraklatilabilir
{
    private enum Durum { Yuruyor, DuraktaBekliyor, Bitti }

    [SerializeField] private SpriteRenderer bodyRenderer;

    public NPCKimligi Kimlik { get; private set; }
    public Transform SohbetTransformuAl() => transform;

    private NavMeshAgent agent;
    private readonly Queue<Vector3> rotaKuyrugu = new Queue<Vector3>();
    private RutinDurakNoktasi hedeflenenDurak;
    private bool kutuphaneyeGirecekMi;
    private Transform kutuphaneKapiNoktasi;
    private Durum durum = Durum.Yuruyor;
    private float beklemeSayaci;
    private bool sohbetDuraklatildi;
    private bool sohbetBitti;
    private float sohbetSayaci;
    private Vector3 aktifHedef;

    public event Action<CaddeNpcController> OnCaddeTamamlandi;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            agent.updateRotation = false;
            agent.updateUpAxis = false;
        }
        if (bodyRenderer == null) bodyRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    public void Baslat(NPCKimligi kimlik, List<Vector3> yolNoktalari, RutinDurakNoktasi araDurak, bool kutuphaneyeGir, Transform kutuphaneKapi)
    {
        Kimlik = kimlik;
        hedeflenenDurak = araDurak;
        kutuphaneyeGirecekMi = kutuphaneyeGir;
        kutuphaneKapiNoktasi = kutuphaneKapi;

        if (bodyRenderer != null && kimlik != null && kimlik.tisortSprite != null)
            bodyRenderer.sprite = kimlik.tisortSprite;

        rotaKuyrugu.Clear();
        if (yolNoktalari != null)
        {
            for (int i = 0; i < yolNoktalari.Count; i++)
                rotaKuyrugu.Enqueue(yolNoktalari[i]);
        }

        SiradakiHedefeGit();
    }

    private void Update()
    {
        if (durum == Durum.Bitti) return;

        if (GameManager.Instance != null && GameManager.Instance.CurrentPhase != GamePhase.Day)
        {
            Tamamla();
            return;
        }

        if (sohbetDuraklatildi)
        {
            sohbetSayaci -= Time.deltaTime;
            if (sohbetBitti && sohbetSayaci <= 0f)
            {
                sohbetDuraklatildi = false;
                if (agent != null && agent.isActiveAndEnabled)
                {
                    agent.isStopped = false;
                    agent.SetDestination(aktifHedef);
                }
            }
            return;
        }

        if (durum == Durum.DuraktaBekliyor)
        {
            beklemeSayaci -= Time.deltaTime;
            if (beklemeSayaci <= 0f)
            {
                durum = Durum.Yuruyor;
                SiradakiHedefeGit();
            }
            return;
        }

        if (agent == null || !agent.isActiveAndEnabled || agent.pathPending) return;

        if (bodyRenderer != null && Mathf.Abs(agent.velocity.x) > 0.05f)
            bodyRenderer.flipX = agent.velocity.x < 0f;

        if (agent.pathStatus != NavMeshPathStatus.PathInvalid &&
            agent.remainingDistance <= agent.stoppingDistance + 0.2f)
        {
            if (kutuphaneyeGirecekMi && kutuphaneKapiNoktasi != null &&
                Vector2.Distance(transform.position, kutuphaneKapiNoktasi.position) <= 1.5f)
            {
                // Kutuphane dis kapisina vardi -> iceride musteri olarak devam etsin
                kutuphaneyeGirecekMi = false;
                if (CaddeNpcYoneticisi.Instance != null)
                    CaddeNpcYoneticisi.Instance.NpcKutuphaneyeGirdi(Kimlik);
                Tamamla();
                return;
            }

            if (hedeflenenDurak != null &&
                Vector2.Distance(transform.position, hedeflenenDurak.transform.position) <= 1.5f)
            {
                durum = Durum.DuraktaBekliyor;
                beklemeSayaci = hedeflenenDurak.RastgeleBeklemeSuresi();
                hedeflenenDurak = null;
                return;
            }

            SiradakiHedefeGit();
        }
    }

    private void SiradakiHedefeGit()
    {
        if (rotaKuyrugu.Count == 0)
        {
            Tamamla();
            return;
        }

        aktifHedef = rotaKuyrugu.Dequeue();
        if (agent != null && agent.isActiveAndEnabled)
        {
            if (!agent.isOnNavMesh && NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                agent.Warp(hit.position);
            agent.isStopped = false;
            agent.SetDestination(aktifHedef);
        }
    }

    private void Tamamla()
    {
        if (durum == Durum.Bitti) return;
        durum = Durum.Bitti;
        OnCaddeTamamlandi?.Invoke(this);
        Destroy(gameObject);
    }

    public void SohbetIcinDuraklat(float minimumSure = 2f)
    {
        sohbetDuraklatildi = true;
        sohbetBitti = false;
        sohbetSayaci = Mathf.Max(sohbetSayaci, minimumSure);
        if (agent != null && agent.isActiveAndEnabled) agent.isStopped = true;
    }

    public void SohbetiBitir()
    {
        if (!sohbetDuraklatildi) return;
        sohbetBitti = true;
    }

    public void SohbetEt()
    {
        if (Kimlik == null || SamimiyetVeBilgiYoneticisi.Instance == null) return;
        GunlukKonusmaSonucu sonuc = SamimiyetVeBilgiYoneticisi.Instance.KonusmaBaslat(Kimlik.musteriIsmi);
        if (sonuc == null || DialogueBox.Instance == null) return;

        List<DialogueLine> satirlar = new List<DialogueLine>();
        if (sonuc.tip == KonusmaSonucTipi.SiraliOlay && sonuc.siraliOlay != null && sonuc.siraliOlay.satirlar != null)
        {
            for (int i = 0; i < sonuc.siraliOlay.satirlar.Count; i++)
                satirlar.Add(new DialogueLine
                {
                    speakerName = Kimlik.musteriIsmi,
                    text = sonuc.siraliOlay.satirlar[i],
                    konusanCinsiyeti = Kimlik.cinsiyet,
                    konusanYasGrubu = Kimlik.GetYasGrubu()
                });
        }
        else if (!string.IsNullOrWhiteSpace(sonuc.tekSatirMetin))
        {
            satirlar.Add(new DialogueLine
            {
                speakerName = Kimlik.musteriIsmi,
                text = sonuc.tekSatirMetin,
                konusanCinsiyeti = Kimlik.cinsiyet,
                konusanYasGrubu = Kimlik.GetYasGrubu()
            });
        }

        if (satirlar.Count > 0) DialogueBox.Instance.Show(satirlar);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") && PlayerInteraction.Instance != null)
            PlayerInteraction.Instance.RegisterChatTarget(this);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player") && PlayerInteraction.Instance != null)
            PlayerInteraction.Instance.UnregisterChatTarget(this);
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

        for (int h = 0; h < npcHavuzlari.Count; h++)
        {
            CustomerData d = npcHavuzlari[h];
            if (d == null || d.karakterHavuzu == null) continue;
            for (int i = 0; i < d.karakterHavuzu.Count; i++)
            {
                NPCKimligi k = d.karakterHavuzu[i];
                if (k == null || string.IsNullOrWhiteSpace(k.musteriIsmi)) continue;
                if (!k.BuGunGelebilirMi(gun)) continue;
                if (SuAnSahnedeVarMi(k.musteriIsmi)) continue;
                adaylar.Add(k);
            }
        }

        if (adaylar.Count == 0) return null;
        return adaylar[Random.Range(0, adaylar.Count)];
    }

    /// <summary>Ayni ozel karakterin ayni anda hem caddede hem kutuphanede klonu olusmasini engeller.</summary>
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
