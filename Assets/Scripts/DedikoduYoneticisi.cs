// DedikoduYoneticisi.cs — Gunduz 2.0 V2.3: 3 tavirli paylasim + V2 Samimiyet senkronu + ModExpandedLoader dedikodu koprusu
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using Madness.Mods;
using System;
using System.Collections.Generic;

public class DedikoduYoneticisi : MonoBehaviour
{
    public static DedikoduYoneticisi Instance { get; private set; }

    [Header("Tum Dedikodu Verileri")]
    [SerializeField] private List<DedikoduData> tumDedikodular = new List<DedikoduData>();

    private readonly List<DedikoduData> aktifDedikodular = new List<DedikoduData>();
    private readonly List<DedikoduData> runtimeModDedikodular = new List<DedikoduData>();
    private readonly HashSet<string> ogrenilenler = new HashSet<string>();
    private readonly HashSet<string> paylasilanlar = new HashSet<string>();
    private readonly Dictionary<string, List<string>> acilanDiyaloglar = new Dictionary<string, List<string>>();
    private readonly Dictionary<string, int> kusenNpcler = new Dictionary<string, int>();

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DedikodulariKur();
    }

    private void Start()
    {
        if (ModRuntime.Instance != null)
        {
            ModRuntime.Instance.OnModsChanged += DedikodulariKur;
            DedikodulariKur();
        }
    }

    private void OnDestroy()
    {
        if (ModRuntime.Instance != null)
            ModRuntime.Instance.OnModsChanged -= DedikodulariKur;

        RuntimeDedikodulariTemizle();
    }

    private void RuntimeDedikodulariTemizle()
    {
        for (int i = 0; i < runtimeModDedikodular.Count; i++)
            if (runtimeModDedikodular[i] != null) Destroy(runtimeModDedikodular[i]);
        runtimeModDedikodular.Clear();
    }

    public void DedikodulariKur()
    {
        RuntimeDedikodulariTemizle();
        aktifDedikodular.Clear();
        HashSet<string> gorulen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (tumDedikodular != null)
        {
            for (int i = 0; i < tumDedikodular.Count; i++)
            {
                DedikoduData d = tumDedikodular[i];
                if (!GecerliMi(d)) continue;
                gorulen.Add(d.dedikoduId.Trim());
                aktifDedikodular.Add(d);
            }
        }

        // MadModder .madnessmod paketlerinden gelen dedikodulari canli DedikoduData olarak ekle
        IReadOnlyList<ModExpandedGossipDto> modlar = ModExpandedLoader.LoadedGossips;
        if (modlar != null)
        {
            for (int i = 0; i < modlar.Count; i++)
            {
                ModExpandedGossipDto g = modlar[i];
                if (g == null || string.IsNullOrWhiteSpace(g.dedikoduId)) continue;
                string id = g.dedikoduId.Trim();
                if (!gorulen.Add(id)) continue;

                DedikoduData runtimeData = ScriptableObject.CreateInstance<DedikoduData>();
                runtimeData.dedikoduId = id;
                runtimeData.minimumGun = Mathf.Max(1, g.minimumGun);
                runtimeData.hedefBinaId = g.hedefBinaId ?? "";
                runtimeData.kaynakIsim = g.kaynakIsim ?? "";
                runtimeData.hedefIsim = g.hedefIsim ?? "";
                runtimeData.ogrenmeMetni = g.ogrenmeMetni ?? "";
                runtimeData.paylasimTepkiMetni = g.paylasimTepkiMetni ?? "";
                runtimeData.yumusatTepkiMetni = g.yumusatTepkiMetni ?? "";
                runtimeData.kiskirtTepkiMetni = g.kiskirtTepkiMetni ?? "";
                runtimeData.kaynakIliskiEtkisi = 3;
                runtimeData.yumusatIliskiEtkisi = 5;
                runtimeData.kiskirtIliskiEtkisi = -3;
                runtimeData.yumusatEtkiDegeri = g.yumusatEtkiDegeri;
                runtimeData.kiskirtEtkiDegeri = g.kiskirtEtkiDegeri;

                if (!string.IsNullOrWhiteSpace(g.yumusatEtkisi) &&
                    Enum.TryParse(g.yumusatEtkisi, true, out DedikoduMekanikEtkisi yEtki))
                    runtimeData.yumusatEtkisi = yEtki;

                if (!string.IsNullOrWhiteSpace(g.kiskirtEtkisi) &&
                    Enum.TryParse(g.kiskirtEtkisi, true, out DedikoduMekanikEtkisi kEtki))
                    runtimeData.kiskirtEtkisi = kEtki;

                runtimeModDedikodular.Add(runtimeData);
                aktifDedikodular.Add(runtimeData);
            }
        }
    }

    private bool GecerliMi(DedikoduData d)
    {
        return d != null && !string.IsNullOrEmpty(d.dedikoduId);
    }

    private int AktifGun()
    {
        return GameManager.Instance != null ? GameManager.Instance.CurrentDay : 1;
    }

    public DedikoduData OgrenilebilecekDedikoduBul(string kaynakIsim)
    {
        if (string.IsNullOrEmpty(kaynakIsim)) return null;
        int gun = AktifGun();

        for (int i = 0; i < aktifDedikodular.Count; i++)
        {
            DedikoduData d = aktifDedikodular[i];
            if (GecerliMi(d) && string.Equals(d.kaynakIsim, kaynakIsim, StringComparison.OrdinalIgnoreCase) &&
                gun >= Mathf.Max(1, d.minimumGun) &&
                !ogrenilenler.Contains(d.dedikoduId))
                return d;
        }
        return null;
    }

    public void DedikoduOgrenildi(DedikoduData d)
    {
        if (!GecerliMi(d) || ogrenilenler.Contains(d.dedikoduId)) return;

        ogrenilenler.Add(d.dedikoduId);
        DevLog.Info("[DEDIKODU] Ogrenildi: '" + d.dedikoduId + "' (" + d.kaynakIsim + " -> " + d.hedefIsim + ")");

        if (d.kaynakIliskiEtkisi != 0)
        {
            if (SamimiyetVeBilgiYoneticisi.Instance != null)
                SamimiyetVeBilgiYoneticisi.Instance.DedikoduSamimiyetUygula(d.kaynakIsim, false);
            else if (SadikMusteriYoneticisi.Instance != null)
                SadikMusteriYoneticisi.Instance.DisaridanPuanEkle(d.kaynakIsim, d.kaynakIliskiEtkisi);
        }

        if (!string.IsNullOrWhiteSpace(d.hedefIsim) && SamimiyetVeBilgiYoneticisi.Instance != null)
        {
            string not = d.kaynakIsim + " dedikodusu: " + d.OgrenmeMetniCoz();
            SamimiyetVeBilgiYoneticisi.Instance.DisaridanBilgiAc(d.hedefIsim, NPCBilgiAlani.Isim, not, true);
        }

        if (!string.IsNullOrWhiteSpace(d.hedefBinaId) && MahalleBinaYoneticisi.Instance != null)
        {
            MahalleBinaYoneticisi.Instance.BinaKesfiAc(d.hedefBinaId, d.dedikoduId, d.OgrenmeMetniCoz());
        }
    }

    public List<DedikoduData> PaylasilabilecekDedikodularBul(string hedefIsim)
    {
        List<DedikoduData> sonuc = new List<DedikoduData>();
        if (string.IsNullOrEmpty(hedefIsim)) return sonuc;

        for (int i = 0; i < aktifDedikodular.Count; i++)
        {
            DedikoduData d = aktifDedikodular[i];
            if (GecerliMi(d) && string.Equals(d.hedefIsim, hedefIsim, StringComparison.OrdinalIgnoreCase) &&
                ogrenilenler.Contains(d.dedikoduId) && !paylasilanlar.Contains(d.dedikoduId))
                sonuc.Add(d);
        }
        return sonuc;
    }

    public void DedikoduPaylasildi(DedikoduData d)
    {
        DedikoduPaylasildi(d, DedikoduPaylasimTavri.OlduguGibi);
    }

    public void DedikoduPaylasildi(DedikoduData d, DedikoduPaylasimTavri tavir)
    {
        if (!GecerliMi(d) || paylasilanlar.Contains(d.dedikoduId)) return;

        paylasilanlar.Add(d.dedikoduId);
        DevLog.Info("[DEDIKODU] Paylasildi (" + tavir + "): '" + d.dedikoduId + "' -> " + d.hedefIsim);

        int iliskiDegisimi = d.hedefIliskiEtkisi;
        DedikoduMekanikEtkisi mekanikEtki = DedikoduMekanikEtkisi.Yok;
        int etkiDegeri = 0;

        if (tavir == DedikoduPaylasimTavri.Yumusat)
        {
            iliskiDegisimi = d.yumusatIliskiEtkisi;
            mekanikEtki = d.yumusatEtkisi;
            etkiDegeri = d.yumusatEtkiDegeri;
        }
        else if (tavir == DedikoduPaylasimTavri.Kiskirt)
        {
            iliskiDegisimi = d.kiskirtIliskiEtkisi;
            mekanikEtki = d.kiskirtEtkisi;
            etkiDegeri = d.kiskirtEtkiDegeri;
        }

        if (!string.IsNullOrEmpty(d.hedefIsim))
        {
            if (SamimiyetVeBilgiYoneticisi.Instance != null)
            {
                if (tavir == DedikoduPaylasimTavri.Yumusat)
                    SamimiyetVeBilgiYoneticisi.Instance.DedikoduSamimiyetUygula(d.hedefIsim, true);
                else if (tavir == DedikoduPaylasimTavri.Kiskirt)
                    SamimiyetVeBilgiYoneticisi.Instance.SamimiyetDegistir(d.hedefIsim, iliskiDegisimi < 0 ? iliskiDegisimi : -3);
                else
                    SamimiyetVeBilgiYoneticisi.Instance.DedikoduSamimiyetUygula(d.hedefIsim, false);
            }
            else if (iliskiDegisimi != 0 && SadikMusteriYoneticisi.Instance != null)
            {
                SadikMusteriYoneticisi.Instance.DisaridanPuanEkle(d.hedefIsim, iliskiDegisimi);
            }
        }

        if (d.paylasimSonrasiDiyaloglar != null && d.paylasimSonrasiDiyaloglar.Count > 0)
        {
            if (!acilanDiyaloglar.ContainsKey(d.hedefIsim))
                acilanDiyaloglar[d.hedefIsim] = new List<string>();
            acilanDiyaloglar[d.hedefIsim].AddRange(d.paylasimSonrasiDiyaloglar);
        }

        MekanikEtkiUygula(d, mekanikEtki, etkiDegeri);
    }

    private void MekanikEtkiUygula(DedikoduData d, DedikoduMekanikEtkisi etki, int deger)
    {
        switch (etki)
        {
            case DedikoduMekanikEtkisi.PiyasaTrendi:
                if (GunlukOlayYoneticisi.Instance != null)
                {
                    GunlukOlayYoneticisi.Instance.YarinIcinOlayPlanla(GunlukOlayTipi.SehirdeTrend, deger);
                    if (ToastNotification.Instance != null)
                        ToastNotification.Instance.Show("Dedikodu yayildi! Yarin sehirde yeni bir kitap trendi patlayacak.", 3.5f);
                }
                break;

            case DedikoduMekanikEtkisi.HirsizIhbari:
                if (GunlukOlayYoneticisi.Instance != null)
                {
                    GunlukOlayYoneticisi.Instance.YarinIcinOlayPlanla(GunlukOlayTipi.HirsizCetesiGunu);
                    if (ToastNotification.Instance != null)
                        ToastNotification.Instance.Show("Istihbarat alindi: Yarin hirsizlar tetikte olacak (2x yakalama odulu).", 3.5f);
                }
                break;

            case DedikoduMekanikEtkisi.GeceCanDestegi:
                if (PlayerStats.Instance != null)
                {
                    int heal = Mathf.Max(1, deger);
                    PlayerStats.Instance.Heal(heal);
                    if (ToastNotification.Instance != null)
                        ToastNotification.Instance.Show(d.hedefIsim + " sana sicak bir ikram birakti (+" + heal + " Can).", 3f);
                }
                break;

            case DedikoduMekanikEtkisi.HedefKuser:
                if (!string.IsNullOrEmpty(d.hedefIsim))
                {
                    int kusGun = Mathf.Max(1, deger);
                    kusenNpcler[d.hedefIsim] = AktifGun() + kusGun;
                    if (ToastNotification.Instance != null)
                        ToastNotification.Instance.Show(d.hedefIsim + " bozuldu! " + kusGun + " gun ugramayabilir.", 3f);
                }
                break;

            case DedikoduMekanikEtkisi.BinaKesfiAc:
                if (!string.IsNullOrWhiteSpace(d.hedefBinaId) && MahalleBinaYoneticisi.Instance != null)
                    MahalleBinaYoneticisi.Instance.BinaKesfiAc(d.hedefBinaId, d.dedikoduId, d.OgrenmeMetniCoz());
                break;
        }
    }

    public bool MusteriKusMu(string musteriIsmi)
    {
        if (string.IsNullOrEmpty(musteriIsmi)) return false;
        int bitisGunu;
        if (!kusenNpcler.TryGetValue(musteriIsmi, out bitisGunu)) return false;
        if (AktifGun() >= bitisGunu)
        {
            kusenNpcler.Remove(musteriIsmi);
            return false;
        }
        return true;
    }

    public List<string> EkDiyaloglariAl(string musteriIsmi)
    {
        List<string> liste;
        if (!string.IsNullOrEmpty(musteriIsmi) && acilanDiyaloglar.TryGetValue(musteriIsmi, out liste)) return liste;
        return null;
    }

    public void ApplySave(SaveData data)
    {
        ogrenilenler.Clear();
        paylasilanlar.Clear();
        acilanDiyaloglar.Clear();
        kusenNpcler.Clear();

        if (data == null || data.dedikoduKayitlari == null) return;

        for (int i = 0; i < data.dedikoduKayitlari.Count; i++)
        {
            DedikoduKaydi kayit = data.dedikoduKayitlari[i];
            if (kayit == null || string.IsNullOrEmpty(kayit.dedikoduId)) continue;

            if (kayit.ogrenildi) ogrenilenler.Add(kayit.dedikoduId);
            if (kayit.paylasildi)
            {
                paylasilanlar.Add(kayit.dedikoduId);

                DedikoduData d = aktifDedikodular.Find(x => GecerliMi(x) && x.dedikoduId == kayit.dedikoduId);
                if (d != null && !string.IsNullOrEmpty(d.hedefIsim) &&
                    d.paylasimSonrasiDiyaloglar != null && d.paylasimSonrasiDiyaloglar.Count > 0)
                {
                    if (!acilanDiyaloglar.ContainsKey(d.hedefIsim))
                        acilanDiyaloglar[d.hedefIsim] = new List<string>();
                    acilanDiyaloglar[d.hedefIsim].AddRange(d.paylasimSonrasiDiyaloglar);
                }
            }
        }
    }

    public void WriteToSave(SaveData data)
    {
        if (data == null) return;

        HashSet<string> tumIdler = new HashSet<string>(ogrenilenler);
        tumIdler.UnionWith(paylasilanlar);

        data.dedikoduKayitlari = new List<DedikoduKaydi>();
        foreach (string id in tumIdler)
        {
            data.dedikoduKayitlari.Add(new DedikoduKaydi
            {
                dedikoduId = id,
                ogrenildi = ogrenilenler.Contains(id),
                paylasildi = paylasilanlar.Contains(id)
            });
        }
    }
}
