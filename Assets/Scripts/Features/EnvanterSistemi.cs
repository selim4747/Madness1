// EnvanterSistemi.cs — 6x4 = 24 slotlu, maks 25 stack'li envanter sistemi (SaveSlot uyumlu)
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using Madness.Mods;
using System;
using System.Collections.Generic;

public enum EnvanterEsyaKategorisi
{
    Genel = 0,
    Heykel = 1,
    Tuketilebilir = 2,
    OzelKitap = 3,
    Materyal = 4
}

[CreateAssetMenu(fileName = "YeniEsya", menuName = "Delilik/Envanter Esyasi")]
public class EnvanterEsyaData : ScriptableObject
{
    [Header("Kimlik")]
    public string esyaId = "esya_001";
    public string esyaAdi = "İsimsiz Eşya";
    [TextArea(2, 4)]
    public string aciklama = "";
    public Sprite ikon;

    [Header("Kural")]
    public EnvanterEsyaKategorisi kategori = EnvanterEsyaKategorisi.Genel;
    [Range(1, EnvanterYoneticisi.MaksStack)]
    public int maksStack = EnvanterYoneticisi.MaksStack;
    public int satisFiyati = 50;

    [Header("Opsiyonel Baglanti")]
    [Tooltip("Eger kategori = Heykel ise ilgili HeykelVerisi.heykelId degeri.")]
    public string bagliHeykelId = "";
}

[Serializable]
public class EnvanterSlotKaydi
{
    public int slotIndex;
    public string esyaId = "";
    public int adet = 0;

    public bool BosMu => string.IsNullOrWhiteSpace(esyaId) || adet <= 0;
}

public class EnvanterYoneticisi : MonoBehaviour
{
    public static EnvanterYoneticisi Instance { get; private set; }

    public const int SutunSayisi = 6;
    public const int SatirSayisi = 4;
    public const int SlotSayisi = SutunSayisi * SatirSayisi; // 24 slot
    public const int MaksStack = 25;

    [Header("Esya Veritabani")]
    [SerializeField] private List<EnvanterEsyaData> esyaVerileri = new List<EnvanterEsyaData>();
    [SerializeField] private bool resourcesOtomatikYukle = true;

    private readonly EnvanterSlotKaydi[] slotlar = new EnvanterSlotKaydi[SlotSayisi];
    private readonly Dictionary<string, EnvanterEsyaData> veriHaritasi =
        new Dictionary<string, EnvanterEsyaData>(StringComparer.OrdinalIgnoreCase);

