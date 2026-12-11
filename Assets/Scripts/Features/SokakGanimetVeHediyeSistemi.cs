// SokakGanimetVeHediyeSistemi.cs — Toplanabilir sokak ganimetleri + Samimiyet > 10 Stardew tarzi hediye sistemi (SaveSlot)
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using System;
using System.Collections.Generic;
using Random = UnityEngine.Random;

public enum HediyeTepkiTipi
{
    Bayildi = 0,     // +5 samimiyet
    Sevdi = 1,       // +2 samimiyet
    Notr = 2,        // +1 samimiyet
    NefretEtti = 3,  // -3 samimiyet
    YetersizSamimiyet = 4,
    BugunVerildi = 5,
    EsyaYok = 6
}

/// <summary>Haritada sokaklara/arka bahceye konulan toplanabilir ganimet noktasi. Takasla satilmaz; hediye veya bulmaca/dedikoduda kullanilir.</summary>
[RequireComponent(typeof(Collider2D))]
public class SokakGanimetNoktasi : MonoBehaviour
{
    [Header("Kimlik & Ganimet")]
    [SerializeField] private string ganimetNoktaId = "ganimet_01";
    [SerializeField] private List<string> olasiEsyaIdleri = new List<string>();
    [Range(0f, 1f)] [SerializeField] private float gunlukCikmaSansi = 0.65f;
    [SerializeField] private SpriteRenderer gorselRenderer;

    private string bugunkiEsyaId = "";
    private bool toplanabilirMi = false;

    public string GanimetNoktaId => ganimetNoktaId;

    private void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
        if (gorselRenderer == null) gorselRenderer = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnDayChanged += HandleYeniGun;

        GunlukDurumuYenile();
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnDayChanged -= HandleYeniGun;
    }

    private void HandleYeniGun(int gun)
    {
        GunlukDurumuYenile();
    }

    public void GunlukDurumuYenile()
    {
        bool zatenToplandimi = SokakGanimetVeHediyeYoneticisi.Instance != null &&
                               SokakGanimetVeHediyeYoneticisi.Instance.BugunToplandimi(ganimetNoktaId);

        if (zatenToplandimi || olasiEsyaIdleri == null || olasiEsyaIdleri.Count == 0 || Random.value > gunlukCikmaSansi)
        {
            toplanabilirMi = false;
            bugunkiEsyaId = "";
            GorseliGuncelle();
            return;
        }

        bugunkiEsyaId = olasiEsyaIdleri[Random.Range(0, olasiEsyaIdleri.Count)];
        toplanabilirMi = !string.IsNullOrWhiteSpace(bugunkiEsyaId);
        GorseliGuncelle();
    }

    private void GorseliGuncelle()
    {
        if (gorselRenderer == null) return;
        gorselRenderer.enabled = toplanabilirMi;
        if (toplanabilirMi && EnvanterYoneticisi.Instance != null)
        {
            EnvanterEsyaData veri = EnvanterYoneticisi.Instance.VeriAl(bugunkiEsyaId);
            if (veri != null && veri.ikon != null) gorselRenderer.sprite = veri.ikon;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!toplanabilirMi || !other.CompareTag("Player")) return;
        Topla();
    }

    public bool Topla()
    {
        if (!toplanabilirMi || string.IsNullOrWhiteSpace(bugunkiEsyaId)) return false;
        if (EnvanterYoneticisi.Instance == null) return false;

        int sigmayan = EnvanterYoneticisi.Instance.EsyaEkle(bugunkiEsyaId, 1);
        if (sigmayan > 0)
        {
            if (ToastNotification.Instance != null) ToastNotification.Instance.Show("Envanter dolu! (24 slot)", 2.5f);
            return false;
        }

        toplanabilirMi = false;
        GorseliGuncelle();

        if (SokakGanimetVeHediyeYoneticisi.Instance != null)
            SokakGanimetVeHediyeYoneticisi.Instance.GanimetToplandiIsaretle(ganimetNoktaId);

        EnvanterEsyaData veri = EnvanterYoneticisi.Instance.VeriAl(bugunkiEsyaId);
        string ad = veri != null ? veri.esyaAdi : bugunkiEsyaId;
        if (ToastNotification.Instance != null) ToastNotification.Instance.Show("Sokaktan buldun: " + ad, 2.5f);
        return true;
    }
}

public class SokakGanimetVeHediyeYoneticisi : MonoBehaviour
{
    public static SokakGanimetVeHediyeYoneticisi Instance { get; private set; }

    public const int MinimumHediyeSamimiyeti = 11; // "samimiyet 10 ustu iken" (> 10)

    private readonly HashSet<string> bugunToplananGanimetler = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> bugunHediyeVerilenNpcler = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private int sonIslenenGun = -1;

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

    private void HandleYeniGun(int gun)
    {
        if (gun == sonIslenenGun) return;
        sonIslenenGun = gun;
        bugunToplananGanimetler.Clear();
        bugunHediyeVerilenNpcler.Clear();
    }

    public bool BugunToplandimi(string ganimetId)
    {
        return !string.IsNullOrWhiteSpace(ganimetId) && bugunToplananGanimetler.Contains(ganimetId.Trim());
    }

