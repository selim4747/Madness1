// MusteriSohbetRadari.cs — Magaza sohbeti: V2 Sirali Diyalog + Tek Seferlik Secimli An + Sikilma + 3 Tavirli Dedikodu
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using System.Collections.Generic;

public class MusteriSohbetRadari : MonoBehaviour, ISohbetHedefi, ISohbetDuraklatilabilir
{
    private NPCKimligi musteriKimligi;
    private CustomerController musteriScripti;

    private List<DedikoduData> aktifPaylasilabilecekler;
    private DedikoduData tavirBekleyenDedikodu;
    private SecimliOlayBlogu aktifSecimliOlay;

    public Transform SohbetTransformuAl() { return transform; }

    public void SohbetEt()
    {
        musteriScripti = GetComponentInParent<CustomerController>();
        if (musteriScripti != null) musteriKimligi = musteriScripti.SecilenKimlik;
        if (musteriKimligi == null) return;

        // MAGAZA disinda (bahcedeyse) bu radar hic konusmaz — o is BahceSohbetRadari'de.
        if (musteriScripti.BahcedeMi) return;

        // Coklu kisilik aktifse: normal/V2/dedikodu atlanir, sadece diger kisilik lafi gosterilir.
        if (musteriScripti.DigerKisilikAktifMi)
        {
            string digerLaf = NormalLafSecVeIsaretle();
            if (!string.IsNullOrEmpty(digerLaf)) GosterTekSatir(digerLaf);
            return;
        }

        // 1) DEDIKODU OGRENME: bu kisiden henuz ogrenilmemis bir dedikodu varsa once onu ogren.
        if (DedikoduYoneticisi.Instance != null)
        {
            DedikoduData ogrenilecek = DedikoduYoneticisi.Instance.OgrenilebilecekDedikoduBul(musteriKimligi.musteriIsmi);
            if (ogrenilecek != null)
            {
                DedikoduYoneticisi.Instance.DedikoduOgrenildi(ogrenilecek);
                EskiSohbetBildirV2Yoksa();
                GosterTekSatir(ogrenilecek.OgrenmeMetniCoz(), ogrenilecek.ogrenmeSesi);
                return;
            }
        }

        // 2) DEDIKODU PAYLASIMI: bu kisiyle paylasilabilecek dedikodu varsa secenek sun (yaninda normal sohbet hakki da dursun).
        List<DedikoduData> paylasilabilecekler = DedikoduYoneticisi.Instance != null
            ? DedikoduYoneticisi.Instance.PaylasilabilecekDedikodularBul(musteriKimligi.musteriIsmi)
            : null;

        if (paylasilabilecekler != null && paylasilabilecekler.Count > 0 && DialogueBox.Instance != null)
        {
            aktifPaylasilabilecekler = paylasilabilecekler;
            List<string> secenekler = new List<string>();
            for (int i = 0; i < paylasilabilecekler.Count; i++)
            {
                DedikoduData d = paylasilabilecekler[i];
                secenekler.Add("💬 " + LokalizasyonYardimcisi.SistemMetniCoz("buton_dedikodu_paylas", "{0} hakkında bir şey söyle").Replace("{0}", d.kaynakIsim));
            }
            secenekler.Add("🗨️ Normal sohbet et");

            DialogueBox.Instance.SecenekliGoster(
                GosterilenIsim(),
                "Bir şey mi söyleyecektin?",
                secenekler,
                DedikoduVeyaNormalSecildi,
                default(SesKlipSeti),
                musteriKimligi.cinsiyet,
                musteriKimligi.GetYasGrubu());
            return;
        }

        // 3) NORMAL SOHBET: V2 NPCBilgiData varsa yeni sistem, yoksa eski ozelDiyaloglar yedegi.
        NormalSohbetiBaslat();
    }

    private void NormalSohbetiBaslat()
    {
        if (musteriKimligi == null) return;

        // V2 SISTEMI: Sirali Olay (1 hak) / Tek Seferlik Secimli An / Genel Sohbet / Kisiye Ozel Sikilma
        if (SamimiyetVeBilgiYoneticisi.Instance != null &&
            SamimiyetVeBilgiYoneticisi.Instance.VeriAl(musteriKimligi.musteriIsmi) != null)
        {
            GunlukKonusmaSonucu sonuc = SamimiyetVeBilgiYoneticisi.Instance.KonusmaBaslat(musteriKimligi.musteriIsmi);
            if (sonuc == null) return;

            switch (sonuc.tip)
            {
                case KonusmaSonucTipi.TekSeferlikSecimli:
                    SecimliOlayiGoster(sonuc.secimliOlay);
                    return;

                case KonusmaSonucTipi.SiraliOlay:
                    SiraliOlayiGoster(sonuc.siraliOlay);
                    return;

                case KonusmaSonucTipi.GenelSohbet:
                case KonusmaSonucTipi.Sikildi:
                    if (!string.IsNullOrEmpty(sonuc.tekSatirMetin))
                        GosterTekSatir(sonuc.tekSatirMetin);
                    return;
            }
        }

        // ESKI SISTEM YEDEGI (Henuz V2 NPCBilgiData karti olusturulmamis NPC'ler icin)
        string normalLaf = NormalLafSecVeIsaretle();
        if (string.IsNullOrEmpty(normalLaf)) return;

        EskiSohbetBildirV2Yoksa();
        GosterTekSatir(normalLaf);
    }

