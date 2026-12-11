// BahceSohbetRadari.cs — Bahce masasi sohbeti: 3 tavirli dedikodu paylasimi + dallanma + V2 samimiyet uyumu
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using System.Collections.Generic;

public class BahceSohbetRadari : MonoBehaviour, ISohbetHedefi, ISohbetDuraklatilabilir
{
    [Tooltip("Bu buyuk masanin ETRAFINDAKI TUM oturma noktalari (orn. 8 nokta).")]
    [SerializeField] private Transform[] masaNoktalari;

    private CustomerController aktifMusteri;
    private NPCKimligi aktifKimlik;

    private List<DedikoduData> aktifPaylasilabilecekler;
    private int aktifNormalSecenekSayisi;
    private DedikoduData tavirBekleyenDedikodu;

    public Transform SohbetTransformuAl() { return transform; }

    public void SohbetIcinDuraklat(float minimumSure = 2f)
    {
        if (aktifMusteri != null) aktifMusteri.SohbetIcinDuraklat(minimumSure);
    }

    public void SohbetiBitir()
    {
        if (aktifMusteri != null) aktifMusteri.SohbetiBitir();
    }

    private CustomerController RastgeleOturaniBul()
    {
        if (masaNoktalari == null || masaNoktalari.Length == 0 || BahceYoneticisi.Instance == null) return null;

        List<CustomerController> oturanlar = new List<CustomerController>();
        foreach (Transform nokta in masaNoktalari)
        {
            if (nokta == null) continue;
            CustomerController oturan = BahceYoneticisi.Instance.GetOturan(nokta);
            if (oturan != null) oturanlar.Add(oturan);
        }

        return oturanlar.Count > 0 ? oturanlar[Random.Range(0, oturanlar.Count)] : null;
    }

    public void SohbetEt()
    {
        if (BahceYoneticisi.Instance == null || BahceSohbetYoneticisi.Instance == null || DialogueBox.Instance == null)
        {
            DevLog.Warning($"🔴 [BAHÇE SOHBET] Eksik referans — BahceYoneticisi={(BahceYoneticisi.Instance == null ? "YOK" : "var")}, BahceSohbetYoneticisi={(BahceSohbetYoneticisi.Instance == null ? "YOK" : "var")}, DialogueBox={(DialogueBox.Instance == null ? "YOK" : "var")}");
            return;
        }

        aktifMusteri = RastgeleOturaniBul();
        if (aktifMusteri == null)
        {
            DevLog.Warning($"🔴 [BAHÇE SOHBET] {masaNoktalari.Length} noktanın hiçbirinde kimse oturmuyor.");
            return;
        }

        aktifKimlik = aktifMusteri.SecilenKimlik;
        if (aktifKimlik == null)
        {
            DevLog.Warning($"🔴 [BAHÇE SOHBET] {aktifMusteri.name} oturuyor ama SecilenKimlik null.");
            return;
        }

        if (aktifMusteri.DigerKisilikAktifMi)
        {
            DigerKisilikLafiGoster();
            return;
        }

        if (DedikoduYoneticisi.Instance != null)
        {
            DedikoduData ogrenilecek = DedikoduYoneticisi.Instance.OgrenilebilecekDedikoduBul(aktifKimlik.musteriIsmi);
            if (ogrenilecek != null)
            {
                DedikoduYoneticisi.Instance.DedikoduOgrenildi(ogrenilecek);
                DedikoduOgrenmeSonucunuGoster(ogrenilecek);
                return;
            }
        }

        BahceSohbetSonucu sonuc = BahceSohbetYoneticisi.Instance.SohbetiBaslat(aktifMusteri, aktifKimlik);
        DevLog.Info($"🟢 [BAHÇE SOHBET] {aktifKimlik.musteriIsmi} ile sohbet başlatılıyor, sonuc={(sonuc == null ? "NULL" : "'" + sonuc.npcMetni + "'")}");
        SonucuGoster(sonuc);
    }

    private void EskiSohbetBildirV2Yoksa()
    {
        if (SamimiyetVeBilgiYoneticisi.Instance != null && aktifKimlik != null &&
            SamimiyetVeBilgiYoneticisi.Instance.VeriAl(aktifKimlik.musteriIsmi) != null)
            return;

        if (SadikMusteriYoneticisi.Instance != null && aktifKimlik != null)
            SadikMusteriYoneticisi.Instance.SohbetEdildi(aktifKimlik.musteriIsmi);
    }

    private void DedikoduOgrenmeSonucunuGoster(DedikoduData ogrenilen)
    {
        aktifMusteri.BahceSohbetiKaydet();
        EskiSohbetBildirV2Yoksa();

        List<string> devamSecenegi = new List<string> { LokalizasyonYardimcisi.SistemMetniCoz("buton_devam_et", "Devam et") };
        aktifPaylasilabilecekler = null;
        aktifNormalSecenekSayisi = 0;

        DialogueBox.Instance.SecenekliGoster(aktifKimlik.musteriIsmi, ogrenilen.OgrenmeMetniCoz(), devamSecenegi, OgrenmeDevamSecildi, ogrenilen.ogrenmeSesi, aktifKimlik.cinsiyet, aktifKimlik.GetYasGrubu());
    }

