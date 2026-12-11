// CustomerData.cs — Tek merkezli NPCKimligi: Kimlik + Kitap/Tur + Hediye Zevkleri + Gunluk Rutin + V2 Diyaloglar
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using System;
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

    [Header("Kişisel Zevkler (Türler)")]
    public List<KitapTuru> sevilenTurler = new List<KitapTuru>();

    [Tooltip("Bu karakterin HIC sevmedigi turler. Bu turdeki bir rafa gitmez — sevdigi tur yoksa direkt kasaya gider.")]
    public List<KitapTuru> sevmedigiTurler = new List<KitapTuru>();

    [Header("Mod Türleri & Kitap Bazlı Zevkler (Opsiyonel)")]
    public List<string> sevilenOzelTurler = new List<string>();
    public List<string> sevmedigiOzelTurler = new List<string>();
    public List<string> sevilenKitapIdleri = new List<string>();
    public List<string> sevmedigiKitapIdleri = new List<string>();

    [Header("Hediye Eşya Zevkleri (Samimiyet > 10 — Stardew Tarzı)")]
    [Tooltip("Bayildigi sokak ganimeti/esyaId'leri (+5 samimiyet).")]
    public List<string> bayildigiEsyaIdleri = new List<string>();
    [Tooltip("Sevdigi esyaId'leri (+2 samimiyet).")]
    public List<string> sevdigiEsyaIdleri = new List<string>();
    [Tooltip("Nefret ettigi esyaId'leri (-3 samimiyet).")]
    public List<string> nefretEttigiEsyaIdleri = new List<string>();

    [Header("Cadde & Günlük Rutin (512x512 -> 2000x2000 Harita)")]
    [Tooltip("Eksi deger (-1) birakilirsa CaddeNpcYoneticisi'nin varsayilan sansini kullanir.")]
    [Range(-1f, 1f)]
    public float kutuphaneyeUgramaSansi = -1f;
    [Tooltip("Bu NPC'nin caddede yururken ugrayabilecegi RutinDurakNoktasi.durakId listesi.")]
    public List<string> gunlukRutinDuraklari = new List<string>();

    [Header("Kişilik (oyunu gercekten etkiler)")]
    [Range(0.2f, 3f)]
    public float sabirCarpani = 1f;
    [Range(0.5f, 3f)]
    public float odemeCarpani = 1f;
    [Range(0.2f, 3f)]
    public float incelemeSuresiCarpani = 1f;

    [Header("Meslek / Detay")]
    public string meslek = "";

    [Header("PC Arşivi & Bilgi Dosyası (V2)")]
    public Sprite portre;
    public string lakap = "";
    public string aileAdi = "";
    public List<string> akrabalar = new List<string>();
    public string kitapZevkiOzelNot = "";
    [TextArea(2, 4)]
    public string gercekKimlik = "";

    [Header("Dinamik Samimiyet Tavanı (V2)")]
    public int baslangicMaxSamimiyet = 25;
    public List<SamimiyetTavanKurali> tavanGenislemeKurallari = new List<SamimiyetTavanKurali>();

    [Header("V2 Mağaza Diyalogları")]
    public List<SiraliOlayBlogu> siraliOlaylar = new List<SiraliOlayBlogu>();
    [TextArea(2, 3)]
    public List<string> genelSohbetler = new List<string>();
    [TextArea(1, 3)]
    public string sikilmaCumlesi = "Bugünlük bu kadar sohbet yeter, biraz kitaplara bakayım.";
    public List<SecimliOlayBlogu> tekSeferlikSecimliOlaylar = new List<SecimliOlayBlogu>();

    [Header("Diyaloglar (Eski Havuz / Yedek)")]
    [TextArea(2, 5)]
    public List<string> ozelDiyaloglar = new List<string>();

    [Header("Gorunum")]
    public Sprite tisortSprite;

    [Header("Bahce Sosyallesmesi")]
    public bool sosyal = true;
    public List<BahceCumlesi> bahceDiyaloglari = new List<BahceCumlesi>();

    [Header("Gunluk Konusma Siniri")]
    public int gunlukKonusmaLimiti = 3;

    [Header("OZEL GUN KARAKTERI")]
    public bool ozelGunKarakteri = false;
    public List<int> gorunecegiGunler = new List<int>();
    public int herKacGundeBir = 0;
    public int enErkenGun = 0;
    public int enGecGun = 0;

    [Header("Çoklu Kişilik")]
    public bool cokluKisilikliMi = false;
    [Range(0f, 1f)]
    public float digerKisilikIhtimali = 0.25f;
    public string digerKisilikIsmi = "";
    [TextArea(2, 5)]
    public List<string> digerKisilikDiyaloglari = new List<string>();

    // ── Hediye & Kitap Esleme Yardimcilari ──

    public HediyeTepkiTipi EsyaHediyeTepkisiAl(string esyaId)
    {
        if (string.IsNullOrWhiteSpace(esyaId)) return HediyeTepkiTipi.Notr;
        string temiz = esyaId.Trim();

        if (ListeIcerirMi(nefretEttigiEsyaIdleri, temiz)) return HediyeTepkiTipi.NefretEtti;
        if (ListeIcerirMi(bayildigiEsyaIdleri, temiz)) return HediyeTepkiTipi.Bayildi;
        if (ListeIcerirMi(sevdigiEsyaIdleri, temiz)) return HediyeTepkiTipi.Sevdi;
        return HediyeTepkiTipi.Notr;
    }

    private static bool ListeIcerirMi(List<string> liste, string aranan)
    {
        if (liste == null) return false;
        for (int i = 0; i < liste.Count; i++)
            if (string.Equals(liste[i], aranan, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    public bool TuruSeverMi(string turId)
    {
        if (string.IsNullOrWhiteSpace(turId)) return false;
        string temiz = turId.Trim();

        if (sevilenTurler != null)
            for (int i = 0; i < sevilenTurler.Count; i++)
                if (string.Equals(sevilenTurler[i].ToString(), temiz, StringComparison.OrdinalIgnoreCase)) return true;

        return ListeIcerirMi(sevilenOzelTurler, temiz);
    }

    public bool TuruSevmezMi(string turId)
    {
        if (string.IsNullOrWhiteSpace(turId)) return false;
        string temiz = turId.Trim();

        if (sevmedigiTurler != null)
            for (int i = 0; i < sevmedigiTurler.Count; i++)
                if (string.Equals(sevmedigiTurler[i].ToString(), temiz, StringComparison.OrdinalIgnoreCase)) return true;

        return ListeIcerirMi(sevmedigiOzelTurler, temiz);
    }

    public bool KitabiSevmezMi(BookData kitap)
    {
        if (kitap == null) return false;
        if (!string.IsNullOrWhiteSpace(kitap.bookId) && ListeIcerirMi(sevmedigiKitapIdleri, kitap.bookId.Trim()))
            return true;
        return TuruSevmezMi(kitap.AktifTurId());
    }

    public bool KitabiSeverMi(BookData kitap)
    {
        if (kitap == null || KitabiSevmezMi(kitap)) return false;
        if (!string.IsNullOrWhiteSpace(kitap.bookId) && ListeIcerirMi(sevilenKitapIdleri, kitap.bookId.Trim()))
            return true;
        return TuruSeverMi(kitap.AktifTurId());
    }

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

    public Sprite PortreAl() => portre != null ? portre : tisortSprite;

    public string KitapZevkiMetniAl()
    {
        if (!string.IsNullOrWhiteSpace(kitapZevkiOzelNot))
            return kitapZevkiOzelNot;

        StringBuilder sb = new StringBuilder();
        List<string> sevilenler = new List<string>();
        if (sevilenTurler != null)
            for (int i = 0; i < sevilenTurler.Count; i++) sevilenler.Add(KitapTuruKayitDefteri.GorunenAdAl(sevilenTurler[i]));
        if (sevilenOzelTurler != null)
            for (int i = 0; i < sevilenOzelTurler.Count; i++)
                if (!string.IsNullOrWhiteSpace(sevilenOzelTurler[i])) sevilenler.Add(KitapTuruKayitDefteri.GorunenAdAl(sevilenOzelTurler[i]));

        if (sevilenler.Count > 0) sb.Append("Sever: " + string.Join(", ", sevilenler));

        List<string> sevilmeyenler = new List<string>();
        if (sevmedigiTurler != null)
            for (int i = 0; i < sevmedigiTurler.Count; i++) sevilmeyenler.Add(KitapTuruKayitDefteri.GorunenAdAl(sevmedigiTurler[i]));
        if (sevmedigiOzelTurler != null)
            for (int i = 0; i < sevmedigiOzelTurler.Count; i++)
                if (!string.IsNullOrWhiteSpace(sevmedigiOzelTurler[i])) sevilmeyenler.Add(KitapTuruKayitDefteri.GorunenAdAl(sevmedigiOzelTurler[i]));

        if (sevilmeyenler.Count > 0)
        {
            if (sb.Length > 0) sb.Append(" | ");
            sb.Append("Sevmez: " + string.Join(", ", sevilmeyenler));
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
        if (KaraKitapBildirimYoneticisi.Instance != null &&
            KaraKitapBildirimYoneticisi.Instance.SuAnGorunmezMi(musteriIsmi, gun))
            return false;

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
