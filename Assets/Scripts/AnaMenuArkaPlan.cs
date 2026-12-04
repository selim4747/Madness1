// AnaMenuArkaPlan.cs — Her giriste farkli ana menu arka plani secer (ust uste tekrar etmez)
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class AnaMenuArkaPlan : MonoBehaviour
{
    private const string SonIndexKey = "Madness.AnaMenu.SonArkaPlanIndex";

    [Header("Hedef (bos birakirsan bu objede otomatik arar)")]
    [SerializeField] private Image hedefImage;
    [SerializeField] private SpriteRenderer hedefSpriteRenderer;

    [Header("Arka Planlar (7 gorseli buraya surukle)")]
    [SerializeField] private Sprite[] arkaPlanlar;

    [Header("Secim Modu")]
    [Tooltip("Aciksa 1->2->...->7 sirayla doner. Kapaliysa rastgele secer ama sonuncuyu tekrar etmez.")]
    [SerializeField] private bool siraliGecis = false;

    private void Awake()
    {
        if (hedefImage == null) hedefImage = GetComponent<Image>();
        if (hedefSpriteRenderer == null) hedefSpriteRenderer = GetComponent<SpriteRenderer>();
        Uygula();
    }

    public void Uygula()
    {
        if (arkaPlanlar == null || arkaPlanlar.Length == 0) return;

        List<int> gecerliIndeksler = new List<int>();
        for (int i = 0; i < arkaPlanlar.Length; i++)
        {
            if (arkaPlanlar[i] != null) gecerliIndeksler.Add(i);
        }
        if (gecerliIndeksler.Count == 0) return;

        int sonIndex = PlayerPrefs.GetInt(SonIndexKey, -1);
        int secilenIndex;

        if (gecerliIndeksler.Count == 1)
        {
            secilenIndex = gecerliIndeksler[0];
        }
        else if (siraliGecis)
        {
            int pos = gecerliIndeksler.IndexOf(sonIndex);
            secilenIndex = gecerliIndeksler[(pos + 1) % gecerliIndeksler.Count];
        }
        else
        {
            List<int> adaylar = new List<int>(gecerliIndeksler);
            adaylar.Remove(sonIndex);
            secilenIndex = adaylar[Random.Range(0, adaylar.Count)];
        }

        PlayerPrefs.SetInt(SonIndexKey, secilenIndex);
        PlayerPrefs.Save();

        Sprite secilen = arkaPlanlar[secilenIndex];
        if (hedefImage != null) hedefImage.sprite = secilen;
        if (hedefSpriteRenderer != null) hedefSpriteRenderer.sprite = secilen;
    }
}
