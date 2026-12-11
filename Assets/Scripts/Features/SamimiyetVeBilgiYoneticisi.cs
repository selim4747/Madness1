// SamimiyetVeBilgiYoneticisi.cs — Gunduz 2.0 V2: Zor samimiyet dengesi, 2 gun seri (+1), gunluk 1 konusma hakki, PC bilgi arsivi
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using System;
using System.Collections.Generic;
using Random = UnityEngine.Random;

public enum KonusmaSonucTipi
{
    SiraliOlay = 0,
    TekSeferlikSecimli = 1,
    GenelSohbet = 2,
    Sikildi = 3
}

public class GunlukKonusmaSonucu
{
    public KonusmaSonucTipi tip;
    public SiraliOlayBlogu siraliOlay;
    public SecimliOlayBlogu secimliOlay;
    public string tekSatirMetin;
}

[Serializable]
public class NPCKayitDurumu
{
    public string npcIsmi = "";
    public bool tanisildi = false;
    public int samimiyet = 0;
    public int tamamlananSiraliOlaySayisi = 0;
    public int sonKonusulanGun = -1;
    public int ustUsteKonusmaSerisi = 0;
    public int bugunKonusulduGun = -1;

    public bool meslekAcik = false;
    public bool lakapAcik = false;
    public bool aileAcik = false;
    public bool kitapZevkiAcik = false;
    public bool gercekKimlikAcik = false;

    public List<string> tamamlananSecimliOlaylar = new List<string>();
    public List<string> acilanNotlar = new List<string>();
}

[Serializable]
internal class NPCKayitPaketi
{
    public List<NPCKayitDurumu> kayitlar = new List<NPCKayitDurumu>();
}

public class SamimiyetVeBilgiYoneticisi : MonoBehaviour
{
    public static SamimiyetVeBilgiYoneticisi Instance { get; private set; }

    [Header("Tum NPC Dosyalari (PC'de hepsi kilitli baslar)")]
    [SerializeField] private List<NPCBilgiData> tumNpcler = new List<NPCBilgiData>();

    [Header("Samimiyet Kazanim Dengesi (150 Gunluk Tempo)")]
    [SerializeField] private int seriIcinGerekenGun = 2;
    [SerializeField] private int seriPuani = 1;
    [SerializeField] private int normalDedikoduPuani = 1;
    [SerializeField] private int guzelDedikoduPuani = 3;
    [SerializeField] private int jokerKitapPuani = 3;
    [SerializeField] private int ozelKitapPuani = 5;

    [Header("Soguma (Uzun Sure Konusulmazsa)")]
    [SerializeField] private int sogumaBaslamaGunu = 6;
    [SerializeField] private int sogumaAzalma = 1;

    private readonly Dictionary<string, NPCBilgiData> veriHaritasi =
        new Dictionary<string, NPCBilgiData>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, NPCKayitDurumu> durumHaritasi =
        new Dictionary<string, NPCKayitDurumu>(StringComparer.OrdinalIgnoreCase);

    public event Action<string> OnNpcBilgisiGuncellendi;

