// CustomerData.cs — Tek merkezli NPCKimligi: Kimlik + Zevkler + PC Arsivi + Dinamik Samimiyet + V2 Diyaloglar
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using System.Collections.Generic;
using System.Text;

[System.Serializable]
public class NPCKimligi
{
    [Header("Kimlik Bilgileri")]
    public string musteriIsmi = "İsimsiz Karakter";
    public Cinsiyet cinsiyet = Cinsiyet.Erkek;

    [Tooltip("SESLENDIRME icin: dogru yas grubunda 'blabla' sesi calinmasi icin kullanilir (bkz. GetYasGrubu).")]
    [Range(10, 90)]
    public int yas = 30;

    [Header("Lore & Arka Plan")]
    [TextArea(2, 4)]
    public string loreHikayesi = "Evrende sıradan bir vatandaş.";

    [Header("Kişisel Zevkler")]
    public List<KitapTuru> sevilenTurler = new List<KitapTuru>();

    [Tooltip("Bu karakterin HIC sevmedigi turler. Bu turdeki bir rafa gitmez — sevdigi tur yoksa direkt kasaya gider.")]
    public List<KitapTuru> sevmedigiTurler = new List<KitapTuru>();

    [Header("Kişilik (oyunu gercekten etkiler)")]
    [Tooltip("Sabir carpani. 1 = normal (30sn). 0.5 = cabuk sinirlenir (15sn). 2 = cok sabirli (60sn).")]
    [Range(0.2f, 3f)]
    public float sabirCarpani = 1f;

    [Tooltip("Odeme carpani. 1 = normal fiyat. 1.5 = comert, %50 fazla oder. 0.8 = pazarlikci, az oder.")]
    [Range(0.5f, 3f)]
    public float odemeCarpani = 1f;

    [Tooltip("Raftaki kitabi inceleme suresi carpani. 1 = normal (5sn). Buyuk = uzun uzun inceler.")]
    [Range(0.2f, 3f)]
    public float incelemeSuresiCarpani = 1f;

    [Header("Meslek / Detay (katalogda ve PC arsivinde gorunur)")]
    public string meslek = "";

    [Header("PC Arşivi & Bilgi Dosyası (V2)")]
    [Tooltip("PC Müşteri Arşivi'nde görünecek portre. Boşsa tişört/kıyafet görseli kullanılır.")]
    public Sprite portre;
    public string lakap = "";
    public string aileAdi = "";
    public List<string> akrabalar = new List<string>();
    [Tooltip("Boş bırakırsan yukarıdaki sevilen/sevilmeyen kitap türleri otomatik yazılır.")]
    public string kitapZevkiOzelNot = "";
    [TextArea(2, 4)]
    [Tooltip("Yeterli ipucu/olay açılınca PC'de ortaya çıkacak gizli gerçek kimlik.")]
    public string gercekKimlik = "";

    [Header("Dinamik Samimiyet Tavanı (V2)")]
    [Tooltip("Başlangıç maksimum samimiyet puanı (Örn: sıradan 25, Saek 40, Feil 60, ana karakter 100).")]
    public int baslangicMaxSamimiyet = 25;
    public List<SamimiyetTavanKurali> tavanGenislemeKurallari = new List<SamimiyetTavanKurali>();

    [Header("V2 Mağaza Diyalogları (10 Sıralı + 5 Genel + Sıkılma + Seçimli)")]
    public List<SiraliOlayBlogu> siraliOlaylar = new List<SiraliOlayBlogu>();
    [TextArea(2, 3)]
    [Tooltip("Boş bırakırsan aşağıdaki 'Özel Diyaloglar' listesi otomatik yedek olarak kullanılır.")]
    public List<string> genelSohbetler = new List<string>();
    [TextArea(1, 3)]
    public string sikilmaCumlesi = "Bugünlük bu kadar sohbet yeter, biraz kitaplara bakayım.";
    public List<SecimliOlayBlogu> tekSeferlikSecimliOlaylar = new List<SecimliOlayBlogu>();

    [Header("Diyaloglar (Eski Havuz / Yedek)")]
    [TextArea(2, 5)]
    public List<string> ozelDiyaloglar = new List<string>();

    [Header("Gorunum")]
    [Tooltip("Bu karaktere ozel tisort/kiyafet gorseli. Bos birakilirsa prefabin varsayilan tisortu kullanilir.")]
    public Sprite tisortSprite;

    [Header("Bahce Sosyallesmesi")]
    [Tooltip("Isaretliyse bu karakter %10 ihtimalle bahce masasina oturup sohbet edebilir. Isaretsizse hic bahceye gitmez.")]
    public bool sosyal = true;

    [Tooltip("SADECE bahce masasindayken kullanilir — normal magaza diyalogundan AYRI bir havuz.")]
    public List<BahceCumlesi> bahceDiyaloglari = new List<BahceCumlesi>();

