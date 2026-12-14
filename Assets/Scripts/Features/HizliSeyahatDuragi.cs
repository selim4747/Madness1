// HizliSeyahatSistemi.cs — 512x512 -> 2000x2000 harita icin ucretli (Egca) hizli seyahat duraklari (SaveSlot)
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using System;
using System.Collections.Generic;

public class HizliSeyahatDuragi : MonoBehaviour
{
    [Header("Durak Bilgisi")]
    [SerializeField] private string durakId = "durak_kutuphane";
    [SerializeField] private string durakAdi = "Kütüphane Önü";
    [SerializeField] private Transform varisNoktasi;
    [SerializeField] private int seyahatUcretiEgca = 15;
    [SerializeField] private bool baslangictaAcik = false;

    public string DurakId => durakId;
    public string DurakAdi => durakAdi;
    public Vector3 VarisPozisyonu => varisNoktasi != null ? varisNoktasi.position : transform.position;
    public int SeyahatUcretiEgca => seyahatUcretiEgca;
    public bool BaslangictaAcik => baslangictaAcik;

    private void Start()
    {
        if (HizliSeyahatYoneticisi.Instance != null)
            HizliSeyahatYoneticisi.Instance.DurakKaydet(this);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") && HizliSeyahatYoneticisi.Instance != null)
            HizliSeyahatYoneticisi.Instance.DuragiKesfet(durakId);
    }
}