    private void DigerKisilikLafiGoster()
    {
        aktifMusteri.BahceSohbetiKaydet();
        EskiSohbetBildirV2Yoksa();

        List<string> digerHavuz = aktifKimlik.digerKisilikDiyaloglari;
        string laf = (digerHavuz != null && digerHavuz.Count > 0)
            ? digerHavuz[Random.Range(0, digerHavuz.Count)]
            : "...";

        string isim = !string.IsNullOrEmpty(aktifKimlik.digerKisilikIsmi) ? aktifKimlik.digerKisilikIsmi : aktifKimlik.musteriIsmi;

        aktifPaylasilabilecekler = null;
        aktifNormalSecenekSayisi = 0;
        DialogueBox.Instance.SecenekliGoster(isim, laf, new List<string>(), null, default(SesKlipSeti), aktifKimlik.cinsiyet, aktifKimlik.GetYasGrubu());
    }

    private void OgrenmeDevamSecildi(int index)
    {
        if (aktifMusteri == null || aktifKimlik == null || BahceSohbetYoneticisi.Instance == null) return;
        BahceSohbetSonucu sonuc = BahceSohbetYoneticisi.Instance.SohbetiBaslat(aktifMusteri, aktifKimlik);
        SonucuGoster(sonuc);
    }

    private void SonucuGoster(BahceSohbetSonucu sonuc)
    {
        if (sonuc == null || string.IsNullOrEmpty(sonuc.npcMetni))
        {
            DialogueBox.Instance.Close();
            return;
        }

        aktifMusteri.BahceSohbetiKaydet();
        EskiSohbetBildirV2Yoksa();

        List<string> gosterilecekSecenekler = new List<string>(sonuc.secenekMetinleri);
        List<DedikoduData> paylasilabilecekler = DedikoduYoneticisi.Instance != null
            ? DedikoduYoneticisi.Instance.PaylasilabilecekDedikodularBul(aktifKimlik.musteriIsmi)
            : new List<DedikoduData>();

        aktifNormalSecenekSayisi = gosterilecekSecenekler.Count;
        aktifPaylasilabilecekler = paylasilabilecekler;

        foreach (DedikoduData d in paylasilabilecekler)
            gosterilecekSecenekler.Add("💬 " + LokalizasyonYardimcisi.SistemMetniCoz("buton_dedikodu_paylas", "{0} hakkında bir şey söyle").Replace("{0}", d.kaynakIsim));

        DialogueBox.Instance.SecenekliGoster(aktifKimlik.musteriIsmi, sonuc.npcMetni, gosterilecekSecenekler, SecimYapildi, sonuc.ses, sonuc.cinsiyet, sonuc.yasGrubu);
    }

    private void SecimYapildi(int index)
    {
        if (aktifMusteri == null || aktifKimlik == null || BahceSohbetYoneticisi.Instance == null) return;

        if (index >= aktifNormalSecenekSayisi)
        {
            int dIndex = index - aktifNormalSecenekSayisi;
            if (aktifPaylasilabilecekler != null && dIndex >= 0 && dIndex < aktifPaylasilabilecekler.Count)
            {
                tavirBekleyenDedikodu = aktifPaylasilabilecekler[dIndex];
                TavirSeciminiGoster(tavirBekleyenDedikodu);
            }
            return;
        }

        BahceSohbetSonucu sonuc = BahceSohbetYoneticisi.Instance.SecimYap(aktifMusteri, index, aktifKimlik);
        SonucuGoster(sonuc);
    }

    private void TavirSeciminiGoster(DedikoduData d)
    {
        if (d == null || DialogueBox.Instance == null || aktifKimlik == null) return;

        List<string> tavirlar = new List<string>
        {
            "🗣️ Olduğu gibi anlat (+1)",
            "🕊️ Yumuşat / İyi şekilde söyle (+3)",
            "🔥 Abart / Kışkırt"
        };

        DialogueBox.Instance.SecenekliGoster(
            aktifKimlik.musteriIsmi,
            d.kaynakIsim + " hakkında duyduklarını nasıl aktaracaksın?",
            tavirlar,
            DedikoduTavirSecildi,
            default(SesKlipSeti),
            aktifKimlik.cinsiyet,
            aktifKimlik.GetYasGrubu());
    }

    private void DedikoduTavirSecildi(int index)
    {
        if (tavirBekleyenDedikodu == null || DedikoduYoneticisi.Instance == null || aktifKimlik == null) return;

        DedikoduData d = tavirBekleyenDedikodu;
        tavirBekleyenDedikodu = null;

        DedikoduPaylasimTavri tavir = DedikoduPaylasimTavri.OlduguGibi;
        if (index == 1) tavir = DedikoduPaylasimTavri.Yumusat;
        else if (index == 2) tavir = DedikoduPaylasimTavri.Kiskirt;

        DedikoduYoneticisi.Instance.DedikoduPaylasildi(d, tavir);

        if (!string.IsNullOrEmpty(d.baglananBahceCumleId))
        {
            BahceSohbetSonucu dalSonucu = BahceSohbetYoneticisi.Instance.CumleyeAtla(aktifMusteri, d.baglananBahceCumleId, aktifKimlik);
            if (dalSonucu != null) { SonucuGoster(dalSonucu); return; }
        }

        List<string> bos = new List<string>();
        aktifPaylasilabilecekler = null;
        aktifNormalSecenekSayisi = 0;
        DialogueBox.Instance.SecenekliGoster(aktifKimlik.musteriIsmi, d.TavraGoreTepkiMetniCoz(tavir), bos, null, d.paylasimSesi, aktifKimlik.cinsiyet, aktifKimlik.GetYasGrubu());
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") && PlayerInteraction.Instance != null)
            PlayerInteraction.Instance.RegisterChatTarget(this);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player") && PlayerInteraction.Instance != null)
            PlayerInteraction.Instance.UnregisterChatTarget(this);
    }

    private void OnDisable()
    {
        if (PlayerInteraction.Instance != null)
            PlayerInteraction.Instance.UnregisterChatTarget(this);
    }
}
