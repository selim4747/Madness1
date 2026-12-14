using UnityEngine;
using System;
using System.Collections.Generic;
using Random = UnityEngine.Random;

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
