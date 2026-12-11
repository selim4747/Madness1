// MahalleBinaNoktasi.cs — Mahalle binalarindaki kesif tetik noktasi
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class MahalleBinaNoktasi : MonoBehaviour
{
    [Header("Bina Kimligi")]
    [SerializeField] private string binaId = "ArkaTaraf";
    [SerializeField] private string gorunenAd = "Kütüphane Arka Tarafı";

    [Header("Gorsel Isaret (opsiyonel)")]
    [Tooltip("Bu binada aktif dedikodu kesfi varken yanacak unlem/parilti objesi.")]
    [SerializeField] private GameObject kesifIsareti;

    [Header("Kesif Odulu")]
    [SerializeField] private BinaOdulTipi odulTipi = BinaOdulTipi.Altin;
    [SerializeField] private int odulMiktari = 120;
    [TextArea(2, 4)]
    [SerializeField] private string kesifSonucMetni = "Arka duvarın dibinde eski bir not ve biraz Egça buldun.";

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
                break;
        }
    }
}