    private const string PREF_KEY = "Delilik_NPCBilgiV2_Save";

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        HaritayiKur();
        KaydiYukle();
    }

    private void Start()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnDayChanged += HandleYeniGun;
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnDayChanged -= HandleYeniGun;
    }

    private void HaritayiKur()
    {
        veriHaritasi.Clear();
        for (int i = 0; i < tumNpcler.Count; i++)
        {
            NPCBilgiData d = tumNpcler[i];
            if (d != null && !string.IsNullOrWhiteSpace(d.npcIsmi))
                veriHaritasi[d.npcIsmi.Trim()] = d;
        }
    }

    private int AktifGun()
    {
        return GameManager.Instance != null ? GameManager.Instance.CurrentDay : 1;
    }

    public NPCBilgiData VeriAl(string npcIsmi)
    {
        if (string.IsNullOrWhiteSpace(npcIsmi)) return null;
        NPCBilgiData d;
        return veriHaritasi.TryGetValue(npcIsmi.Trim(), out d) ? d : null;
    }

    public NPCKayitDurumu DurumAl(string npcIsmi)
    {
        if (string.IsNullOrWhiteSpace(npcIsmi)) return null;
        string key = npcIsmi.Trim();
        NPCKayitDurumu durum;
        if (!durumHaritasi.TryGetValue(key, out durum))
        {
            durum = new NPCKayitDurumu { npcIsmi = key };
            durumHaritasi[key] = durum;
        }
        return durum;
    }

    public int SamimiyetAl(string npcIsmi)
    {
        NPCKayitDurumu d = DurumAl(npcIsmi);
        return d != null ? d.samimiyet : 0;
    }

    public int MaxSamimiyetAl(string npcIsmi)
    {
        NPCBilgiData v = VeriAl(npcIsmi);
        return v != null ? v.GuncelMaxSamimiyetAl(AktifGun()) : 25;
    }

    /// <summary>Stardew tarzi siralama: en yuksek samimiyet en ustte, esitse alfabetik.</summary>
    public List<NPCBilgiData> SiraliNpcListesiAl()
    {
        List<NPCBilgiData> liste = new List<NPCBilgiData>();
        for (int i = 0; i < tumNpcler.Count; i++)
            if (tumNpcler[i] != null) liste.Add(tumNpcler[i]);

        liste.Sort((a, b) =>
        {
            int pA = SamimiyetAl(a.npcIsmi);
            int pB = SamimiyetAl(b.npcIsmi);
            int cmp = pB.CompareTo(pA);
            if (cmp != 0) return cmp;
            string adA = string.IsNullOrEmpty(a.gorunenAd) ? a.npcIsmi : a.gorunenAd;
            string adB = string.IsNullOrEmpty(b.gorunenAd) ? b.npcIsmi : b.npcIsmi;
            return string.Compare(adA, adB, StringComparison.OrdinalIgnoreCase);
        });
        return liste;
    }

    /// <summary>NPC ile konusuldugunda ne oynayacagini (Sirali Olay / Tek Seferlik Secimli / Genel / Sikilma) belirler.</summary>
    public GunlukKonusmaSonucu KonusmaBaslat(string npcIsmi)
    {
        NPCBilgiData veri = VeriAl(npcIsmi);
        NPCKayitDurumu durum = DurumAl(npcIsmi);
        int gun = AktifGun();

        if (veri == null || durum == null)
            return new GunlukKonusmaSonucu { tip = KonusmaSonucTipi.Sikildi, tekSatirMetin = "..." };

        // 1) Bugun zaten konusulduysa -> kisiye ozel sikilma cumlesi
        if (durum.bugunKonusulduGun == gun)
        {
            return new GunlukKonusmaSonucu
            {
                tip = KonusmaSonucTipi.Sikildi,
                tekSatirMetin = veri.sikilmaCumlesi
            };
        }

        // Ilk konusma hakki tuketiliyor
        durum.tanisildi = true;
        durum.bugunKonusulduGun = gun;
        UstUsteKonusmaSerisiniIsle(durum, gun);

        // 2) Oncelik: Tek seferlik secimli diyalog (samimiyet tutuyorsa ve daha once yapilmadiysa)
        if (veri.tekSeferlikSecimliOlaylar != null)
        {
            for (int i = 0; i < veri.tekSeferlikSecimliOlaylar.Count; i++)
            {
                SecimliOlayBlogu s = veri.tekSeferlikSecimliOlaylar[i];
                if (s != null && !string.IsNullOrEmpty(s.olayId) &&
                    durum.samimiyet >= s.gerekenSamimiyet &&
                    !durum.tamamlananSecimliOlaylar.Contains(s.olayId))
                {
                    KaydiSakla();
                    return new GunlukKonusmaSonucu { tip = KonusmaSonucTipi.TekSeferlikSecimli, secimliOlay = s };
                }
            }
        }

        // 3) Sirali olay diyalogu (1..10, samimiyet tutuyorsa)
        if (veri.siraliOlaylar != null && durum.tamamlananSiraliOlaySayisi < veri.siraliOlaylar.Count)
        {
            SiraliOlayBlogu siradaki = veri.siraliOlaylar[durum.tamamlananSiraliOlaySayisi];
            if (siradaki != null && durum.samimiyet >= siradaki.gerekenSamimiyet)
            {
                durum.tamamlananSiraliOlaySayisi++;
                BilgiAlaniniAc(durum, siradaki.acilanAlan, siradaki.pcBilgiNotu);
                BildirVeKaydet(npcIsmi, "PC Kaydi Guncellendi: " + (string.IsNullOrEmpty(veri.gorunenAd) ? veri.npcIsmi : veri.gorunenAd));
                return new GunlukKonusmaSonucu { tip = KonusmaSonucTipi.SiraliOlay, siraliOlay = siradaki };
            }
        }

        // 4) Yedek: 5 genel sohbetten biri
        string genel = (veri.genelSohbetler != null && veri.genelSohbetler.Count > 0)
            ? veri.genelSohbetler[Random.Range(0, veri.genelSohbetler.Count)]
            : veri.sikilmaCumlesi;

        BildirVeKaydet(npcIsmi, null);
        return new GunlukKonusmaSonucu { tip = KonusmaSonucTipi.GenelSohbet, tekSatirMetin = genel };
    }

    public void SecimliOlaySonucunuUygula(string npcIsmi, SecimliOlayBlogu olay, int secenekIndex)
    {
        if (olay == null || olay.secenekler == null || secenekIndex < 0 || secenekIndex >= olay.secenekler.Count) return;

        NPCKayitDurumu durum = DurumAl(npcIsmi);
        if (durum == null) return;

        if (!durum.tamamlananSecimliOlaylar.Contains(olay.olayId))
            durum.tamamlananSecimliOlaylar.Add(olay.olayId);

        SecimliDiyalogSecenegi sec = olay.secenekler[secenekIndex];
        if (sec.samimiyetDegisimi != 0)
            SamimiyetDegistir(npcIsmi, sec.samimiyetDegisimi);

        if (!string.IsNullOrWhiteSpace(sec.pcNotu))
            BilgiAlaniniAc(durum, NPCBilgiAlani.NotEkle, sec.pcNotu);

        BildirVeKaydet(npcIsmi, null);
    }

    // ── Samimiyet Kazanim / Kayip Yardimcilari ──

    public void OzelKitapVerildi(string npcIsmi) { SamimiyetDegistir(npcIsmi, ozelKitapPuani); }
    public void JokerKitapVerildi(string npcIsmi) { SamimiyetDegistir(npcIsmi, jokerKitapPuani); }
    public void GizemVeyaEsyaVerildi(string npcIsmi, int puan) { SamimiyetDegistir(npcIsmi, puan); }

    public void DedikoduSamimiyetUygula(string npcIsmi, bool iyiPaketVeyaGuzelMi)
    {
        SamimiyetDegistir(npcIsmi, iyiPaketVeyaGuzelMi ? guzelDedikoduPuani : normalDedikoduPuani);
    }

    public void SamimiyetDegistir(string npcIsmi, int delta)
    {
        if (string.IsNullOrWhiteSpace(npcIsmi) || delta == 0) return;

        NPCKayitDurumu durum = DurumAl(npcIsmi);
        int max = MaxSamimiyetAl(npcIsmi);
        durum.tanisildi = true;
        durum.samimiyet = Mathf.Clamp(durum.samimiyet + delta, 0, max);

        // Mevcut SadikMusteriYoneticisi ile de senkron tut
        if (SadikMusteriYoneticisi.Instance != null)
            SadikMusteriYoneticisi.Instance.DisaridanPuanEkle(npcIsmi, delta);

        BildirVeKaydet(npcIsmi, null);
    }

    private void UstUsteKonusmaSerisiniIsle(NPCKayitDurumu durum, int gun)
    {
        if (durum.sonKonusulanGun == gun - 1)
            durum.ustUsteKonusmaSerisi++;
        else
            durum.ustUsteKonusmaSerisi = 1;

        durum.sonKonusulanGun = gun;

        if (durum.ustUsteKonusmaSerisi >= seriIcinGerekenGun)
        {
            durum.ustUsteKonusmaSerisi = 0;
            SamimiyetDegistir(durum.npcIsmi, seriPuani);
        }
    }

    private void HandleYeniGun(int gun)
    {
        bool degisti = false;
        foreach (var kv in durumHaritasi)
        {
            NPCKayitDurumu d = kv.Value;
            if (d == null || !d.tanisildi || d.sonKonusulanGun < 0) continue;

            int gecenGun = gun - d.sonKonusulanGun;
            if (gecenGun >= sogumaBaslamaGunu && d.samimiyet > 0)
            {
                d.samimiyet = Mathf.Max(0, d.samimiyet - sogumaAzalma);
                degisti = true;
            }
        }
        if (degisti) KaydiSakla();
    }

    private void BilgiAlaniniAc(NPCKayitDurumu durum, NPCBilgiAlani alan, string notMetni)
    {
        switch (alan)
        {
            case NPCBilgiAlani.Meslek: durum.meslekAcik = true; break;
            case NPCBilgiAlani.Lakap: durum.lakapAcik = true; break;
            case NPCBilgiAlani.AileVeAkraba: durum.aileAcik = true; break;
            case NPCBilgiAlani.KitapZevki: durum.kitapZevkiAcik = true; break;
            case NPCBilgiAlani.GercekKimlik: durum.gercekKimlikAcik = true; break;
        }

        if (!string.IsNullOrWhiteSpace(notMetni) && !durum.acilanNotlar.Contains(notMetni))
            durum.acilanNotlar.Add(notMetni);
    }

    private void BildirVeKaydet(string npcIsmi, string toastMesaji)
    {
        KaydiSakla();
        if (!string.IsNullOrEmpty(toastMesaji) && ToastNotification.Instance != null)
            ToastNotification.Instance.Show(toastMesaji, 3f);
        if (OnNpcBilgisiGuncellendi != null)
            OnNpcBilgisiGuncellendi(npcIsmi);
    }

    private void KaydiSakla()
    {
        NPCKayitPaketi paket = new NPCKayitPaketi();
        foreach (var kv in durumHaritasi) paket.kayitlar.Add(kv.Value);
        PlayerPrefs.SetString(PREF_KEY, JsonUtility.ToJson(paket));
        PlayerPrefs.Save();
    }

    private void KaydiYukle()
    {
        durumHaritasi.Clear();
        string raw = PlayerPrefs.GetString(PREF_KEY, "");
        if (string.IsNullOrEmpty(raw)) return;
        try
        {
            NPCKayitPaketi paket = JsonUtility.FromJson<NPCKayitPaketi>(raw);
            if (paket != null && paket.kayitlar != null)
            {
                for (int i = 0; i < paket.kayitlar.Count; i++)
                {
                    NPCKayitDurumu k = paket.kayitlar[i];
                    if (k != null && !string.IsNullOrWhiteSpace(k.npcIsmi))
                        durumHaritasi[k.npcIsmi] = k;
                }
            }
        }
        catch (Exception ex) { Debug.LogWarning("[SamimiyetVeBilgi] Kayit okunamadi: " + ex.Message); }
    }
}
