// SamimiyetVeBilgiYoneticisi.cs — Gunduz 2.0 V2.3: Slot bazli kayit + ModExpandedLoader (JSON NPC) destegi
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using Madness.Mods;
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
    public bool isimAcik = false;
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

    public bool HerhangiBilgiAcikMi()
    {
        return tanisildi || isimAcik || meslekAcik || lakapAcik || aileAcik || kitapZevkiAcik || gercekKimlikAcik ||
               (acilanNotlar != null && acilanNotlar.Count > 0);
    }
}

public class SamimiyetVeBilgiYoneticisi : MonoBehaviour
{
    public static SamimiyetVeBilgiYoneticisi Instance { get; private set; }

    [Header("Müşteri Havuzları (CustomerData)")]
    [Tooltip("Normal, VIP, Zengin veya 'Henüz Gelmeyenler' CustomerData dosyalarını buraya sürükleyebilirsin.")]
    [SerializeField] private List<CustomerData> musteriVeriHavuzlari = new List<CustomerData>();

    [Tooltip("İşaretliyse Resources klasöründeki tüm CustomerData dosyaları da otomatik yüklenir (tek tek sürükleme gerekmez).")]
    [SerializeField] private bool resourcesIcerisindenOtomatikYukle = true;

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

    private readonly List<NPCKimligi> tumNpcler = new List<NPCKimligi>();
    private readonly Dictionary<string, NPCKimligi> veriHaritasi =
        new Dictionary<string, NPCKimligi>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, NPCKayitDurumu> durumHaritasi =
        new Dictionary<string, NPCKayitDurumu>(StringComparer.OrdinalIgnoreCase);

