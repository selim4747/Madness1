using UnityEngine;
using Madness.Mods;
using System;
using System.Collections.Generic;

public class HeykelKaidesi : MonoBehaviour
{
    [Header("Kaide Kimligi")]
    [SerializeField] private string kaideId = "kaide_01";
    [SerializeField] private int acilisFiyati = 450;

    [Header("Gorseller")]
    [Tooltip("Kaide acilinca gorunur olacak kok obje (bos birakilirsa bu GameObject).")]
    [SerializeField] private GameObject kaideGorselKoku;
    [Tooltip("Atanan heykelin sprite'inin cizilecegi SpriteRenderer.")]
    [SerializeField] private SpriteRenderer heykelRenderer;

    public string KaideId => kaideId;
    public int AcilisFiyati => acilisFiyati;
    public bool AcikMi { get; private set; }
    public string AtananHeykelId { get; private set; } = "";

    private void Start()
    {
        if (HeykelYoneticisi.Instance != null)
            HeykelYoneticisi.Instance.KaideKaydet(this);
        GorseliGuncelle();
    }

    public void DurumuUygula(bool acik, string heykelId)
    {
        AcikMi = acik;
        AtananHeykelId = heykelId ?? "";
        GorseliGuncelle();
    }

    public void GorseliGuncelle()
    {
        if (kaideGorselKoku != null)
            kaideGorselKoku.SetActive(AcikMi);

        if (heykelRenderer != null)
        {
            HeykelVerisi veri = (!string.IsNullOrWhiteSpace(AtananHeykelId) && HeykelYoneticisi.Instance != null)
                ? HeykelYoneticisi.Instance.HeykelVerisiAl(AtananHeykelId)
                : null;
            heykelRenderer.sprite = veri != null ? veri.gorsel : null;
            heykelRenderer.enabled = AcikMi && heykelRenderer.sprite != null;
        }
    }
}