    public event Action OnEnvanterDegisti;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        SlotlariHazirla();
        VeritabaniniKur();
    }

    private void Start()
    {
        if (ModRuntime.Instance != null)
        {
            ModRuntime.Instance.OnModsChanged += VeritabaniniKur;
            VeritabaniniKur();
        }
    }

    private void OnDestroy()
    {
        if (ModRuntime.Instance != null)
            ModRuntime.Instance.OnModsChanged -= VeritabaniniKur;
    }

    private void SlotlariHazirla()
    {
        for (int i = 0; i < SlotSayisi; i++)
            slotlar[i] = new EnvanterSlotKaydi { slotIndex = i, esyaId = "", adet = 0 };
    }

    public void VeritabaniniKur()
    {
        veriHaritasi.Clear();

        if (esyaVerileri != null)
        {
            for (int i = 0; i < esyaVerileri.Count; i++)
                VeriKaydet(esyaVerileri[i]);
        }

        if (resourcesOtomatikYukle)
        {
            EnvanterEsyaData[] res = Resources.LoadAll<EnvanterEsyaData>("");
            if (res != null)
                for (int i = 0; i < res.Length; i++) VeriKaydet(res[i]);
        }

        // Modlardan gelen esyalari runtime EnvanterEsyaData olarak kaydet
        IReadOnlyList<ModExpandedItemDto> modEsyalar = ModExpandedLoader.LoadedItems;
        if (modEsyalar != null)
        {
            for (int i = 0; i < modEsyalar.Count; i++)
            {
                ModExpandedItemDto dto = modEsyalar[i];
                if (dto == null || string.IsNullOrWhiteSpace(dto.esyaId)) continue;

                EnvanterEsyaData runtimeData = ScriptableObject.CreateInstance<EnvanterEsyaData>();
                runtimeData.esyaId = dto.esyaId.Trim();
                runtimeData.esyaAdi = string.IsNullOrWhiteSpace(dto.esyaAdi) ? runtimeData.esyaId : dto.esyaAdi;
                runtimeData.aciklama = dto.aciklama ?? "";
                runtimeData.satisFiyati = Mathf.Max(0, dto.satisFiyati);
                runtimeData.maksStack = Mathf.Clamp(dto.maksStack > 0 ? dto.maksStack : MaksStack, 1, MaksStack);
                runtimeData.bagliHeykelId = dto.bagliHeykelId ?? "";

                if (!string.IsNullOrWhiteSpace(dto.kategori) &&
                    Enum.TryParse(dto.kategori, true, out EnvanterEsyaKategorisi kat))
                    runtimeData.kategori = kat;

                if (ModContentOverride.TryGet<Sprite>("item_" + runtimeData.esyaId, out Sprite sp) && sp != null)
                    runtimeData.ikon = sp;

                VeriKaydet(runtimeData);
            }
        }
    }

    public void VeriKaydet(EnvanterEsyaData veri)
    {
        if (veri == null || string.IsNullOrWhiteSpace(veri.esyaId)) return;
        veriHaritasi[veri.esyaId.Trim()] = veri;
    }

    public EnvanterEsyaData VeriAl(string esyaId)
    {
        if (string.IsNullOrWhiteSpace(esyaId)) return null;
        return veriHaritasi.TryGetValue(esyaId.Trim(), out EnvanterEsyaData d) ? d : null;
    }

    public EnvanterSlotKaydi SlotAl(int index)
    {
        if (index < 0 || index >= SlotSayisi) return null;
        return slotlar[index];
    }

    public int MaksStackAl(string esyaId)
    {
        EnvanterEsyaData d = VeriAl(esyaId);
        return d != null ? Mathf.Clamp(d.maksStack, 1, MaksStack) : MaksStack;
    }

    /// <summary>Envantere esya ekler. Once mevcut yarim stack'leri doldurur, sonra bos slotlara yazar. Eklenemeyen kalan adedi doner (0 = hepsi sigdi).</summary>
    public int EsyaEkle(string esyaId, int adet = 1)
    {
        if (string.IsNullOrWhiteSpace(esyaId) || adet <= 0) return adet;
        string temizId = esyaId.Trim();
        int maxStack = MaksStackAl(temizId);
        int kalan = adet;

        // 1) Mevcut stack'leri tamamla
        for (int i = 0; i < SlotSayisi && kalan > 0; i++)
        {
            if (!slotlar[i].BosMu &&
                string.Equals(slotlar[i].esyaId, temizId, StringComparison.OrdinalIgnoreCase) &&
                slotlar[i].adet < maxStack)
            {
                int ekle = Mathf.Min(kalan, maxStack - slotlar[i].adet);
                slotlar[i].adet += ekle;
                kalan -= ekle;
            }
        }

        // 2) Bos slotlara yerlestir
        for (int i = 0; i < SlotSayisi && kalan > 0; i++)
        {
            if (slotlar[i].BosMu)
            {
                int ekle = Mathf.Min(kalan, maxStack);
                slotlar[i].esyaId = temizId;
                slotlar[i].adet = ekle;
                kalan -= ekle;
            }
        }

        if (kalan != adet) OnEnvanterDegisti?.Invoke();
        return kalan;
    }

    public bool EsyaVarMi(string esyaId, int gerekenAdet = 1)
    {
        return EsyaAdediAl(esyaId) >= gerekenAdet;
    }

    public int EsyaAdediAl(string esyaId)
    {
        if (string.IsNullOrWhiteSpace(esyaId)) return 0;
        string temiz = esyaId.Trim();
        int toplam = 0;
        for (int i = 0; i < SlotSayisi; i++)
        {
            if (!slotlar[i].BosMu && string.Equals(slotlar[i].esyaId, temiz, StringComparison.OrdinalIgnoreCase))
                toplam += slotlar[i].adet;
        }
        return toplam;
    }

    public bool EsyaCikar(string esyaId, int adet = 1)
    {
        if (string.IsNullOrWhiteSpace(esyaId) || adet <= 0) return false;
        if (!EsyaVarMi(esyaId, adet)) return false;

        string temiz = esyaId.Trim();
        int kalan = adet;

        for (int i = SlotSayisi - 1; i >= 0 && kalan > 0; i--)
        {
            if (!slotlar[i].BosMu && string.Equals(slotlar[i].esyaId, temiz, StringComparison.OrdinalIgnoreCase))
            {
                int dus = Mathf.Min(kalan, slotlar[i].adet);
                slotlar[i].adet -= dus;
                kalan -= dus;
                if (slotlar[i].adet <= 0)
                {
                    slotlar[i].esyaId = "";
                    slotlar[i].adet = 0;
                }
            }
        }

        OnEnvanterDegisti?.Invoke();
        return true;
    }

    /// <summary>Iki slot arasinda tasima, takas veya ayni esyaysa (max 25) birlestirme yapar.</summary>
    public bool SlotTasiVeyaBirlestir(int kaynakIndex, int hedefIndex)
    {
        if (kaynakIndex < 0 || kaynakIndex >= SlotSayisi) return false;
        if (hedefIndex < 0 || hedefIndex >= SlotSayisi || kaynakIndex == hedefIndex) return false;

        EnvanterSlotKaydi kaynak = slotlar[kaynakIndex];
        EnvanterSlotKaydi hedef = slotlar[hedefIndex];
        if (kaynak.BosMu) return false;

        if (!hedef.BosMu && string.Equals(kaynak.esyaId, hedef.esyaId, StringComparison.OrdinalIgnoreCase))
        {
            int maxStack = MaksStackAl(hedef.esyaId);
            int ekle = Mathf.Min(kaynak.adet, maxStack - hedef.adet);
            if (ekle > 0)
            {
                hedef.adet += ekle;
                kaynak.adet -= ekle;
                if (kaynak.adet <= 0) { kaynak.esyaId = ""; kaynak.adet = 0; }
                OnEnvanterDegisti?.Invoke();
                return true;
            }
        }

        string tmpId = hedef.esyaId;
        int tmpAdet = hedef.adet;
        hedef.esyaId = kaynak.esyaId;
        hedef.adet = kaynak.adet;
        kaynak.esyaId = tmpId;
        kaynak.adet = tmpAdet;

        OnEnvanterDegisti?.Invoke();
        return true;
    }

    // ── Slot bazli SaveSystem koprusu ──

    public void Sifirla()
    {
        SlotlariHazirla();
        OnEnvanterDegisti?.Invoke();
    }

    public void ApplySave(SaveData data)
    {
        SlotlariHazirla();
        if (data != null && data.envanterSlotlari != null)
        {
            for (int i = 0; i < data.envanterSlotlari.Count; i++)
            {
                EnvanterSlotKaydi k = data.envanterSlotlari[i];
                if (k == null || k.slotIndex < 0 || k.slotIndex >= SlotSayisi || k.BosMu) continue;
                slotlar[k.slotIndex].esyaId = k.esyaId.Trim();
                slotlar[k.slotIndex].adet = Mathf.Clamp(k.adet, 1, MaksStackAl(k.esyaId));
            }
        }
        OnEnvanterDegisti?.Invoke();
    }

    public void WriteToSave(SaveData data)
    {
        if (data == null) return;
        data.envanterSlotlari = new List<EnvanterSlotKaydi>();
        for (int i = 0; i < SlotSayisi; i++)
        {
            if (slotlar[i].BosMu) continue;
            data.envanterSlotlari.Add(new EnvanterSlotKaydi
            {
                slotIndex = i,
                esyaId = slotlar[i].esyaId,
                adet = Mathf.Clamp(slotlar[i].adet, 1, MaksStack)
            });
        }
    }
}
