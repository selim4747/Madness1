// AlternatifOneriPanelUI.cs — Kasada eli bos kalan musteriye stoktaki baska kitabi onerme paneli
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class AlternatifOneriPanelUI : MonoBehaviour
{
    public static AlternatifOneriPanelUI Instance { get; private set; }

    [Header("Panel")]
    [SerializeField] private GameObject root;
    [SerializeField] private TMP_Text baslikText;
    [SerializeField] private Transform listeContent;
    [SerializeField] private GameObject kitapSatirPrefab;
    [SerializeField] private Button vazgecButonu;

    private CustomerController aktifMusteri;
    private readonly List<GameObject> satirlar = new List<GameObject>();

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        if (root != null) root.SetActive(false);
        if (vazgecButonu != null) vazgecButonu.onClick.AddListener(Vazgec);
    }

    public void Ac(CustomerController musteri)
    {
        if (musteri == null || musteri.SecilenKimlik == null) return;
        aktifMusteri = musteri;
        aktifMusteri.SohbetIcinDuraklat(10f);

        if (baslikText != null)
            baslikText.text = musteri.SecilenKimlik.musteriIsmi + " için kitap öner:";

        if (root != null) root.SetActive(true);
        ListeyiDoldur();
    }

    private void ListeyiDoldur()
    {
        for (int i = 0; i < satirlar.Count; i++)
            if (satirlar[i] != null) Destroy(satirlar[i]);
        satirlar.Clear();

        if (listeContent == null || kitapSatirPrefab == null || ShopManager.Instance == null) return;

        List<ShelfController> raflar = ShopManager.Instance.UnlockedShelves;
        for (int i = 0; i < raflar.Count; i++)
        {
            ShelfController raf = raflar[i];
            if (raf == null || !raf.HasStock || raf.DevrilmisMi || raf.raftakiKitap == null) continue;

            GameObject go = Instantiate(kitapSatirPrefab, listeContent);
            satirlar.Add(go);

            TMP_Text txt = go.GetComponentInChildren<TMP_Text>(true);
            if (txt != null)
                txt.text = raf.raftakiKitap.kitapAdi + " (" + raf.raftakiKitap.TurGorunenAdi() + ") — Stok: " + raf.CurrentStock;

            Button btn = go.GetComponent<Button>();
            if (btn != null)
            {
                ShelfController secilenRaf = raf;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => KitapOner(secilenRaf));
            }
        }
    }

    private void KitapOner(ShelfController raf)
    {
        if (aktifMusteri == null || raf == null || raf.raftakiKitap == null) { Kapat(); return; }

        NPCKimligi kimlik = aktifMusteri.SecilenKimlik;
        BookData kitap = raf.raftakiKitap;

        OneriSonucuTipi sonuc = MusteriKitapGecmisiYoneticisi.Instance != null
            ? MusteriKitapGecmisiYoneticisi.Instance.AlternatifKitapDegerlendir(kimlik, kitap, out float fiyatCarpani, out int samimiyet)
            : OneriSonucuTipi.KabulNotr;

        if (MusteriKitapGecmisiYoneticisi.Instance == null)
        {
            fiyatCarpani = 0.90f;
            samimiyet = 1;
        }

        if (sonuc == OneriSonucuTipi.KabulSevdigi || sonuc == OneriSonucuTipi.KabulNotr)
        {
            if (raf.TryTakeOne() != null)
            {
                int fiyat = Mathf.RoundToInt(kitap.GetFinalPrice() * fiyatCarpani * Mathf.Max(0.1f, kimlik.odemeCarpani));
                if (GunlukOlayYoneticisi.Instance != null)
                    fiyat = Mathf.RoundToInt(fiyat * GunlukOlayYoneticisi.Instance.FiyatCarpaniAl(kitap.AktifTurId()));
                if (HeykelYoneticisi.Instance != null)
                    fiyat = Mathf.RoundToInt(fiyat * HeykelYoneticisi.Instance.SatisFiyatCarpaniAl());

                if (EconomyManager.Instance != null) EconomyManager.Instance.AddGold(fiyat);
                if (SatisfactionTracker.Instance != null) SatisfactionTracker.Instance.RecordPositiveEvent();
                if (MusteriKitapGecmisiYoneticisi.Instance != null)
                    MusteriKitapGecmisiYoneticisi.Instance.KitapAlindiKaydet(kimlik.musteriIsmi, kitap.bookId);
                if (SamimiyetVeBilgiYoneticisi.Instance != null && samimiyet != 0)
                    SamimiyetVeBilgiYoneticisi.Instance.SamimiyetDegistir(kimlik.musteriIsmi, samimiyet);
                if (AudioManager.Instance != null) AudioManager.Instance.PlaySell();
                if (ToastNotification.Instance != null)
                    ToastNotification.Instance.Show(kimlik.musteriIsmi + " önerini beğendi! +" + fiyat + " Para", 3f);

                aktifMusteri.CarriedBook = kitap;
                aktifMusteri.SohbetiBitir();
                aktifMusteri.CompleteSale();
                Kapat();
                return;
            }
        }

        string redMesaji = sonuc == OneriSonucuTipi.RedZatenAldi
            ? kimlik.musteriIsmi + ": 'Bu kitabı zaten almıştım.'"
            : sonuc == OneriSonucuTipi.RedSevmedi
                ? kimlik.musteriIsmi + ": 'Bu tarz kitapları hiç sevmem.'"
                : kimlik.musteriIsmi + ": 'Teşekkürler ama ilgimi çekmedi.'";

        if (SamimiyetVeBilgiYoneticisi.Instance != null && samimiyet < 0)
            SamimiyetVeBilgiYoneticisi.Instance.SamimiyetDegistir(kimlik.musteriIsmi, samimiyet);
        if (ToastNotification.Instance != null) ToastNotification.Instance.Show(redMesaji, 3f);

        aktifMusteri.SohbetiBitir();
        aktifMusteri.LeaveUnsatisfied(bahceDenensin: true);
        Kapat();
    }

    public void Vazgec()
    {
        if (aktifMusteri != null)
        {
            aktifMusteri.SohbetiBitir();
            aktifMusteri.LeaveUnsatisfied(bahceDenensin: true);
        }
        Kapat();
    }

    private void Kapat()
    {
        aktifMusteri = null;
        if (root != null) root.SetActive(false);
    }
}