    public void GanimetToplandiIsaretle(string ganimetId)
    {
        if (!string.IsNullOrWhiteSpace(ganimetId))
            bugunToplananGanimetler.Add(ganimetId.Trim());
    }

    public bool HediyeVerilebilirMi(string npcIsmi)
    {
        if (string.IsNullOrWhiteSpace(npcIsmi) || SamimiyetVeBilgiYoneticisi.Instance == null) return false;
        if (SamimiyetVeBilgiYoneticisi.Instance.SamimiyetAl(npcIsmi) < MinimumHediyeSamimiyeti) return false;
        return !bugunHediyeVerilenNpcler.Contains(npcIsmi.Trim());
    }

    /// <summary>Samimiyeti 10'dan buyuk NPC'ye envanterden 1 esya hediye eder (Stardew tarzi sevdigi/nefret ettigi tepkileri).</summary>
    public HediyeTepkiTipi HediyeVer(string npcIsmi, string esyaId)
    {
        if (string.IsNullOrWhiteSpace(npcIsmi) || string.IsNullOrWhiteSpace(esyaId)) return HediyeTepkiTipi.EsyaYok;
        if (SamimiyetVeBilgiYoneticisi.Instance == null || EnvanterYoneticisi.Instance == null) return HediyeTepkiTipi.EsyaYok;

        string temizNpc = npcIsmi.Trim();
        string temizEsya = esyaId.Trim();

        int mevcutSamimiyet = SamimiyetVeBilgiYoneticisi.Instance.SamimiyetAl(temizNpc);
        if (mevcutSamimiyet < MinimumHediyeSamimiyeti)
        {
            if (ToastNotification.Instance != null)
                ToastNotification.Instance.Show("Hediye vermek için " + temizNpc + " ile samimiyetin 10'un üstünde olmalı!", 3f);
            return HediyeTepkiTipi.YetersizSamimiyet;
        }

        if (bugunHediyeVerilenNpcler.Contains(temizNpc))
        {
            if (ToastNotification.Instance != null)
                ToastNotification.Instance.Show(temizNpc + " bugün zaten bir hediye aldı.", 2.5f);
            return HediyeTepkiTipi.BugunVerildi;
        }

        if (!EnvanterYoneticisi.Instance.EsyaCikar(temizEsya, 1))
            return HediyeTepkiTipi.EsyaYok;

        bugunHediyeVerilenNpcler.Add(temizNpc);

        NPCKimligi kimlik = SamimiyetVeBilgiYoneticisi.Instance.VeriAl(temizNpc);
        HediyeTepkiTipi tepki = kimlik != null ? kimlik.EsyaHediyeTepkisiAl(temizEsya) : HediyeTepkiTipi.Notr;

        int puan = 1;
        string mesaj = temizNpc + ": 'Teşekkürler, düşünceli bir hediye.' (+1 Samimiyet)";

        switch (tepki)
        {
            case HediyeTepkiTipi.Bayildi:
                puan = 5;
                mesaj = temizNpc + ": 'Bunu nereden buldun?! Bayıldım!' (+5 Samimiyet)";
                break;
            case HediyeTepkiTipi.Sevdi:
                puan = 2;
                mesaj = temizNpc + ": 'Çok hoşuma gitti, sağ ol!' (+2 Samimiyet)";
                break;
            case HediyeTepkiTipi.NefretEtti:
                puan = -3;
                mesaj = temizNpc + ": 'Bundan hiç hoşlanmam... Ciddi misin?' (-3 Samimiyet)";
                break;
        }

        SamimiyetVeBilgiYoneticisi.Instance.SamimiyetDegistir(temizNpc, puan);
        if (ToastNotification.Instance != null) ToastNotification.Instance.Show(mesaj, 3.5f);
        return tepki;
    }

    /// <summary>Bulmaca veya dedikodu gorevleri icin envanterden esya teslim alir (takas/satis degil).</summary>
    public bool GorevEsyasiTeslimEt(string esyaId, int adet = 1)
    {
        if (EnvanterYoneticisi.Instance == null) return false;
        return EnvanterYoneticisi.Instance.EsyaCikar(esyaId, adet);
    }

    // ── Slot bazli SaveSystem koprusu ──

    public void Sifirla()
    {
        bugunToplananGanimetler.Clear();
        bugunHediyeVerilenNpcler.Clear();
        sonIslenenGun = -1;
    }

    public void ApplySave(SaveData data)
    {
        Sifirla();
        if (data == null) return;
        sonIslenenGun = data.sonGanimetHediyeGunu;
        if (data.bugunToplananGanimetIdleri != null)
            for (int i = 0; i < data.bugunToplananGanimetIdleri.Count; i++)
                bugunToplananGanimetler.Add(data.bugunToplananGanimetIdleri[i]);
        if (data.bugunHediyeVerilenNpcler != null)
            for (int i = 0; i < data.bugunHediyeVerilenNpcler.Count; i++)
                bugunHediyeVerilenNpcler.Add(data.bugunHediyeVerilenNpcler[i]);
    }

    public void WriteToSave(SaveData data)
    {
        if (data == null) return;
        data.sonGanimetHediyeGunu = sonIslenenGun;
        data.bugunToplananGanimetIdleri = new List<string>(bugunToplananGanimetler);
        data.bugunHediyeVerilenNpcler = new List<string>(bugunHediyeVerilenNpcler);
    }
}
