using UnityEngine;

[CreateAssetMenu(fileName = "YeniKitap", menuName = "Delilik/Kitap Verisi")]
public class BookData : ScriptableObject
{
    [Header("Temel Kimlik")]
    public string bookId = "B001";
    public string kitapAdi = "İsimsiz Kitap";
    public KitapTuru kitapTuru;

    [Tooltip("Modla eklenen ozel kitap turu kimligi. Bos birakilirsa yukaridaki yerlesik kitapTuru kullanilir.")]
    public string ozelTurId = "";

    [Header("Ekonomi & Sınıflandırma")]
    public Rarity nadirlik; // Oyunun kendi orijinal Rarity sistemine tam entegre
    public int fiyat = 50;
    public int shopNumber = 1;

    [Header("Görsel & Hikaye")]
    public Sprite bookCover;

    [TextArea(3, 5)]
    public string loreBilgisi = "Bu kitabın hikayesi henüz yazılmadı...";

    // ==========================================
    // MODERN ADAPTÖR (Tüm Sistemlere Kusursuz Veri Sağlar)
    // ==========================================

    public string displayName => kitapAdi;
    public string genre => AktifTurId();
    public Rarity rarity => nadirlik;
    public string loreSentence => loreBilgisi;
    public float temelFiyat => fiyat;

    /// <summary>Mod turu tanimliysa onu, yoksa yerlesik KitapTuru adini doner.</summary>
    public string AktifTurId()
    {
        return string.IsNullOrWhiteSpace(ozelTurId) ? kitapTuru.ToString() : ozelTurId.Trim();
    }

    public string TurGorunenAdi()
    {
        return KitapTuruKayitDefteri.GorunenAdAl(AktifTurId());
    }

    public int GetFinalPrice()
    {
        return fiyat;
    }

    public int GetShelfUnlockCost()
    {
        return 500;
    }
}
