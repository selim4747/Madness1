// BinaVeIcMekanSistemi.cs — Tek sahnede Dis Dunya <-> Ic Mekan Cebi gecisi, coklu kat ve Gece Kutuphane Kilidi
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using UnityEngine.AI;
using System;
using System.Collections;

public enum BolgeTuru
{
    DisDunya = 0,
    Kutuphane = 1,
    ArkaBahce = 2,
    ModBinasi = 3
}

public class BinaGecisYoneticisi : MonoBehaviour
{
    public static BinaGecisYoneticisi Instance { get; private set; }

    public const string DisDunyaId = "dis_dunya";
    public const string KutuphaneId = "kutuphane";
    public const string ArkaBahceId = "arka_bahce";

    [Header("Kutuphane Gece Savunma Donusu (Zorunlu)")]
    [Tooltip("Gece basladiginda oyuncu disaridaki haritadaysa otomatik isinlanacagi kutuphane ic noktasi.")]
    [SerializeField] private Transform kutuphaneGeceDonusNoktasi;
    [Tooltip("Boşsa mevcut sahne içi teleport kullanılır; doluysa kütüphane ayrı Scene olarak yüklenir.")]
    [SerializeField] private string kutuphaneSceneAdi = "";
    [SerializeField] private string kutuphaneSceneGirisSpawnId = "giris";
    [SerializeField] private string kutuphaneSceneDisDonusSpawnId = "kutuphane_dis";
    [SerializeField] private bool kutuphaneKameraSiniriKullan = false;
    [SerializeField] private Vector2 kutuphaneMinBounds = new Vector2(-20f, -20f);
    [SerializeField] private Vector2 kutuphaneMaxBounds = new Vector2(20f, 20f);

    [Header("Dis Dunya Varsayilan Kamera Sinirlari (512x512 -> 2000x2000)")]
    [SerializeField] private bool disDunyaKameraSiniriKullan = false;
    [SerializeField] private Vector2 disDunyaMinBounds = new Vector2(-16f, -16f);
    [SerializeField] private Vector2 disDunyaMaxBounds = new Vector2(16f, 16f);

    [Header("Gecis Korumasi")]
    [SerializeField] private float gecisBeklemeSuresi = 0.35f;

    public string AktifBinaId { get; private set; } = KutuphaneId;
    public int AktifKatIndex { get; private set; } = 0;
    public bool KutuphanedeMi => string.Equals(AktifBinaId, KutuphaneId, StringComparison.OrdinalIgnoreCase);
    public bool DisDunyadaMi => string.Equals(AktifBinaId, DisDunyaId, StringComparison.OrdinalIgnoreCase);

    public event Action<string, int> OnBolgeDegisti;

