using UnityEngine;
using UnityEngine.AI;
using System;
using System.Collections;

[RequireComponent(typeof(Collider2D))]
public class BinaKapisi : MonoBehaviour
{
    [Header("Hedef")]
    [SerializeField] private Transform hedefNokta;
    [SerializeField] private string hedefBinaId = BinaGecisYoneticisi.KutuphaneId;
    [SerializeField] private int hedefKatIndex = 0;

    [Header("Kilit Kurallari")]
    [SerializeField] private bool kilitliMi = false;
    [SerializeField] private string kilitMesaji = "Kapı kilitli.";
    [SerializeField] private bool geceKilitliMi = true;
    [Tooltip("Aciksa oyuncu trigger alanina girince direkt gecer; kapaliysa sadece EtkilesimeGir() ile gecer.")]
    [SerializeField] private bool otomatikGecis = true;

    [Header("Kamera Sinirlari (Opsiyonel)")]
    [SerializeField] private bool kameraSiniriUygula = false;
    [SerializeField] private Vector2 hedefMinBounds = new Vector2(-20f, -20f);
    [SerializeField] private Vector2 hedefMaxBounds = new Vector2(20f, 20f);

    public bool KilitliMi => kilitliMi;

    private void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    public void KapiyiYapilandir(Transform hedef, string binaId, int katIndex, bool kilitli, string mesaj = "Kapı kilitli.", bool geceKilit = true)
    {
        hedefNokta = hedef;
        hedefBinaId = binaId;
        hedefKatIndex = katIndex;
        kilitliMi = kilitli;
        kilitMesaji = mesaj;
        geceKilitliMi = geceKilit;
    }

    public void KameraSiniriAyarla(Vector2 minB, Vector2 maxB)
    {
        kameraSiniriUygula = true;
        hedefMinBounds = minB;
        hedefMaxBounds = maxB;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!otomatikGecis || !other.CompareTag("Player")) return;
        EtkilesimeGir();
    }

    public bool EtkilesimeGir()
    {
        if (kilitliMi)
        {
            if (ToastNotification.Instance != null && !string.IsNullOrWhiteSpace(kilitMesaji))
                ToastNotification.Instance.Show(kilitMesaji, 2.5f);
            return false;
        }

        if (hedefNokta == null || BinaGecisYoneticisi.Instance == null) return false;

        return BinaGecisYoneticisi.Instance.GecisYap(
            hedefNokta.position,
            hedefBinaId,
            hedefKatIndex,
            kameraSiniriUygula,
            hedefMinBounds,
            hedefMaxBounds,
            geceKilitliMi);
    }
}