    public event Action<string> OnNpcBilgisiGuncellendi;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        HaritayiKur();
    }

    private void Start()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnDayChanged += HandleYeniGun;

        if (ModRuntime.Instance != null)
        {
            ModRuntime.Instance.OnModsChanged += HaritayiKur;
            HaritayiKur(); // Awake'den sonra modlar yuklendiyse yakala
        }
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnDayChanged -= HandleYeniGun;

        if (ModRuntime.Instance != null)
            ModRuntime.Instance.OnModsChanged -= HaritayiKur;
    }

    public void HaritayiKur()
    {
        tumNpcler.Clear();
        veriHaritasi.Clear();

        if (musteriVeriHavuzlari != null)
        {
            for (int i = 0; i < musteriVeriHavuzlari.Count; i++)
                HavuzdanEkle(musteriVeriHavuzlari[i]);
        }

        if (resourcesIcerisindenOtomatikYukle)
        {
            CustomerData[] resHavuzlari = Resources.LoadAll<CustomerData>("");
            if (resHavuzlari != null)
            {
                for (int i = 0; i < resHavuzlari.Length; i++)
                    HavuzdanEkle(resHavuzlari[i]);
            }
        }

        // JSON / MadModder ile eklenen NPC'leri canli olarak havuza dahil et
        ModNpcleriniYukle();
    }

    private void ModNpcleriniYukle()
    {
        IReadOnlyList<ModExpandedNpcDto> modNpcler = ModExpandedLoader.LoadedNpcs;
        if (modNpcler == null) return;

        for (int i = 0; i < modNpcler.Count; i++)
        {
            ModExpandedNpcDto dto = modNpcler[i];
            if (dto == null || string.IsNullOrWhiteSpace(dto.npcIsmi)) continue;

            NPCKimligi kimlik = new NPCKimligi
            {
                musteriIsmi = dto.npcIsmi.Trim(),
                aileAdi = dto.aileAdi ?? "",
                meslek = dto.meslek ?? "",
                lakap = dto.lakap ?? "",
                akrabalar = dto.akrabalar != null ? new List<string>(dto.akrabalar) : new List<string>(),
                kitapZevkiOzelNot = dto.kitapZevki ?? "",
                gercekKimlik = dto.gercekKimlik ?? "",
                baslangicMaxSamimiyet = dto.baslangicMaxSamimiyet > 0 ? dto.baslangicMaxSamimiyet : 25,
                tavanGenislemeKurallari = dto.tavanGenislemeKurallari != null
                    ? new List<SamimiyetTavanKurali>(dto.tavanGenislemeKurallari)
                    : new List<SamimiyetTavanKurali>(),
                sikilmaCumlesi = string.IsNullOrWhiteSpace(dto.sikilmaCumlesi)
                    ? "Bugünlük bu kadar sohbet yeter, biraz kitaplara bakayım."
                    : dto.sikilmaCumlesi,
                genelSohbetler = dto.genelSohbetler != null ? new List<string>(dto.genelSohbetler) : new List<string>(),
                siraliOlaylar = new List<SiraliOlayBlogu>()
            };

            if (ModContentOverride.TryGet<Sprite>("portrait_" + dto.npcIsmi, out Sprite modPortre) && modPortre != null)
                kimlik.portre = modPortre;

            if (dto.siraliOlaylar != null)
            {
                for (int e = 0; e < dto.siraliOlaylar.Count; e++)
                {
                    ModExpandedEventDto ev = dto.siraliOlaylar[e];
                    if (ev == null) continue;

                    NPCBilgiAlani alan = NPCBilgiAlani.NotEkle;
                    if (!string.IsNullOrWhiteSpace(ev.acilanAlan))
                        Enum.TryParse(ev.acilanAlan, true, out alan);

                    kimlik.siraliOlaylar.Add(new SiraliOlayBlogu
                    {
                        olayId = ev.olayId ?? "",
                        gerekenSamimiyet = ev.gerekenSamimiyet,
                        acilanAlan = alan,
                        pcBilgiNotu = ev.pcBilgiNotu ?? "",
                        satirlar = ev.satirlar != null ? new List<string>(ev.satirlar) : new List<string>()
                    });
                }
            }

            NpcKaydet(kimlik);
        }
    }

    private void HavuzdanEkle(CustomerData data)
    {
        if (data == null || data.karakterHavuzu == null) return;
        for (int i = 0; i < data.karakterHavuzu.Count; i++)
        {
            NPCKimligi k = data.karakterHavuzu[i];
            if (k == null || string.IsNullOrWhiteSpace(k.musteriIsmi)) continue;
            string key = k.musteriIsmi.Trim();
            if (veriHaritasi.ContainsKey(key)) continue;

            veriHaritasi[key] = k;
            tumNpcler.Add(k);
        }
    }

    public void NpcKaydet(NPCKimligi kimlik)
    {
        if (kimlik == null || string.IsNullOrWhiteSpace(kimlik.musteriIsmi)) return;
        string key = kimlik.musteriIsmi.Trim();
        if (!veriHaritasi.ContainsKey(key)) tumNpcler.Add(kimlik);
        veriHaritasi[key] = kimlik;
    }

    private int AktifGun()
    {
        return GameManager.Instance != null ? GameManager.Instance.CurrentDay : 1;
    }

    public NPCKimligi VeriAl(string npcIsmi)
    {
        if (string.IsNullOrWhiteSpace(npcIsmi)) return null;
        NPCKimligi k;
        return veriHaritasi.TryGetValue(npcIsmi.Trim(), out k) ? k : null;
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
        NPCKimligi v = VeriAl(npcIsmi);
        return v != null ? v.GuncelMaxSamimiyetAl(AktifGun()) : 25;
    }

    public List<NPCKimligi> SiraliNpcListesiAl()
    {
        List<NPCKimligi> liste = new List<NPCKimligi>(tumNpcler);
        liste.Sort((a, b) =>
        {
            NPCKayitDurumu dA = DurumAl(a.musteriIsmi);
            NPCKayitDurumu dB = DurumAl(b.musteriIsmi);

            int pA = dA != null ? dA.samimiyet : 0;
            int pB = dB != null ? dB.samimiyet : 0;
            int cmp = pB.CompareTo(pA);
            if (cmp != 0) return cmp;

            int tA = (dA != null && dA.tanisildi) ? 2 : ((dA != null && dA.HerhangiBilgiAcikMi()) ? 1 : 0);
            int tB = (dB != null && dB.tanisildi) ? 2 : ((dB != null && dB.HerhangiBilgiAcikMi()) ? 1 : 0);
            cmp = tB.CompareTo(tA);
            if (cmp != 0) return cmp;

            return string.Compare(a.musteriIsmi, b.musteriIsmi, StringComparison.OrdinalIgnoreCase);
        });
        return liste;
    }

    public void DisaridanBilgiAc(string hedefNpcIsmi, NPCBilgiAlani alan, string notMetni, bool bildirimGoster = true)
    {
        if (string.IsNullOrWhiteSpace(hedefNpcIsmi)) return;
        NPCKayitDurumu durum = DurumAl(hedefNpcIsmi);
        if (durum == null) return;

        BilgiAlaniniAc(durum, alan, notMetni);

        string toast = null;
        if (bildirimGoster)
        {
            string etiket = (durum.tanisildi || durum.isimAcik) ? hedefNpcIsmi : "Bilinmeyen Biri";
            toast = "PC Kaydı Güncellendi (" + etiket + ")";
        }
        BildirVeKaydet(hedefNpcIsmi, toast);
    }

    public GunlukKonusmaSonucu KonusmaBaslat(string npcIsmi)
    {
        NPCKimligi veri = VeriAl(npcIsmi);
        NPCKayitDurumu durum = DurumAl(npcIsmi);
        int gun = AktifGun();

        if (veri == null || durum == null)
            return new GunlukKonusmaSonucu { tip = KonusmaSonucTipi.Sikildi, tekSatirMetin = "..." };

        if (durum.bugunKonusulduGun == gun)
        {
            string sikilma = string.IsNullOrWhiteSpace(veri.sikilmaCumlesi)
                ? "Bugünlük bu kadar sohbet yeter, biraz kitaplara bakayım."
                : veri.sikilmaCumlesi;
            return new GunlukKonusmaSonucu { tip = KonusmaSonucTipi.Sikildi, tekSatirMetin = sikilma };
        }

        durum.tanisildi = true;
        durum.isimAcik = true;
        durum.bugunKonusulduGun = gun;
        UstUsteKonusmaSerisiniIsle(durum, gun);

        if (veri.tekSeferlikSecimliOlaylar != null)
        {
            for (int i = 0; i < veri.tekSeferlikSecimliOlaylar.Count; i++)
            {
                SecimliOlayBlogu s = veri.tekSeferlikSecimliOlaylar[i];
                if (s != null && !string.IsNullOrEmpty(s.olayId) &&
                    durum.samimiyet >= s.gerekenSamimiyet &&
                    !durum.tamamlananSecimliOlaylar.Contains(s.olayId))
                {
                    return new GunlukKonusmaSonucu { tip = KonusmaSonucTipi.TekSeferlikSecimli, secimliOlay = s };
                }
            }
        }

        if (veri.siraliOlaylar != null && durum.tamamlananSiraliOlaySayisi < veri.siraliOlaylar.Count)
        {
            SiraliOlayBlogu siradaki = veri.siraliOlaylar[durum.tamamlananSiraliOlaySayisi];
            if (siradaki != null && durum.samimiyet >= siradaki.gerekenSamimiyet)
            {
                durum.tamamlananSiraliOlaySayisi++;

                if (!string.IsNullOrWhiteSpace(siradaki.hedefNpcIsmi) &&
                    !string.Equals(siradaki.hedefNpcIsmi.Trim(), veri.musteriIsmi.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    DisaridanBilgiAc(siradaki.hedefNpcIsmi.Trim(), siradaki.acilanAlan, siradaki.pcBilgiNotu, true);
                }
                else
                {
                    BilgiAlaniniAc(durum, siradaki.acilanAlan, siradaki.pcBilgiNotu);
                    BildirVeKaydet(npcIsmi, "PC Kaydı Güncellendi: " + veri.musteriIsmi);
                }

                return new GunlukKonusmaSonucu { tip = KonusmaSonucTipi.SiraliOlay, siraliOlay = siradaki };
            }
        }

        List<string> genelHavuz = (veri.genelSohbetler != null && veri.genelSohbetler.Count > 0)
            ? veri.genelSohbetler
            : veri.ozelDiyaloglar;

        string genel = (genelHavuz != null && genelHavuz.Count > 0)
            ? genelHavuz[Random.Range(0, genelHavuz.Count)]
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

        if (!string.IsNullOrWhiteSpace(sec.pcNotu) || sec.acilanAlan != NPCBilgiAlani.NotEkle)
        {
            if (!string.IsNullOrWhiteSpace(sec.hedefNpcIsmi) &&
                !string.Equals(sec.hedefNpcIsmi.Trim(), npcIsmi.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                DisaridanBilgiAc(sec.hedefNpcIsmi.Trim(), sec.acilanAlan, sec.pcNotu, true);
            }
            else
            {
                BilgiAlaniniAc(durum, sec.acilanAlan, sec.pcNotu);
            }
        }

        BildirVeKaydet(npcIsmi, null);
    }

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
        durum.isimAcik = true;
        durum.samimiyet = Mathf.Clamp(durum.samimiyet + delta, 0, max);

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
        foreach (var kv in durumHaritasi)
        {
            NPCKayitDurumu d = kv.Value;
            if (d == null || !d.tanisildi || d.sonKonusulanGun < 0) continue;

            int gecenGun = gun - d.sonKonusulanGun;
            if (gecenGun >= sogumaBaslamaGunu && d.samimiyet > 0)
            {
                d.samimiyet = Mathf.Max(0, d.samimiyet - sogumaAzalma);
            }
        }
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
            case NPCBilgiAlani.Isim: durum.isimAcik = true; break;
        }

        if (!string.IsNullOrWhiteSpace(notMetni) && !durum.acilanNotlar.Contains(notMetni))
            durum.acilanNotlar.Add(notMetni);
    }

    private void BildirVeKaydet(string npcIsmi, string toastMesaji)
    {
        if (!string.IsNullOrEmpty(toastMesaji) && ToastNotification.Instance != null)
            ToastNotification.Instance.Show(toastMesaji, 3f);
        if (OnNpcBilgisiGuncellendi != null)
            OnNpcBilgisiGuncellendi(npcIsmi);
    }

    // ── Slot bazli SaveSystem koprusu ──

    public void Sifirla()
    {
        durumHaritasi.Clear();
        if (OnNpcBilgisiGuncellendi != null)
            OnNpcBilgisiGuncellendi("");
    }

    public void ApplySave(SaveData data)
    {
        durumHaritasi.Clear();
        if (data != null && data.npcKayitDurumlari != null)
        {
            for (int i = 0; i < data.npcKayitDurumlari.Count; i++)
            {
                NPCKayitDurumu k = data.npcKayitDurumlari[i];
                if (k != null && !string.IsNullOrWhiteSpace(k.npcIsmi))
                    durumHaritasi[k.npcIsmi.Trim()] = k;
            }
        }
        if (OnNpcBilgisiGuncellendi != null)
            OnNpcBilgisiGuncellendi("");
    }

    public void WriteToSave(SaveData data)
    {
        if (data == null) return;
        data.npcKayitDurumlari = new List<NPCKayitDurumu>();
        foreach (var kv in durumHaritasi)
            if (kv.Value != null) data.npcKayitDurumlari.Add(kv.Value);
    }
}
