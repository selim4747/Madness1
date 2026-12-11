// DedikoduData.cs — Gunduz 2.0: 3 paylasim tavri + mekanik etki + 25. gun+ mahalle kesif dedikodulari
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using System.Collections.Generic;

public enum DedikoduPaylasimTavri
{
    OlduguGibi = 0,
    Yumusat = 1,
    Kiskirt = 2
}

public enum DedikoduMekanikEtkisi
{
    Yok = 0,
    PiyasaTrendi = 1,   // Ertesi gun Sehirde Trend olayi baslatir (etkiDegeri = kitap turu indeksi)
    HirsizIhbari = 2,   // Ertesi gun Hirsiz Cetesi / 2x odul olayi tetikler
    GeceCanDestegi = 3, // Oyuncuya aninda can yeniler (etkiDegeri = +can)
    HedefKuser = 4,     // Hedef kisi belirli gun sayisi boyunca kuser (etkiDegeri = gun)
    BinaKesfiAc = 5     // 25. gun+ etraftaki bir binada ozel kesif olayi acar (hedefBinaId)
}

[CreateAssetMenu(fileName = "YeniDedikodu", menuName = "Delilik/Dedikodu")]
public class DedikoduData : ScriptableObject
{
    [Header("Kimlik")]
    [Tooltip("Benzersiz kimlik — kayit/karsilastirma icin kullanilir. Orn: 'egir_ile_zafki'.")]
    public string dedikoduId;

    [Header("Kilit & Zamanlama (Gunduz 2.0)")]
    [Tooltip("Bu dedikodunun ogrenilebilecegi en erken gun. Mahalle/bina ozel dedikodulari icin 25 yap.")]
    public int minimumGun = 1;

    [Tooltip("Doluysa bu dedikodu ogrenildiginde (veya paylasildiginda) ilgili mahalle binasinda kesif gorevi acar.")]
    public string hedefBinaId = "";

    [Header("Kaynak (bunu SOYLEYEN kisi)")]
    [Tooltip("Bu dedikoduyu oyuncuya SOYLEYECEK kisinin musteriIsmi'si.")]
    public string kaynakIsim;

    [TextArea(2, 4)]
    [Tooltip("Kaynak kisi bunu soylerken gosterilecek metin — oyuncu bunu OGRENIR.")]
    public string ogrenmeMetni;

    [Tooltip("Turkce disinda baska dillerde ogrenmeMetni'nin karsiligi. Bos birakilabilir.")]
    public List<DilMetniGirisi> ogrenmeMetniEkDiller = new List<DilMetniGirisi>();

    [Tooltip("SESLENDIRME (opsiyonel — bos birakilirsa varsayilan 'blabla' sesi calar).")]
    public SesKlipSeti ogrenmeSesi;

    [Tooltip("Ogrenilince KAYNAK kisiyle iliski puanina eklenecek miktar (guven karsiligi, genelde pozitif).")]
    public int kaynakIliskiEtkisi = 3;

    [Header("Hedef (dedikodunun HAKKINDA OLDUGU / paylasilacagi kisi)")]
    [Tooltip("Bu dedikodunun HAKKINDA OLDUGU, oyuncunun PAYLASACAGI kisinin musteriIsmi'si. Sadece bina kesfi ise bos kalabilir.")]
    public string hedefIsim;

    [TextArea(2, 4)]
    [Tooltip("Oyuncu bunu HEDEF kisiyle OLDUGU GIBI paylasinca, hedefin verecegi tepki metni.")]
    public string paylasimTepkiMetni;

    [Tooltip("Turkce disinda baska dillerde paylasimTepkiMetni'nin karsiligi. Bos birakilabilir.")]
    public List<DilMetniGirisi> paylasimTepkiMetniEkDiller = new List<DilMetniGirisi>();

    [Tooltip("SESLENDIRME (opsiyonel — bos birakilirsa varsayilan 'blabla' sesi calar).")]
    public SesKlipSeti paylasimSesi;

    [Tooltip("Oldugu gibi paylasilinca HEDEF kisiyle iliski puanina eklenecek miktar.")]
    public int hedefIliskiEtkisi = 0;

    [Header("Gunduz 2.0 — Yumusat & Kiskirt Secenekleri (Opsiyonel)")]
    [TextArea(2, 3)]
    [Tooltip("Oyuncu 'Yumusat / Koru' secerse gosterilecek tepki. Bossa paylasimTepkiMetni kullanilir.")]
    public string yumusatTepkiMetni;
    public int yumusatIliskiEtkisi = 5;
    public DedikoduMekanikEtkisi yumusatEtkisi = DedikoduMekanikEtkisi.Yok;
    public int yumusatEtkiDegeri = 0;

    [TextArea(2, 3)]
    [Tooltip("Oyuncu 'Abart / Kiskirt' secerse gosterilecek tepki. Bossa paylasimTepkiMetni kullanilir.")]
    public string kiskirtTepkiMetni;
    public int kiskirtIliskiEtkisi = -3;
    public DedikoduMekanikEtkisi kiskirtEtkisi = DedikoduMekanikEtkisi.Yok;
    public int kiskirtEtkiDegeri = 0;

    [Header("Kalici Diyalog (opsiyonel)")]
    [Tooltip("Paylasilinca HEDEF kisinin normal sohbet havuzuna KALICI olarak eklenecek ekstra satir(lar).")]
    public List<string> paylasimSonrasiDiyaloglar = new List<string>();

    [Header("Bahce Agaci Dallanmasi (opsiyonel)")]
    [Tooltip("HEDEF kisinin NPCKimligi.bahceDiyaloglari listesinde tanimli bir BahceCumlesi id'si.")]
    public string baglananBahceCumleId;

    // ── YERELLESTIRME cozumleme yardimcilari ──

    public string OgrenmeMetniCoz()
    {
        return LokalizasyonYardimcisi.MetniCoz(ogrenmeMetni, ogrenmeMetniEkDiller);
    }

    public string PaylasimTepkiMetniCoz()
    {
        return LokalizasyonYardimcisi.MetniCoz(paylasimTepkiMetni, paylasimTepkiMetniEkDiller);
    }

    public string TavraGoreTepkiMetniCoz(DedikoduPaylasimTavri tavir)
    {
        if (tavir == DedikoduPaylasimTavri.Yumusat && !string.IsNullOrWhiteSpace(yumusatTepkiMetni))
            return yumusatTepkiMetni;
        if (tavir == DedikoduPaylasimTavri.Kiskirt && !string.IsNullOrWhiteSpace(kiskirtTepkiMetni))
            return kiskirtTepkiMetni;
        return PaylasimTepkiMetniCoz();
    }
}
