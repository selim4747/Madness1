// EnvanterPanelUI.cs — 6x4 (24 slot) GridLayoutGroup tabanli envanter arayuzu
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class EnvanterPanelUI : MonoBehaviour
{
    public static EnvanterPanelUI Instance { get; private set; }

    [Header("Panel")]
    [SerializeField] private GameObject root;
    [SerializeField] private Button closeButton;

    [Header("6x4 Grid (24 Slot)")]
    [Tooltip("Uzerinde GridLayoutGroup olan konteyner — otomatik 6 sutun ayarlanir.")]
    [SerializeField] private GridLayoutGroup gridLayout;
    [Tooltip("Icinde Button + ikon Image + adet TMP_Text olan tek slot prefabi.")]
    [SerializeField] private GameObject slotPrefab;

    [Header("Secili Esya Detayi (Opsiyonel)")]
    [SerializeField] private TMP_Text seciliBaslikText;
    [SerializeField] private TMP_Text seciliAciklamaText;
    [SerializeField] private Button kullanButonu;
    [SerializeField] private TMP_Text kullanButonYazisi;

    private readonly List<GameObject> slotObjeleri = new List<GameObject>();
    private int seciliSlotIndex = -1;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        if (root != null) root.SetActive(false);
        if (closeButton != null) closeButton.onClick.AddListener(Close);
        if (kullanButonu != null) kullanButonu.onClick.AddListener(SeciliEsyayiKullan);

        if (gridLayout != null)
        {
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = EnvanterYoneticisi.SutunSayisi; // 6 sutun x 4 satir = 24
        }

        if (PanelYoneticisi.Instance != null && root != null)
            PanelYoneticisi.Instance.Kaydet(root);
    }

    private void OnEnable()
    {
        if (EnvanterYoneticisi.Instance != null)
            EnvanterYoneticisi.Instance.OnEnvanterDegisti += Yenile;
    }

    private void OnDisable()
    {
        if (EnvanterYoneticisi.Instance != null)
            EnvanterYoneticisi.Instance.OnEnvanterDegisti -= Yenile;
    }

    public void Open()
    {
        if (PanelYoneticisi.Instance != null) PanelYoneticisi.Instance.DigerleriniKapat(root);
        if (root != null) root.SetActive(true);
        seciliSlotIndex = -1;
        Yenile();
    }

    public void Close()
    {
        if (root != null) root.SetActive(false);
    }

    public void Yenile()
    {
        if (gridLayout == null || slotPrefab == null || EnvanterYoneticisi.Instance == null) return;

        // 24 slotu bir kez olustur
        if (slotObjeleri.Count != EnvanterYoneticisi.SlotSayisi)
        {
            for (int i = 0; i < slotObjeleri.Count; i++)
                if (slotObjeleri[i] != null) Destroy(slotObjeleri[i]);
            slotObjeleri.Clear();

            for (int i = 0; i < EnvanterYoneticisi.SlotSayisi; i++)
            {
                GameObject go = Instantiate(slotPrefab, gridLayout.transform);
                go.name = "EnvanterSlot_" + (i + 1);
                int idx = i;
                Button btn = go.GetComponent<Button>();
                if (btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(() => SlotaTiklandi(idx));
                }
                slotObjeleri.Add(go);
            }
        }

        for (int i = 0; i < EnvanterYoneticisi.SlotSayisi; i++)
        {
            EnvanterSlotKaydi kayit = EnvanterYoneticisi.Instance.SlotAl(i);
            GameObject go = slotObjeleri[i];
            if (go == null) continue;

            TMP_Text adetText = go.GetComponentInChildren<TMP_Text>(true);
            Image[] imgler = go.GetComponentsInChildren<Image>(true);
            Image ikonImg = imgler.Length > 1 ? imgler[1] : null;

            if (kayit == null || kayit.BosMu)
            {
                if (adetText != null) adetText.text = "";
                if (ikonImg != null) { ikonImg.sprite = null; ikonImg.enabled = false; }
            }
            else
            {
                EnvanterEsyaData veri = EnvanterYoneticisi.Instance.VeriAl(kayit.esyaId);
                if (adetText != null) adetText.text = kayit.adet > 1 ? kayit.adet.ToString() : "";
                if (ikonImg != null)
                {
                    ikonImg.sprite = veri != null ? veri.ikon : null;
                    ikonImg.enabled = ikonImg.sprite != null;
                }
            }
        }

        DetayiGuncelle();
    }

    private void SlotaTiklandi(int index)
    {
        if (EnvanterYoneticisi.Instance == null) return;

        // Ikinci tiklamada baska slota tasima / birlestirme
        if (seciliSlotIndex >= 0 && seciliSlotIndex != index)
        {
            EnvanterSlotKaydi onceki = EnvanterYoneticisi.Instance.SlotAl(seciliSlotIndex);
            if (onceki != null && !onceki.BosMu)
            {
                EnvanterYoneticisi.Instance.SlotTasiVeyaBirlestir(seciliSlotIndex, index);
                seciliSlotIndex = -1;
                DetayiGuncelle();
                return;
            }
        }

        seciliSlotIndex = index;
        DetayiGuncelle();
    }

    private void DetayiGuncelle()
    {
        if (EnvanterYoneticisi.Instance == null || seciliSlotIndex < 0)
        {
            if (seciliBaslikText != null) seciliBaslikText.text = "Envanter (24 Slot)";
            if (seciliAciklamaText != null) seciliAciklamaText.text = "Bir eşya seç veya başka slota taşımak için iki slota sırayla dokun.";
            if (kullanButonu != null) kullanButonu.interactable = false;
            return;
        }

        EnvanterSlotKaydi kayit = EnvanterYoneticisi.Instance.SlotAl(seciliSlotIndex);
        if (kayit == null || kayit.BosMu)
        {
            if (seciliBaslikText != null) seciliBaslikText.text = "Boş Slot";
            if (seciliAciklamaText != null) seciliAciklamaText.text = "";
            if (kullanButonu != null) kullanButonu.interactable = false;
            return;
        }

        EnvanterEsyaData veri = EnvanterYoneticisi.Instance.VeriAl(kayit.esyaId);
        if (seciliBaslikText != null)
            seciliBaslikText.text = (veri != null ? veri.esyaAdi : kayit.esyaId) + " (x" + kayit.adet + ")";
        if (seciliAciklamaText != null)
            seciliAciklamaText.text = veri != null ? veri.aciklama : "";

        bool kullanilabilir = veri != null &&
                              (veri.kategori == EnvanterEsyaKategorisi.Heykel ||
                               veri.kategori == EnvanterEsyaKategorisi.Tuketilebilir);
        if (kullanButonu != null) kullanButonu.interactable = kullanilabilir;
        if (kullanButonYazisi != null)
            kullanButonYazisi.text = (veri != null && veri.kategori == EnvanterEsyaKategorisi.Heykel) ? "Kaideye Yerleştir" : "Kullan";
    }

    private void SeciliEsyayiKullan()
    {
        if (EnvanterYoneticisi.Instance == null || seciliSlotIndex < 0) return;
        EnvanterSlotKaydi kayit = EnvanterYoneticisi.Instance.SlotAl(seciliSlotIndex);
        if (kayit == null || kayit.BosMu) return;

        EnvanterEsyaData veri = EnvanterYoneticisi.Instance.VeriAl(kayit.esyaId);
        if (veri == null) return;

        if (veri.kategori == EnvanterEsyaKategorisi.Heykel && HeykelYoneticisi.Instance != null)
        {
            string heykelId = !string.IsNullOrWhiteSpace(veri.bagliHeykelId) ? veri.bagliHeykelId : veri.esyaId;
            if (HeykelYoneticisi.Instance.BosKaideyeHeykelAta(heykelId))
                Yenile();
        }
        else if (veri.kategori == EnvanterEsyaKategorisi.Tuketilebilir)
        {
            if (UnusedMechanicsHooks.Instance != null)
                UnusedMechanicsHooks.Instance.TryUseConsumable(veri.esyaId);
            EnvanterYoneticisi.Instance.EsyaCikar(veri.esyaId, 1);
            Yenile();
        }
    }
}