    [Header("Gunluk Konusma Siniri")]
    [Tooltip("Bu karakterle gunde en fazla kac kere YENI bir laf duyabilirsin (0 = sinirsiz). Limit dolunca sadece kapanis lafi gelir.")]
    public int gunlukKonusmaLimiti = 3;

    [Header("OZEL GUN KARAKTERI (turist, gonderme karakterleri vs.)")]
    [Tooltip("ISARETSIZ: normal karakter, her gun gelebilir. ISARETLI: sadece asagida belirtilen gunlerde gelir.")]
    public bool ozelGunKarakteri = false;

    [Tooltip("Tam olarak bu gunlerde gelir (orn. 7, 24, 50). Bos birakabilirsin.")]
    public List<int> gorunecegiGunler = new List<int>();

    [Tooltip("Her KAC gunde bir gelsin (orn. 10 = her 10. gunde gelir). 0 = kullanma.")]
    public int herKacGundeBir = 0;

    [Tooltip("Bu gun araliginda gelebilir (orn. 30-40 arasi bir turist sezonu). Ikisi de 0 ise kullanilmaz.")]
    public int enErkenGun = 0;
    public int enGecGun = 0;

    [Header("Çoklu Kişilik (opsiyonel — ÇILGIN ÖZELLİK)")]
    [Tooltip("İşaretliyse, bu karakter bazı gelişlerinde TAMAMEN FARKLI bir isim/kişilikle gelebilir — aynı görsel, farklı isim ve farklı diyalog.")]
    public bool cokluKisilikliMi = false;

    [Tooltip("Her gelişinde, diğer kişiliğin ortaya çıkma ihtimali (0-1). Örn: 0.25 = 4 gelişten 1'inde diğer kişilikle gelir.")]
    [Range(0f, 1f)]
    public float digerKisilikIhtimali = 0.25f;

    [Tooltip("Diğer kişiliğin adı — bu aktifken müşteri bu isimle görünür/hitap edilir.")]
    public string digerKisilikIsmi = "";

    [TextArea(2, 5)]
    [Tooltip("Diğer kişilik aktifken kullanılacak diyaloglar — normal 'Özel Diyaloglar' YERİNE geçer.")]
    public List<string> digerKisilikDiyaloglari = new List<string>();

    public int GuncelMaxSamimiyetAl(int aktifGun)
    {
        int max = Mathf.Max(1, baslangicMaxSamimiyet);
        if (tavanGenislemeKurallari == null) return max;

        for (int i = 0; i < tavanGenislemeKurallari.Count; i++)
        {
            SamimiyetTavanKurali k = tavanGenislemeKurallari[i];
            if (k != null && aktifGun >= k.tetiklenmeGunu && k.yeniMaxSamimiyet > max)
                max = k.yeniMaxSamimiyet;
        }
        return max;
    }

    public Sprite PortreAl()
    {
        return portre != null ? portre : tisortSprite;
    }

    public string KitapZevkiMetniAl()
    {
        if (!string.IsNullOrWhiteSpace(kitapZevkiOzelNot))
            return kitapZevkiOzelNot;

        StringBuilder sb = new StringBuilder();
        if (sevilenTurler != null && sevilenTurler.Count > 0)
        {
            sb.Append("Sever: ");
            for (int i = 0; i < sevilenTurler.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(sevilenTurler[i].ToString());
            }
        }
        if (sevmedigiTurler != null && sevmedigiTurler.Count > 0)
        {
            if (sb.Length > 0) sb.Append(" | ");
            sb.Append("Sevmez: ");
            for (int i = 0; i < sevmedigiTurler.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(sevmedigiTurler[i].ToString());
            }
        }
        return sb.Length > 0 ? sb.ToString() : "Bilinmiyor";
    }

    public YasGrubu GetYasGrubu()
    {
        if (yas <= 15) return YasGrubu.Cocuk;
        if (yas <= 20) return YasGrubu.Genc;
        if (yas <= 30) return YasGrubu.GencYetiskin;
        if (yas <= 45) return YasGrubu.Yetiskin;
        if (yas <= 60) return YasGrubu.OrtaYas;
        return YasGrubu.Yasli;
    }

    public bool BuGunGelebilirMi(int gun)
    {
        if (!ozelGunKarakteri) return true;
        if (gorunecegiGunler != null && gorunecegiGunler.Contains(gun)) return true;
        if (herKacGundeBir > 0 && gun % herKacGundeBir == 0) return true;
        if (enErkenGun > 0 && enGecGun > 0 && gun >= enErkenGun && gun <= enGecGun) return true;
        return false;
    }
}

[CreateAssetMenu(fileName = "YeniMusteriTuru", menuName = "Delilik/Customer Data")]
public class CustomerData : ScriptableObject
{
    [Header("Bu Müşteri Türüne Ait Karakter Havuzu")]
    public List<NPCKimligi> karakterHavuzu = new List<NPCKimligi>();

    [Header("Genel Alışveriş Limitleri (Bütçe/Nadirlik)")]
    public Rarity preferredRarity = Rarity.Common;
    public int budget = 100;
}
