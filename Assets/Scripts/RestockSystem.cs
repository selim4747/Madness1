// RestockSystem.cs — Toplu restock + Tur bazli siparis + Yayıncı Indirimi / Heykel bonusu + Afor destegi
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;

public class RestockSystem : MonoBehaviour
{
    public static RestockSystem Instance { get; private set; }

    [Header("Paket")]
    [SerializeField] private int packagePrice = 150;
    [SerializeField] private int copiesPerPackage = 10;

    [Header("Tur Bazli Siparis")]
    [Tooltip("Tur secerek siparis verilirken kopya basi fiyat carpani (toptan pakete gore biraz daha pahali).")]
    [SerializeField] private float turBazliFiyatCarpani = 1.35f;

    public int PackagePrice { get { return GuncelPaketFiyati(); } }
    public int CopiesPerPackage { get { return copiesPerPackage; } }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public int GuncelPaketFiyati()
    {
        float fiyat = packagePrice;
        if (GunlukOlayYoneticisi.Instance != null)
            fiyat *= GunlukOlayYoneticisi.Instance.StokMaliyetCarpaniAl();
        if (HeykelYoneticisi.Instance != null)
            fiyat *= HeykelYoneticisi.Instance.StokMaliyetCarpaniAl();
        return Mathf.Max(1, Mathf.RoundToInt(fiyat));
    }

    public int TurBazliSiparisFiyati(int adet = 10)
    {
        float birim = (float)packagePrice / Mathf.Max(1, copiesPerPackage);
        float fiyat = birim * Mathf.Max(1, adet) * turBazliFiyatCarpani;
        if (GunlukOlayYoneticisi.Instance != null)
            fiyat *= GunlukOlayYoneticisi.Instance.StokMaliyetCarpaniAl();
        if (HeykelYoneticisi.Instance != null)
            fiyat *= HeykelYoneticisi.Instance.StokMaliyetCarpaniAl();
        return Mathf.Max(1, Mathf.RoundToInt(fiyat));
    }

    /// <summary>Market UI'daki "Stok Al" butonundan cagrilir.</summary>
    public bool TryPurchase()
    {
        int fiyat = GuncelPaketFiyati();
        if (EconomyManager.Instance == null || !EconomyManager.Instance.TrySpendGold(fiyat))
        {
            if (ToastNotification.Instance != null) ToastNotification.Instance.Show("Yeterli paran yok.", 2.5f);
            return false;
        }

        GrantPackage();
        if (AudioManager.Instance != null) AudioManager.Instance.PlayPurchase();
        return true;
    }

    /// <summary>Secilen tur (yerlesik veya modla eklenen) icin hedefli stok siparisi verir.</summary>
    public bool TryTurBazliSiparis(string turId, int adet = 10)
    {
        if (string.IsNullOrWhiteSpace(turId) || ShopManager.Instance == null) return false;
        if (!ShopManager.Instance.TurIcinAcikRafVarMi(turId))
        {
            if (ToastNotification.Instance != null)
                ToastNotification.Instance.Show(KitapTuruKayitDefteri.GorunenAdAl(turId) + " türünde açık rafın yok.", 3f);
            return false;
        }

        int fiyat = TurBazliSiparisFiyati(adet);
        if (EconomyManager.Instance == null || !EconomyManager.Instance.TrySpendGold(fiyat))
        {
            if (ToastNotification.Instance != null) ToastNotification.Instance.Show("Yeterli paran yok.", 2.5f);
            return false;
        }

        int eklenen = ShopManager.Instance.TurBazliStokEkle(turId, adet);
        if (AudioManager.Instance != null) AudioManager.Instance.PlayPurchase();
        if (ToastNotification.Instance != null)
            ToastNotification.Instance.Show(KitapTuruKayitDefteri.GorunenAdAl(turId) + " türüne +" + eklenen + " kitap eklendi!", 3f);
        return eklenen > 0;
    }

    public bool TryTurBazliSiparis(KitapTuru tur, int adet = 10)
    {
        return TryTurBazliSiparis(tur.ToString(), adet);
    }

    /// <summary>Afor Kademe 2 tarafindan SendMessage ile cagrilir: en bos rafa ucretsiz 1 kopya destek atar.</summary>
    public void AutoRestockOne()
    {
        if (ShopManager.Instance != null)
            ShopManager.Instance.OtomatikBosRafDoldur(1);
    }

    /// <summary>Odullu reklam: para dusmeden bedava paket.</summary>
    public void ForceRestockPackage()
    {
        GrantPackage();
        if (ToastNotification.Instance != null) ToastNotification.Instance.Show("Bedava stok paketi eklendi!", 3f);
    }

    private void GrantPackage()
    {
        if (ShopManager.Instance != null)
            ShopManager.Instance.DistributeRandomCopies(copiesPerPackage);
    }
}
