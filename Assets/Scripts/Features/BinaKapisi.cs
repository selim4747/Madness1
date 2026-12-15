using UnityEngine;

public enum BinaKapiGecisModu
{
    Teleport = 0,
    SceneGec = 1,
    OncekiSceneDon = 2
}

[RequireComponent(typeof(Collider2D))]
public class BinaKapisi : MonoBehaviour
{
    [Header("Mevcut teleport hedefi")]
    [SerializeField] private Transform hedefNokta;
    [SerializeField] private string hedefBinaId = BinaGecisYoneticisi.KutuphaneId;
    [SerializeField] private int hedefKatIndex = 0;

    [Header("Ayrı Scene geçişi")]
    [Tooltip("Teleport mevcut sahne içi davranışı korur. SceneGec hedef lokasyon Scene'ini açar; OncekiSceneDon son giriş kapısına döner.")]
    [SerializeField] private BinaKapiGecisModu gecisModu = BinaKapiGecisModu.Teleport;
    [SerializeField] private string hedefSceneAdi = "";
    [SerializeField] private string hedefSpawnId = "giris";
    [Tooltip("Bu kapıdan çıkıldığında geri dönülecek kaynak Scene'deki SceneSpawnPoint ID'si.")]
    [SerializeField] private string donusSpawnId = "";
    [Tooltip("Scene mod AssetBundle içindeyse, mod manifest ID'si. Boşsa Build Settings Scene'i kullanılır.")]
    [SerializeField] private string hedefModId = "";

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
    public BinaKapiGecisModu GecisModu => gecisModu;

    private void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    /// <summary>Eski sahne içi teleport akışıyla geriye dönük uyumluluk.</summary>
    public void KapiyiYapilandir(Transform hedef, string binaId, int katIndex, bool kilitli, string mesaj = "Kapı kilitli.", bool geceKilit = true)
    {
        gecisModu = BinaKapiGecisModu.Teleport;
        hedefSceneAdi = "";
        hedefSpawnId = "giris";
        donusSpawnId = "";
        hedefModId = "";
        hedefNokta = hedef;
        hedefBinaId = binaId;
        hedefKatIndex = katIndex;
        kilitliMi = kilitli;
        kilitMesaji = mesaj;
        geceKilitliMi = geceKilit;
    }

    /// <summary>Bir bina dış kapısını ayrı Scene girişine bağlar.</summary>
    public void KapiyiSahneyeYapilandir(
        string sceneAdi,
        string girisSpawnId,
        string disDonusSpawnId,
        string binaId,
        string modId = "",
        bool kilitli = false,
        string mesaj = "Kapı kilitli.",
        bool geceKilit = true)
    {
        gecisModu = BinaKapiGecisModu.SceneGec;
        hedefNokta = null;
        hedefSceneAdi = sceneAdi ?? "";
        hedefSpawnId = string.IsNullOrWhiteSpace(girisSpawnId) ? "giris" : girisSpawnId.Trim();
        donusSpawnId = disDonusSpawnId ?? "";
        hedefModId = modId ?? "";
        hedefBinaId = binaId;
        hedefKatIndex = 0;
        kilitliMi = kilitli;
        kilitMesaji = mesaj;
        geceKilitliMi = geceKilit;
    }

    /// <summary>İç mekân çıkış kapısını son girilen lokasyona dönecek şekilde ayarlar.</summary>
    public void KapiyiOncekiSceneDonusuneYapilandir(string hedefBina = BinaGecisYoneticisi.DisDunyaId, bool geceKilit = true)
    {
        gecisModu = BinaKapiGecisModu.OncekiSceneDon;
        hedefNokta = null;
        hedefSceneAdi = "";
        hedefSpawnId = "";
        hedefModId = "";
        hedefBinaId = hedefBina;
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

        BinaGecisYoneticisi yonetici = BinaGecisYoneticisi.Instance;
        if (yonetici == null) return false;

        if (gecisModu == BinaKapiGecisModu.SceneGec)
        {
            return yonetici.SahneGecisiYap(
                hedefSceneAdi,
                hedefSpawnId,
                hedefBinaId,
                donusSpawnId,
                hedefModId,
                geceKilitliMi,
                kameraSiniriUygula,
                hedefMinBounds,
                hedefMaxBounds);
        }

        if (gecisModu == BinaKapiGecisModu.OncekiSceneDon)
        {
            return yonetici.OncekiSahneyeDon(
                hedefBinaId,
                geceKilitliMi,
                kameraSiniriUygula,
                hedefMinBounds,
                hedefMaxBounds);
        }

        if (hedefNokta == null) return false;
        return yonetici.GecisYap(
            hedefNokta.position,
            hedefBinaId,
            hedefKatIndex,
            kameraSiniriUygula,
            hedefMinBounds,
            hedefMaxBounds,
            geceKilitliMi);
    }
}
