// HeykelSistemi.cs — Raf gibi satin alinip gorunur olan heykel kaideleri ve pasif dukkan bonuslari (SaveSlot uyumlu)
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using Madness.Mods;
using System;
using System.Collections.Generic;

public enum HeykelBonusTipi
{
    SatisFiyatiYuzde = 0,     // Orn: 0.10 = +%10 satis fiyati
    MusteriSabriYuzde = 1,    // Orn: 0.15 = +%15 sabir
    StokIndirimiYuzde = 2,    // Orn: 0.10 = -%10 stok maliyeti
    HirsizYavaslatmaYuzde = 3,// Orn: 0.15 = -%15 hirsiz hizi
    GeceHasarYuzde = 4,       // Orn: 0.10 = +%10 gece hasari
    SamimiyetBonus = 5        // Orn: 1 = +1 ekstra samimiyet
}

[CreateAssetMenu(fileName = "YeniHeykel", menuName = "Delilik/Heykel Verisi")]
public class HeykelVerisi : ScriptableObject
{
    [Header("Kimlik")]
    public string heykelId = "heykel_01";
    public string heykelAdi = "Bilgelik Heykeli";
    [TextArea(2, 4)]
    public string aciklama = "Dükkanın havasını değiştirir ve pasif bonus sağlar.";
    public Sprite gorsel;
    public int fiyat = 600;

    [Header("Pasif Bonus")]
    public HeykelBonusTipi bonusTipi = HeykelBonusTipi.SatisFiyatiYuzde;
    [Tooltip("Yuzdelik bonuslar icin 0.10 = %10. SamimiyetBonus icin tam sayi (1 = +1).")]
    public float bonusDegeri = 0.10f;

    [Tooltip("Envanterdeki karsilik gelen esyaId (bos birakilirsa heykelId kullanilir).")]
    public string envanterEsyaId = "";

    public string EsyaKimligiAl() => string.IsNullOrWhiteSpace(envanterEsyaId) ? heykelId : envanterEsyaId.Trim();
}

[Serializable]
public class HeykelKaideKaydi
{
    public string kaideId = "";
    public bool acikMi = false;
    public string atananHeykelId = "";
}

/// <summary>
/// Sahnede raf gibi yerlestirilir. Baslangicta gizli/kilitli durur; satin alindiginda gorunur olur
/// ve envanterden/magazadan bir Heykel ataninca pasif bonusu devreye girer.
/// </summary>
public class HeykelKaidesi : MonoBehaviour
{
    [Header("Kaide Kimligi")]
    [SerializeField] private string kaideId = "kaide_01";
    [SerializeField] private int acilisFiyati = 450;

    [Header("Gorseller")]
    [Tooltip("Kaide acilinca gorunur olacak kok obje (bos birakilirsa bu GameObject).")]
    [SerializeField] private GameObject kaideGorselKoku;
    [Tooltip("Atanan heykelin sprite'inin cizilecegi SpriteRenderer.")]
    [SerializeField] private SpriteRenderer heykelRenderer;

    public string KaideId => kaideId;
    public int AcilisFiyati => acilisFiyati;
    public bool AcikMi { get; private set; }
    public string AtananHeykelId { get; private set; } = "";

    private void Start()
    {
        if (HeykelYoneticisi.Instance != null)
            HeykelYoneticisi.Instance.KaideKaydet(this);
        GorseliGuncelle();
    }

    public void DurumuUygula(bool acik, string heykelId)
    {
        AcikMi = acik;
        AtananHeykelId = heykelId ?? "";
        GorseliGuncelle();
    }

    public void GorseliGuncelle()
    {
        if (kaideGorselKoku != null)
            kaideGorselKoku.SetActive(AcikMi);

        if (heykelRenderer != null)
        {
            HeykelVerisi veri = (!string.IsNullOrWhiteSpace(AtananHeykelId) && HeykelYoneticisi.Instance != null)
                ? HeykelYoneticisi.Instance.HeykelVerisiAl(AtananHeykelId)
                : null;
            heykelRenderer.sprite = veri != null ? veri.gorsel : null;
            heykelRenderer.enabled = AcikMi && heykelRenderer.sprite != null;
        }
    }
}

public class HeykelYoneticisi : MonoBehaviour
{
    public static HeykelYoneticisi Instance { get; private set; }

    [Header("Heykel Katalogu")]
    [SerializeField] private List<HeykelVerisi> heykeller = new List<HeykelVerisi>();
    [SerializeField] private bool resourcesOtomatikYukle = true;