    private float sonGecisZamani = -10f;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnPhaseChanged += HandleFazDegisti;
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnPhaseChanged -= HandleFazDegisti;
    }

    private void HandleFazDegisti(GamePhase faz)
    {
        // GECE TAMAMEN KUTUPHANE KURALI: gece baslarken oyuncu disaridaysa otomatik kutuphaneye cekilir.
        if (faz == GamePhase.DayToNight || faz == GamePhase.Night)
        {
            if (!KutuphanedeMi)
                KutuphaneyeZorlaDon("Gece bastırdı — kütüphaneye döndün!");
        }
    }

    public bool GeceKilidiAktifMi()
    {
        if (GameManager.Instance == null) return false;
        GamePhase f = GameManager.Instance.CurrentPhase;
        return f == GamePhase.DayToNight || f == GamePhase.Night;
    }

    public void KutuphaneyeZorlaDon(string bildirimMesaji = null)
    {
        if (!string.IsNullOrWhiteSpace(kutuphaneSceneAdi))
        {
            string kaynakBinaId = string.IsNullOrWhiteSpace(AktifBinaId) ? DisDunyaId : AktifBinaId;
            bool basladi = BinaSahneGecisServisi.EnsureExists().TryEnterLocation(
                kutuphaneSceneAdi,
                kutuphaneSceneGirisSpawnId,
                KutuphaneId,
                kutuphaneSceneDisDonusSpawnId,
                kaynakBinaId,
                kameraSiniriUygula: kutuphaneKameraSiniriKullan,
                kameraMin: kutuphaneMinBounds,
                kameraMax: kutuphaneMaxBounds);
            if (ToastNotification.Instance != null)
            {
                if (basladi && !string.IsNullOrEmpty(bildirimMesaji))
                    ToastNotification.Instance.Show(bildirimMesaji, 3.5f);
                else if (!basladi)
                    ToastNotification.Instance.Show("Kütüphane Scene geçişi yapılandırılamadı.", 3.5f);
            }
            return;
        }

        Vector3 hedef = kutuphaneGeceDonusNoktasi != null ? kutuphaneGeceDonusNoktasi.position : Vector3.zero;
        OyuncuyuTasi(hedef, KutuphaneId, 0, kutuphaneKameraSiniriKullan, kutuphaneMinBounds, kutuphaneMaxBounds, gecisBeklemeAtla: true);
        if (!string.IsNullOrEmpty(bildirimMesaji) && ToastNotification.Instance != null)
            ToastNotification.Instance.Show(bildirimMesaji, 3.5f);
    }

    public bool GecisYap(
        Vector3 hedefKonum,
        string hedefBinaId,
        int hedefKatIndex,
        bool kameraSiniriUygula,
        Vector2 minBounds,
        Vector2 maxBounds,
        bool geceKilitliKapi = true)
    {
        if (Time.unscaledTime - sonGecisZamani < gecisBeklemeSuresi) return false;

        string temizHedef = string.IsNullOrWhiteSpace(hedefBinaId) ? DisDunyaId : hedefBinaId.Trim();
        bool hedefKutuphaneMi = string.Equals(temizHedef, KutuphaneId, StringComparison.OrdinalIgnoreCase);

        if (geceKilitliKapi && GeceKilidiAktifMi() && !hedefKutuphaneMi)
        {
            if (ToastNotification.Instance != null)
                ToastNotification.Instance.Show("Gece dışarı çıkılamaz — kütüphaneyi savun!", 2.5f);
            return false;
        }

        OyuncuyuTasi(hedefKonum, temizHedef, Mathf.Max(0, hedefKatIndex), kameraSiniriUygula, minBounds, maxBounds, gecisBeklemeAtla: false);
        return true;
    }

    /// <summary>Harita/bina kapılarından ayrı lokasyon Scene'ine geçiş.</summary>
    public bool SahneGecisiYap(
        string sceneAdi,
        string spawnId,
        string hedefBinaId,
        string donusSpawnId,
        string modId,
        bool geceKilitliKapi,
        bool kameraSiniriUygula,
        Vector2 minBounds,
        Vector2 maxBounds)
    {
        if (Time.unscaledTime - sonGecisZamani < gecisBeklemeSuresi) return false;

        string temizHedef = string.IsNullOrWhiteSpace(hedefBinaId) ? DisDunyaId : hedefBinaId.Trim();
        bool hedefKutuphaneMi = string.Equals(temizHedef, KutuphaneId, StringComparison.OrdinalIgnoreCase);
        if (geceKilitliKapi && GeceKilidiAktifMi() && !hedefKutuphaneMi)
        {
            if (ToastNotification.Instance != null)
                ToastNotification.Instance.Show("Gece dışarı çıkılamaz — kütüphaneyi savun!", 2.5f);
            return false;
        }

        bool basladi = BinaSahneGecisServisi.EnsureExists().TryEnterLocation(
            sceneAdi,
            spawnId,
            temizHedef,
            donusSpawnId,
            AktifBinaId,
            modId,
            kameraSiniriUygula,
            minBounds,
            maxBounds);
        if (basladi) sonGecisZamani = Time.unscaledTime;
        return basladi;
    }

    /// <summary>İç mekân çıkış kapısından, son giriş Scene'ine döner.</summary>
    public bool OncekiSahneyeDon(
        string hedefBinaId,
        bool geceKilitliKapi,
        bool kameraSiniriUygula,
        Vector2 minBounds,
        Vector2 maxBounds)
    {
        if (Time.unscaledTime - sonGecisZamani < gecisBeklemeSuresi) return false;

        string temizHedef = string.IsNullOrWhiteSpace(hedefBinaId) ? DisDunyaId : hedefBinaId.Trim();
        bool hedefKutuphaneMi = string.Equals(temizHedef, KutuphaneId, StringComparison.OrdinalIgnoreCase);
        if (geceKilitliKapi && GeceKilidiAktifMi() && !hedefKutuphaneMi)
        {
            if (ToastNotification.Instance != null)
                ToastNotification.Instance.Show("Gece dışarı çıkılamaz — kütüphaneyi savun!", 2.5f);
            return false;
        }

        bool basladi = BinaSahneGecisServisi.EnsureExists().TryReturnToPreviousLocation(
            temizHedef,
            kameraSiniriUygula,
            minBounds,
            maxBounds);
        if (basladi) sonGecisZamani = Time.unscaledTime;
        return basladi;
    }

    /// <summary>Scene geçişi tamamlanınca aktif bina/kat bilgisini ve dinleyicileri günceller.</summary>
    public void SahneKonumunuGuncelle(string binaId, int katIndex)
    {
        AktifBinaId = string.IsNullOrWhiteSpace(binaId) ? DisDunyaId : binaId.Trim();
        AktifKatIndex = Mathf.Max(0, katIndex);
        OnBolgeDegisti?.Invoke(AktifBinaId, AktifKatIndex);
    }

    public void DisDunyaSinirlariniGuncelle(Vector2 minBounds, Vector2 maxBounds)
    {
        disDunyaMinBounds = minBounds;
        disDunyaMaxBounds = maxBounds;
        disDunyaKameraSiniriKullan = true;
        if (DisDunyadaMi && CameraFollow.Instance != null)
            CameraFollow.Instance.SetBounds(disDunyaMinBounds, disDunyaMaxBounds);
    }

    private void OyuncuyuTasi(
        Vector3 hedefKonum,
        string hedefBinaId,
        int hedefKatIndex,
        bool kameraSiniriUygula,
        Vector2 minBounds,
        Vector2 maxBounds,
        bool gecisBeklemeAtla)
    {
        if (!gecisBeklemeAtla) sonGecisZamani = Time.unscaledTime;

        if (PlayerController.Instance != null)
        {
            PlayerController.Instance.Teleport(new Vector3(hedefKonum.x, hedefKonum.y, 0f));
        }
        else
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) p.transform.position = new Vector3(hedefKonum.x, hedefKonum.y, 0f);
        }

        AktifBinaId = hedefBinaId;
        AktifKatIndex = hedefKatIndex;

        if (CameraFollow.Instance != null)
        {
            if (kameraSiniriUygula)
                CameraFollow.Instance.SetBounds(minBounds, maxBounds);
            else if (DisDunyadaMi && disDunyaKameraSiniriKullan)
                CameraFollow.Instance.SetBounds(disDunyaMinBounds, disDunyaMaxBounds);
            else if (KutuphanedeMi && kutuphaneKameraSiniriKullan)
                CameraFollow.Instance.SetBounds(kutuphaneMinBounds, kutuphaneMaxBounds);
        }

        OnBolgeDegisti?.Invoke(AktifBinaId, AktifKatIndex);
    }

    /// <summary>NPC'leri de (NavMeshAgent.Warp ile) kapilardan veya merdivenlerden guvenle gecirir.</summary>
    public static void NpcIsinla(GameObject npcObj, Vector3 hedefKonum)
    {
        if (npcObj == null) return;
        Vector3 p = new Vector3(hedefKonum.x, hedefKonum.y, 0f);
        NavMeshAgent agent = npcObj.GetComponent<NavMeshAgent>();
        if (agent != null && agent.isActiveAndEnabled)
        {
            if (NavMesh.SamplePosition(p, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                agent.Warp(hit.position);
            else
                agent.Warp(p);
        }
        else
        {
            npcObj.transform.position = p;
        }
    }

    // ── Slot bazli SaveSystem koprusu ──

    public void Sifirla()
    {
        AktifBinaId = KutuphaneId;
        AktifKatIndex = 0;
    }

    public void ApplySave(SaveData data)
    {
        if (data == null) { Sifirla(); return; }
        AktifBinaId = string.IsNullOrWhiteSpace(data.aktifBinaId) ? KutuphaneId : data.aktifBinaId;
        AktifKatIndex = Mathf.Max(0, data.aktifKatIndex);
    }

    public void WriteToSave(SaveData data)
    {
        if (data == null) return;
        data.aktifBinaId = AktifBinaId;
        data.aktifKatIndex = AktifKatIndex;
    }
}

/// <summary>
/// Kutuphane on/arka kapisi, kat merdivenleri veya mod binalari icin evrensel kapi tetikleyicisi.
/// </summary>