    private void SiraliOlayiGoster(SiraliOlayBlogu olay)
    {
        if (olay == null || olay.satirlar == null || olay.satirlar.Count == 0 || DialogueBox.Instance == null)
            return;

        List<DialogueLine> satirlar = new List<DialogueLine>();
        string isim = GosterilenIsim();
        Cinsiyet cinsiyet = musteriKimligi != null ? musteriKimligi.cinsiyet : Cinsiyet.Erkek;
        YasGrubu yas = musteriKimligi != null ? musteriKimligi.GetYasGrubu() : YasGrubu.Yetiskin;

        for (int i = 0; i < olay.satirlar.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(olay.satirlar[i])) continue;
            satirlar.Add(new DialogueLine
            {
                speakerName = isim,
                text = olay.satirlar[i],
                konusanCinsiyeti = cinsiyet,
                konusanYasGrubu = yas
            });
        }

        if (satirlar.Count > 0)
            DialogueBox.Instance.Show(satirlar);
    }

    private void SecimliOlayiGoster(SecimliOlayBlogu olay)
    {
        if (olay == null || DialogueBox.Instance == null) return;

        aktifSecimliOlay = olay;
        List<string> secenekler = new List<string>();
        if (olay.secenekler != null)
        {
            for (int i = 0; i < olay.secenekler.Count; i++)
                secenekler.Add(olay.secenekler[i].secenekMetni);
        }

        DialogueBox.Instance.SecenekliGoster(
            GosterilenIsim(),
            olay.soruMetni,
            secenekler,
            SecimliOlaySecildi,
            default(SesKlipSeti),
            musteriKimligi.cinsiyet,
            musteriKimligi.GetYasGrubu());
    }

    private void SecimliOlaySecildi(int index)
    {
        if (aktifSecimliOlay == null || aktifSecimliOlay.secenekler == null ||
            index < 0 || index >= aktifSecimliOlay.secenekler.Count)
            return;

        SecimliOlayBlogu olay = aktifSecimliOlay;
        aktifSecimliOlay = null;

        if (SamimiyetVeBilgiYoneticisi.Instance != null && musteriKimligi != null)
            SamimiyetVeBilgiYoneticisi.Instance.SecimliOlaySonucunuUygula(musteriKimligi.musteriIsmi, olay, index);

        string tepki = olay.secenekler[index].tepkiMetni;
        if (!string.IsNullOrEmpty(tepki))
            GosterTekSatir(tepki);
        else if (DialogueBox.Instance != null)
            DialogueBox.Instance.Close();
    }

    private void DedikoduVeyaNormalSecildi(int index)
    {
        if (aktifPaylasilabilecekler != null && index >= 0 && index < aktifPaylasilabilecekler.Count)
        {
            tavirBekleyenDedikodu = aktifPaylasilabilecekler[index];
            TavirSeciminiGoster(tavirBekleyenDedikodu);
            return;
        }

        // Son secenek: Normal sohbet et
        NormalSohbetiBaslat();
    }

    private void TavirSeciminiGoster(DedikoduData d)
    {
        if (d == null || DialogueBox.Instance == null) return;

        List<string> tavirlar = new List<string>
        {
            "🗣️ Olduğu gibi anlat (+1)",
            "🕊️ Yumuşat / İyi şekilde söyle (+3)",
            "🔥 Abart / Kışkırt"
        };

        DialogueBox.Instance.SecenekliGoster(
            GosterilenIsim(),
            d.kaynakIsim + " hakkında duyduklarını nasıl aktaracaksın?",
            tavirlar,
            DedikoduTavirSecildi,
            default(SesKlipSeti),
            musteriKimligi.cinsiyet,
            musteriKimligi.GetYasGrubu());
    }

    private void DedikoduTavirSecildi(int index)
    {
        if (tavirBekleyenDedikodu == null || DedikoduYoneticisi.Instance == null) return;

        DedikoduData secilen = tavirBekleyenDedikodu;
        tavirBekleyenDedikodu = null;

        DedikoduPaylasimTavri tavir = DedikoduPaylasimTavri.OlduguGibi;
        if (index == 1) tavir = DedikoduPaylasimTavri.Yumusat;
        else if (index == 2) tavir = DedikoduPaylasimTavri.Kiskirt;

        DedikoduYoneticisi.Instance.DedikoduPaylasildi(secilen, tavir);
        GosterTekSatir(secilen.TavraGoreTepkiMetniCoz(tavir), secilen.paylasimSesi);
    }

    private string NormalLafSecVeIsaretle()
    {
        if (musteriScripti != null && musteriScripti.DigerKisilikAktifMi)
        {
            List<string> digerHavuz = musteriKimligi.digerKisilikDiyaloglari;
            if (digerHavuz == null || digerHavuz.Count == 0) return null;
            return digerHavuz[Random.Range(0, digerHavuz.Count)];
        }

        List<string> havuz = musteriKimligi.ozelDiyaloglar;
        if (havuz == null || havuz.Count == 0) return null;

        List<string> kitapDiyaloglari = OzelKitapDiyaloglariYoneticisi.Instance != null
            ? OzelKitapDiyaloglariYoneticisi.Instance.EkDiyaloglariAl(musteriKimligi.musteriIsmi)
            : null;
        List<string> dedikoduDiyaloglari = DedikoduYoneticisi.Instance != null
            ? DedikoduYoneticisi.Instance.EkDiyaloglariAl(musteriKimligi.musteriIsmi)
            : null;

        List<string> tamHavuz = havuz;
        if ((kitapDiyaloglari != null && kitapDiyaloglari.Count > 0) || (dedikoduDiyaloglari != null && dedikoduDiyaloglari.Count > 0))
        {
            tamHavuz = new List<string>(havuz);
            if (kitapDiyaloglari != null) tamHavuz.AddRange(kitapDiyaloglari);
            if (dedikoduDiyaloglari != null) tamHavuz.AddRange(dedikoduDiyaloglari);
        }

        if (!MusteriKonusmaSinirlayici.YeniLafAlabilirMi(musteriKimligi)) return null;

        string secilenLaf = tamHavuz[Random.Range(0, tamHavuz.Count)];
        MusteriKonusmaSinirlayici.LafVerildi(musteriKimligi);
        return secilenLaf;
    }

    private void EskiSohbetBildirV2Yoksa()
    {
        // V2 verisi olan NPC'de samimiyet 2 gun seri kuraliyla SamimiyetVeBilgiYoneticisi'nden yonetilir.
        if (SamimiyetVeBilgiYoneticisi.Instance != null && musteriKimligi != null &&
            SamimiyetVeBilgiYoneticisi.Instance.VeriAl(musteriKimligi.musteriIsmi) != null)
            return;

        if (SadikMusteriYoneticisi.Instance != null && musteriKimligi != null)
            SadikMusteriYoneticisi.Instance.SohbetEdildi(musteriKimligi.musteriIsmi);
    }

    private string GosterilenIsim()
    {
        if (musteriScripti != null && musteriScripti.DigerKisilikAktifMi && !string.IsNullOrEmpty(musteriKimligi.digerKisilikIsmi))
            return musteriKimligi.digerKisilikIsmi;
        return musteriKimligi.musteriIsmi;
    }

    private void GosterTekSatir(string metin)
    {
        GosterTekSatir(metin, default(SesKlipSeti));
    }

    private void GosterTekSatir(string metin, SesKlipSeti ses)
    {
        DialogueLine satir = new DialogueLine();
        satir.speakerName = GosterilenIsim();
        satir.text = metin;
        satir.ses = ses;
        satir.konusanCinsiyeti = musteriKimligi != null ? musteriKimligi.cinsiyet : Cinsiyet.Erkek;
        satir.konusanYasGrubu = musteriKimligi != null ? musteriKimligi.GetYasGrubu() : YasGrubu.Yetiskin;

        if (DialogueBox.Instance != null)
            DialogueBox.Instance.Show(new List<DialogueLine> { satir });
    }

    public void SohbetIcinDuraklat(float minimumSure = 2f)
    {
        if (musteriScripti != null)
            musteriScripti.SohbetIcinDuraklat(minimumSure);
    }

    public void SohbetiBitir()
    {
        if (musteriScripti != null)
            musteriScripti.SohbetiBitir();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || PlayerInteraction.Instance == null) return;

        CustomerController c = GetComponentInParent<CustomerController>();
        if (c != null && c.BahcedeMi) return;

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