    [Header("Sahnedeki Kaideler (Opsiyonel — otomatik de bulunur)")]
    [SerializeField] private List<HeykelKaidesi> sahneKaideleri = new List<HeykelKaidesi>();

    private readonly Dictionary<string, HeykelVerisi> heykelHaritasi =
        new Dictionary<string, HeykelVerisi>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, HeykelKaidesi> kaideHaritasi =
        new Dictionary<string, HeykelKaidesi>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, HeykelKaideKaydi> kayitHaritasi =
        new Dictionary<string, HeykelKaideKaydi>(StringComparer.OrdinalIgnoreCase);

    public event Action OnHeykelDurumuDegisti;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        VerileriYukle();
        SahneKaideleriniTara();
    }

    private void Start()
    {
        if (ModRuntime.Instance != null)
        {
            ModRuntime.Instance.OnModsChanged += VerileriYukle;
            VerileriYukle();
        }
    }

    private void OnDestroy()
    {
        if (ModRuntime.Instance != null)
            ModRuntime.Instance.OnModsChanged -= VerileriYukle;
    }

    public void VerileriYukle()
    {
        heykelHaritasi.Clear();
        if (heykeller != null)
            for (int i = 0; i < heykeller.Count; i++) HeykelKaydet(heykeller[i]);

        if (resourcesOtomatikYukle)
        {
            HeykelVerisi[] res = Resources.LoadAll<HeykelVerisi>("");
            if (res != null)
                for (int i = 0; i < res.Length; i++) HeykelKaydet(res[i]);
        }

        IReadOnlyList<ModExpandedStatueDto> modHeykeller = ModExpandedLoader.LoadedStatues;
        if (modHeykeller != null)
        {
            for (int i = 0; i < modHeykeller.Count; i++)
            {
                ModExpandedStatueDto dto = modHeykeller[i];
                if (dto == null || string.IsNullOrWhiteSpace(dto.heykelId)) continue;

                HeykelVerisi runtime = ScriptableObject.CreateInstance<HeykelVerisi>();
                runtime.heykelId = dto.heykelId.Trim();
                runtime.heykelAdi = string.IsNullOrWhiteSpace(dto.heykelAdi) ? runtime.heykelId : dto.heykelAdi;
                runtime.aciklama = dto.aciklama ?? "";
                runtime.fiyat = Mathf.Max(0, dto.fiyat);
                runtime.bonusDegeri = dto.bonusDegeri;
                runtime.envanterEsyaId = string.IsNullOrWhiteSpace(dto.envanterEsyaId) ? runtime.heykelId : dto.envanterEsyaId;

                if (!string.IsNullOrWhiteSpace(dto.bonusTipi) &&
                    Enum.TryParse(dto.bonusTipi, true, out HeykelBonusTipi bt))
                    runtime.bonusTipi = bt;

                if (ModContentOverride.TryGet<Sprite>("statue_" + runtime.heykelId, out Sprite sp) && sp != null)
                    runtime.gorsel = sp;

                HeykelKaydet(runtime);
            }
        }
    }

    private void HeykelKaydet(HeykelVerisi v)
    {
        if (v == null || string.IsNullOrWhiteSpace(v.heykelId)) return;
        heykelHaritasi[v.heykelId.Trim()] = v;
    }

    private void SahneKaideleriniTara()
    {
        if (sahneKaideleri != null)
            for (int i = 0; i < sahneKaideleri.Count; i++) KaideKaydet(sahneKaideleri[i]);

        HeykelKaidesi[] bulunanlar = FindObjectsByType<HeykelKaidesi>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < bulunanlar.Length; i++) KaideKaydet(bulunanlar[i]);
    }

    public void KaideKaydet(HeykelKaidesi kaide)
    {
        if (kaide == null || string.IsNullOrWhiteSpace(kaide.KaideId)) return;
        string id = kaide.KaideId.Trim();
        kaideHaritasi[id] = kaide;
        if (kayitHaritasi.TryGetValue(id, out HeykelKaideKaydi kayit))
            kaide.DurumuUygula(kayit.acikMi, kayit.atananHeykelId);
    }

    public HeykelVerisi HeykelVerisiAl(string heykelId)
    {
        if (string.IsNullOrWhiteSpace(heykelId)) return null;
        return heykelHaritasi.TryGetValue(heykelId.Trim(), out HeykelVerisi v) ? v : null;
    }

    /// <summary>Yeni bir heykel satin alir ve 24 slotlu envantere (veya dogrudan bos kaideye) ekler.</summary>
    public bool TryHeykelSatinAl(string heykelId)
    {
        HeykelVerisi veri = HeykelVerisiAl(heykelId);
        if (veri == null) return false;

        int fiyat = veri.fiyat;
        if (SatinAlmaEnflasyonYoneticisi.Instance != null)
            fiyat = SatinAlmaEnflasyonYoneticisi.Instance.UygulaVergi(fiyat);

        if (EconomyManager.Instance == null || !EconomyManager.Instance.TrySpendGold(fiyat))
        {
            if (ToastNotification.Instance != null) ToastNotification.Instance.Show("Yeterli paran yok.", 2.5f);
            return false;
        }

        if (EnvanterYoneticisi.Instance != null)
        {
            int sigmayan = EnvanterYoneticisi.Instance.EsyaEkle(veri.EsyaKimligiAl(), 1);
            if (sigmayan > 0)
            {
                EconomyManager.Instance.AddGold(fiyat); // iade
                if (ToastNotification.Instance != null) ToastNotification.Instance.Show("Envanter dolu! (24 slot)", 3f);
                return false;
            }
        }

        if (AudioManager.Instance != null) AudioManager.Instance.PlayPurchase();
        if (SatinAlmaEnflasyonYoneticisi.Instance != null) SatinAlmaEnflasyonYoneticisi.Instance.SatinAlmaKaydet();
        if (ToastNotification.Instance != null)
            ToastNotification.Instance.Show(veri.heykelAdi + " satın alındı! Kaideye yerleştirebilirsin.", 3f);
        return true;
    }

    /// <summary>Raf acar gibi siradaki kilitli heykel kaidesini satin alip gorunur yapar.</summary>
    public bool TryKaideAc(string kaideId)
    {
        if (string.IsNullOrWhiteSpace(kaideId) || !kaideHaritasi.TryGetValue(kaideId.Trim(), out HeykelKaidesi kaide))
            return false;
        if (kaide.AcikMi) return false;

        int fiyat = kaide.AcilisFiyati;
        if (SatinAlmaEnflasyonYoneticisi.Instance != null)
            fiyat = SatinAlmaEnflasyonYoneticisi.Instance.UygulaVergi(fiyat);

        if (EconomyManager.Instance == null || !EconomyManager.Instance.TrySpendGold(fiyat))
        {
            if (ToastNotification.Instance != null) ToastNotification.Instance.Show("Yeterli paran yok.", 2.5f);
            return false;
        }

        kaide.DurumuUygula(true, "");
        kayitHaritasi[kaide.KaideId] = new HeykelKaideKaydi { kaideId = kaide.KaideId, acikMi = true, atananHeykelId = "" };

        if (AudioManager.Instance != null) AudioManager.Instance.PlayPurchase();
        if (SatinAlmaEnflasyonYoneticisi.Instance != null) SatinAlmaEnflasyonYoneticisi.Instance.SatinAlmaKaydet();
        if (ToastNotification.Instance != null) ToastNotification.Instance.Show("Heykel kaidesi açıldı!", 3f);
        OnHeykelDurumuDegisti?.Invoke();
        return true;
    }

    public bool BosKaideyeHeykelAta(string heykelId)
    {
        foreach (var kv in kaideHaritasi)
        {
            if (kv.Value != null && kv.Value.AcikMi && string.IsNullOrWhiteSpace(kv.Value.AtananHeykelId))
                return TryKaideyeHeykelAta(kv.Key, heykelId);
        }
        if (ToastNotification.Instance != null)
            ToastNotification.Instance.Show("Boş heykel kaidesi yok! Önce yeni bir kaide aç.", 3f);
        return false;
    }

    /// <summary>Envanterdeki heykeli secili kaideye yerlestirir. Eski heykel varsa envantere geri doner.</summary>
    public bool TryKaideyeHeykelAta(string kaideId, string heykelId)
    {
        if (string.IsNullOrWhiteSpace(kaideId) || !kaideHaritasi.TryGetValue(kaideId.Trim(), out HeykelKaidesi kaide))
            return false;
        if (!kaide.AcikMi) return false;

        HeykelVerisi yeni = HeykelVerisiAl(heykelId);
        if (yeni == null) return false;

        if (EnvanterYoneticisi.Instance != null && !EnvanterYoneticisi.Instance.EsyaCikar(yeni.EsyaKimligiAl(), 1))
            return false;

        // Kaidede onceki heykel varsa envantere iade et
        if (!string.IsNullOrWhiteSpace(kaide.AtananHeykelId) && EnvanterYoneticisi.Instance != null)
        {
            HeykelVerisi eski = HeykelVerisiAl(kaide.AtananHeykelId);
            if (eski != null) EnvanterYoneticisi.Instance.EsyaEkle(eski.EsyaKimligiAl(), 1);
        }

        kaide.DurumuUygula(true, yeni.heykelId);
        kayitHaritasi[kaide.KaideId] = new HeykelKaideKaydi { kaideId = kaide.KaideId, acikMi = true, atananHeykelId = yeni.heykelId };

        if (UnusedMechanicsHooks.Instance != null)
            UnusedMechanicsHooks.Instance.TryPlaceDecoration(yeni.heykelId);

        if (ToastNotification.Instance != null)
            ToastNotification.Instance.Show(yeni.heykelAdi + " kaideye yerleştirildi! Bonusu aktif.", 3.5f);

        OnHeykelDurumuDegisti?.Invoke();
        return true;
    }

    // ── Pasif Bonus Hesaplayicilari ──

    public float ToplamBonusAl(HeykelBonusTipi tip)
    {
        float toplam = 0f;
        foreach (var kv in kayitHaritasi)
        {
            HeykelKaideKaydi k = kv.Value;
            if (k == null || !k.acikMi || string.IsNullOrWhiteSpace(k.atananHeykelId)) continue;
            HeykelVerisi v = HeykelVerisiAl(k.atananHeykelId);
            if (v != null && v.bonusTipi == tip) toplam += v.bonusDegeri;
        }
        return toplam;
    }

    public float SatisFiyatCarpaniAl() => 1f + Mathf.Max(0f, ToplamBonusAl(HeykelBonusTipi.SatisFiyatiYuzde));
    public float MusteriSabirCarpaniAl() => 1f + Mathf.Max(0f, ToplamBonusAl(HeykelBonusTipi.MusteriSabriYuzde));
    public float StokMaliyetCarpaniAl() => Mathf.Clamp(1f - Mathf.Max(0f, ToplamBonusAl(HeykelBonusTipi.StokIndirimiYuzde)), 0.35f, 1f);
    public float HirsizHizCarpaniAl() => Mathf.Clamp(1f - Mathf.Max(0f, ToplamBonusAl(HeykelBonusTipi.HirsizYavaslatmaYuzde)), 0.35f, 1f);
    public float GeceHasarCarpaniAl() => 1f + Mathf.Max(0f, ToplamBonusAl(HeykelBonusTipi.GeceHasarYuzde));
    public int SamimiyetEkstraAl() => Mathf.RoundToInt(Mathf.Max(0f, ToplamBonusAl(HeykelBonusTipi.SamimiyetBonus)));

    // ── Slot bazli SaveSystem koprusu ──

    public void Sifirla()
    {
        kayitHaritasi.Clear();
        foreach (var kv in kaideHaritasi)
            if (kv.Value != null) kv.Value.DurumuUygula(false, "");
        OnHeykelDurumuDegisti?.Invoke();
    }

    public void ApplySave(SaveData data)
    {
        Sifirla();
        if (data != null && data.heykelKaideleri != null)
        {
            for (int i = 0; i < data.heykelKaideleri.Count; i++)
            {
                HeykelKaideKaydi k = data.heykelKaideleri[i];
                if (k == null || string.IsNullOrWhiteSpace(k.kaideId)) continue;
                string id = k.kaideId.Trim();
                kayitHaritasi[id] = new HeykelKaideKaydi { kaideId = id, acikMi = k.acikMi, atananHeykelId = k.atananHeykelId ?? "" };
                if (kaideHaritasi.TryGetValue(id, out HeykelKaidesi kaide) && kaide != null)
                    kaide.DurumuUygula(k.acikMi, k.atananHeykelId);
            }
        }
        OnHeykelDurumuDegisti?.Invoke();
    }

    public void WriteToSave(SaveData data)
    {
        if (data == null) return;
        data.heykelKaideleri = new List<HeykelKaideKaydi>();
        foreach (var kv in kayitHaritasi)
        {
            if (kv.Value == null) continue;
            data.heykelKaideleri.Add(new HeykelKaideKaydi
            {
                kaideId = kv.Value.kaideId,
                acikMi = kv.Value.acikMi,
                atananHeykelId = kv.Value.atananHeykelId
            });
        }
    }
}
