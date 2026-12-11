// MahalleBinaSistemi.cs — 25. gun+ cevredeki 6 bina + kutuphane arka tarafi kesif ve dedikodu noktasi
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using System;
using System.Collections.Generic;
using Madness.Mods;

public enum BinaOdulTipi
{
    Altin = 0,
    CanYenile = 1,
    YarinYayinciIndirimi = 2,
    YarinTrendBaslat = 3,
    LoreNotu = 4
}

[Serializable]
public class BinaKesifGorevi
{
    public string binaId;
    public string dedikoduId;
    public string ipucuMetni;
    public bool tamamlandi;
}

/// <summary>
/// Sahnede tek bir obje uzerinde durur; aktif bina kesiflerini ve 25. gun+ mahalle akisini yonetir.
/// </summary>
public class MahalleBinaYoneticisi : MonoBehaviour
{
    public static MahalleBinaYoneticisi Instance { get; private set; }

    [Header("Acilma Kurali")]
    [SerializeField] private int acilmaGunu = 25;

    private readonly Dictionary<string, BinaKesifGorevi> aktifGorevler =
        new Dictionary<string, BinaKesifGorevi>(StringComparer.OrdinalIgnoreCase);

    public event Action<BinaKesifGorevi> OnKesifAcildi;
    public event Action<BinaKesifGorevi> OnKesifTamamlandi;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public bool MahalleAcikMi()
    {
        int gun = GameManager.Instance != null ? GameManager.Instance.CurrentDay : 1;
        return gun >= acilmaGunu;
    }

    public void BinaKesfiAc(string binaId, string dedikoduId, string ipucuMetni)
    {
        if (string.IsNullOrWhiteSpace(binaId)) return;

        BinaKesifGorevi gorev = new BinaKesifGorevi
        {
            binaId = binaId.Trim(),
            dedikoduId = dedikoduId ?? "",
            ipucuMetni = ipucuMetni ?? "",
            tamamlandi = false
        };

        aktifGorevler[gorev.binaId] = gorev;

        if (ToastNotification.Instance != null)
            ToastNotification.Instance.Show("Yeni Mahalle Ipuci (" + gorev.binaId + "): Oraya gidip bak!", 4f);

        if (OnKesifAcildi != null) OnKesifAcildi(gorev);
    }

    public bool BinadaAktifKesifVarMi(string binaId)
    {
        if (string.IsNullOrWhiteSpace(binaId)) return false;
        BinaKesifGorevi g;
        return aktifGorevler.TryGetValue(binaId.Trim(), out g) && g != null && !g.tamamlandi;
    }

    public BinaKesifGorevi KesfiTamamla(string binaId)
    {
        if (string.IsNullOrWhiteSpace(binaId)) return null;
        BinaKesifGorevi g;
        if (!aktifGorevler.TryGetValue(binaId.Trim(), out g) || g == null || g.tamamlandi)
            return null;

        g.tamamlandi = true;
        if (OnKesifTamamlandi != null) OnKesifTamamlandi(g);
        return g;
    }
}

/// <summary>
/// Kutuphane etrafindaki her bir binanin (veya arka taraf kapisinin) Trigger Collider objesine eklenir.
/// Ornek binaId'ler: "ArkaTaraf", "ZafkiRestoran", "GizeDukkan", "GalinLokanta", "YayineviDepo", "OkulOnu", "EskiEv"
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class MahalleBinaNoktasi : MonoBehaviour
{
    [Header("Bina Kimligi")]
    [SerializeField] private string binaId = "ArkaTaraf";
    [SerializeField] private string gorunenAd = "Kutuphane Arka Tarafi";

    [Header("Gorsel Isaret (opsiyonel)")]
    [Tooltip("Bu binada aktif dedikodu kesfi varken yanacak unlem/parilti objesi.")]
    [SerializeField] private GameObject kesifIsareti;

    [Header("Kesif Odulu")]
    [SerializeField] private BinaOdulTipi odulTipi = BinaOdulTipi.Altin;
    [SerializeField] private int odulMiktari = 120;
    [TextArea(2, 4)]
    [SerializeField] private string kesifSonucMetni = "Arka duvarin dibinde eski bir not ve biraz Egca buldun.";

    private bool oyuncuYakin;

    private void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    private void Update()
    {
        bool aktif = MahalleBinaYoneticisi.Instance != null &&
                     MahalleBinaYoneticisi.Instance.BinadaAktifKesifVarMi(binaId);

        if (kesifIsareti != null && kesifIsareti.activeSelf != aktif)
            kesifIsareti.SetActive(aktif);

        // Oyuncu yakindayken E tusuna basarsa (veya mobil butondan EtkilesimeGir cagirilirsa)
        if (oyuncuYakin && aktif && Input.GetKeyDown(KeyCode.E))
        {
            EtkilesimeGir();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        oyuncuYakin = true;

        if (MahalleBinaYoneticisi.Instance != null &&
            MahalleBinaYoneticisi.Instance.BinadaAktifKesifVarMi(binaId))
        {
            // Dokunmatik / mobil kolayligi: trigger'a girince dogrudan kesfi tamamlayabilirsin
            EtkilesimeGir();
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        oyuncuYakin = false;
    }

    public void EtkilesimeGir()
    {
        if (MahalleBinaYoneticisi.Instance == null) return;
        BinaKesifGorevi gorev = MahalleBinaYoneticisi.Instance.KesfiTamamla(binaId);
        if (gorev == null) return;

        OduluUygula();

        if (ToastNotification.Instance != null)
            ToastNotification.Instance.Show(gorunenAd + ": " + kesifSonucMetni, 4.5f);
    }

    private void OduluUygula()
    {
        switch (odulTipi)
        {
            case BinaOdulTipi.Altin:
                if (EconomyManager.Instance != null && odulMiktari > 0)
                    EconomyManager.Instance.AddGold(odulMiktari);
                break;

            case BinaOdulTipi.CanYenile:
                if (PlayerStats.Instance != null)
                    PlayerStats.Instance.Heal(Mathf.Max(1, odulMiktari));
                break;

            case BinaOdulTipi.YarinYayinciIndirimi:
                if (GunlukOlayYoneticisi.Instance != null)
                    GunlukOlayYoneticisi.Instance.YarinIcinOlayPlanla(GunlukOlayTipi.YayinciIndirimi);
                break;

            case BinaOdulTipi.YarinTrendBaslat:
                if (GunlukOlayYoneticisi.Instance != null)
                    GunlukOlayYoneticisi.Instance.YarinIcinOlayPlanla(GunlukOlayTipi.SehirdeTrend, odulMiktari);
                break;

            case BinaOdulTipi.LoreNotu:
                // Sadece kesifSonucMetni gosterilir
                break;
        }
    }
}
