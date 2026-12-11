// PCMusteriArsiviUI.cs — Stardew tarzi PC Musteri Arsivi: CustomerData -> NPCKimligi ile birlesik, gelmeden bilgi acma destekli
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Text;

public class PCMusteriArsiviUI : MonoBehaviour
{
    [Header("Sol Liste (ScrollRect Content)")]
    [SerializeField] private Transform listeContent;
    [Tooltip("Icerisinde Button ve TMP_Text bulunan basit satir prefabi.")]
    [SerializeField] private GameObject npcSatirPrefab;

    [Header("Sag Detay Paneli (ScrollRect icindeki metinler)")]
    [SerializeField] private Image detayPortre;
    [SerializeField] private TMP_Text detayBaslikText;
    [SerializeField] private TMP_Text detaySamimiyetText;
    [SerializeField] private Slider detaySamimiyetBar;
    [SerializeField] private TMP_Text detayGovdeText;

    private string seciliNpcIsmi = "";
    private readonly List<GameObject> olusturulanSatirlar = new List<GameObject>();

    private void OnEnable()
    {
        if (SamimiyetVeBilgiYoneticisi.Instance != null)
            SamimiyetVeBilgiYoneticisi.Instance.OnNpcBilgisiGuncellendi += HandleBilgiGuncellendi;
        ListeyiYenile();
    }

    private void OnDisable()
    {
        if (SamimiyetVeBilgiYoneticisi.Instance != null)
            SamimiyetVeBilgiYoneticisi.Instance.OnNpcBilgisiGuncellendi -= HandleBilgiGuncellendi;
    }

    private void HandleBilgiGuncellendi(string npcIsmi)
    {
        ListeyiYenile();
    }

    private string ListeAdiAl(NPCKimligi veri, NPCKayitDurumu durum)
    {
        if (durum != null && durum.tanisildi)
            return veri.musteriIsmi;

        if (durum != null && durum.isimAcik)
            return veri.musteriIsmi + " (Henüz Tanışılmadı)";

        if (durum != null && durum.HerhangiBilgiAcikMi())
            return "??? (Hakkında Bilgi Var)";

        return "??? (Kilitli)";
    }

    public void ListeyiYenile()
    {
        for (int i = 0; i < olusturulanSatirlar.Count; i++)
            if (olusturulanSatirlar[i] != null) Destroy(olusturulanSatirlar[i]);
        olusturulanSatirlar.Clear();

        if (SamimiyetVeBilgiYoneticisi.Instance == null || listeContent == null || npcSatirPrefab == null)
            return;

        List<NPCKimligi> sirali = SamimiyetVeBilgiYoneticisi.Instance.SiraliNpcListesiAl();
        for (int i = 0; i < sirali.Count; i++)
        {
            NPCKimligi veri = sirali[i];
            NPCKayitDurumu durum = SamimiyetVeBilgiYoneticisi.Instance.DurumAl(veri.musteriIsmi);
            int maxPuan = SamimiyetVeBilgiYoneticisi.Instance.MaxSamimiyetAl(veri.musteriIsmi);

            GameObject satir = Instantiate(npcSatirPrefab, listeContent);
            olusturulanSatirlar.Add(satir);

            string ad = ListeAdiAl(veri, durum);
            TMP_Text txt = satir.GetComponentInChildren<TMP_Text>();
            if (txt != null)
                txt.text = ad + "   [" + (durum != null ? durum.samimiyet : 0) + " / " + maxPuan + "]";

            Button btn = satir.GetComponent<Button>();
            if (btn != null)
            {
                string yakalananIsim = veri.musteriIsmi;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => DetayiGoster(yakalananIsim));
            }
        }

        if (!string.IsNullOrEmpty(seciliNpcIsmi))
            DetayiGoster(seciliNpcIsmi);
        else if (sirali.Count > 0)
            DetayiGoster(sirali[0].musteriIsmi);
    }

    public void DetayiGoster(string npcIsmi)
    {
        seciliNpcIsmi = npcIsmi;
        if (SamimiyetVeBilgiYoneticisi.Instance == null) return;

        NPCKimligi veri = SamimiyetVeBilgiYoneticisi.Instance.VeriAl(npcIsmi);
        NPCKayitDurumu durum = SamimiyetVeBilgiYoneticisi.Instance.DurumAl(npcIsmi);
        if (veri == null || durum == null) return;

        int maxPuan = SamimiyetVeBilgiYoneticisi.Instance.MaxSamimiyetAl(npcIsmi);

        if (detayPortre != null)
        {
            detayPortre.sprite = veri.PortreAl();
            detayPortre.color = durum.tanisildi ? Color.white : new Color(0.15f, 0.15f, 0.15f, 1f);
        }

        if (detayBaslikText != null)
            detayBaslikText.text = ListeAdiAl(veri, durum);

        if (detaySamimiyetText != null)
            detaySamimiyetText.text = "Samimiyet: " + durum.samimiyet + " / " + maxPuan;

        if (detaySamimiyetBar != null)
        {
            detaySamimiyetBar.minValue = 0;
            detaySamimiyetBar.maxValue = maxPuan;
            detaySamimiyetBar.value = durum.samimiyet;
        }

        if (detayGovdeText != null)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("<b>Lakap:</b> " + (durum.lakapAcik && !string.IsNullOrEmpty(veri.lakap) ? veri.lakap : "???"));
            sb.AppendLine("<b>Meslek:</b> " + (durum.meslekAcik && !string.IsNullOrEmpty(veri.meslek) ? veri.meslek : "???"));
            sb.AppendLine("<b>Aile:</b> " + (durum.aileAcik && !string.IsNullOrEmpty(veri.aileAdi) ? veri.aileAdi : "???"));

            if (durum.aileAcik && veri.akrabalar != null && veri.akrabalar.Count > 0)
                sb.AppendLine("<b>Akrabalar:</b> " + string.Join(", ", veri.akrabalar));
            else
                sb.AppendLine("<b>Akrabalar:</b> ???");

            sb.AppendLine("<b>Kitap Zevki:</b> " + (durum.kitapZevkiAcik ? veri.KitapZevkiMetniAl() : "???"));
            sb.AppendLine("<b>Gerçek Kimlik:</b> " + (durum.gercekKimlikAcik && !string.IsNullOrEmpty(veri.gercekKimlik) ? veri.gercekKimlik : "??? (Kilitli)"));
            sb.AppendLine();
            sb.AppendLine("<b>Öğrenilen Olaylar & Notlar:</b>");

            if (durum.acilanNotlar != null && durum.acilanNotlar.Count > 0)
            {
                for (int i = 0; i < durum.acilanNotlar.Count; i++)
                    sb.AppendLine("• " + durum.acilanNotlar[i]);
            }
            else
            {
                sb.AppendLine("Henüz kayıtlı bir bilgi yok.");
            }

            detayGovdeText.text = sb.ToString();
        }
    }
}
