using UnityEngine;
using System;
using System.Collections.Generic;

public class HizliSeyahatYoneticisi : MonoBehaviour
{
    public static HizliSeyahatYoneticisi Instance { get; private set; }

    private readonly Dictionary<string, HizliSeyahatDuragi> duraklar =
        new Dictionary<string, HizliSeyahatDuragi>(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> acilanDuraklar = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    public event Action OnDuraklarDegisti;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        HizliSeyahatDuragi[] sahnedekiler = FindObjectsByType<HizliSeyahatDuragi>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < sahnedekiler.Length; i++) DurakKaydet(sahnedekiler[i]);
    }

    public void DurakKaydet(HizliSeyahatDuragi durak)
    {
        if (durak == null || string.IsNullOrWhiteSpace(durak.DurakId)) return;
        string id = durak.DurakId.Trim();
        duraklar[id] = durak;
        if (durak.BaslangictaAcik) acilanDuraklar.Add(id);
    }

    public void DuragiKesfet(string durakId)
    {
        if (string.IsNullOrWhiteSpace(durakId)) return;
        string id = durakId.Trim();
        if (acilanDuraklar.Add(id))
        {
            string ad = duraklar.TryGetValue(id, out HizliSeyahatDuragi d) ? d.DurakAdi : id;
            if (ToastNotification.Instance != null)
                ToastNotification.Instance.Show("Hızlı seyahat durağı açıldı: " + ad, 3f);
            OnDuraklarDegisti?.Invoke();
        }
    }

    public List<HizliSeyahatDuragi> AcikDuraklariAl()
    {
        List<HizliSeyahatDuragi> liste = new List<HizliSeyahatDuragi>();
        foreach (string id in acilanDuraklar)
            if (duraklar.TryGetValue(id, out HizliSeyahatDuragi d) && d != null) liste.Add(d);
        return liste;
    }

    public bool TrySeyahatEt(string hedefDurakId)
    {
        if (GameManager.Instance != null && GameManager.Instance.CurrentPhase != GamePhase.Day)
        {
            if (ToastNotification.Instance != null)
                ToastNotification.Instance.Show("Gece hızlı seyahat kullanılamaz!", 2.5f);
            return false;
        }

        if (string.IsNullOrWhiteSpace(hedefDurakId) || !acilanDuraklar.Contains(hedefDurakId.Trim())) return false;
        if (!duraklar.TryGetValue(hedefDurakId.Trim(), out HizliSeyahatDuragi durak) || durak == null) return false;

        int ucret = Mathf.Max(0, durak.SeyahatUcretiEgca);
        if (ucret > 0 && (EconomyManager.Instance == null || !EconomyManager.Instance.TrySpendGold(ucret)))
        {
            if (ToastNotification.Instance != null)
                ToastNotification.Instance.Show("Yeterli Egça yok (" + ucret + " gerekli).", 2.5f);
            return false;
        }

        if (BinaGecisYoneticisi.Instance != null)
        {
            BinaGecisYoneticisi.Instance.GecisYap(
                durak.VarisPozisyonu,
                BinaGecisYoneticisi.DisDunyaId,
                0,
                kameraSiniriUygula: false,
                Vector2.zero,
                Vector2.zero,
                geceKilitliKapi: true);
        }
        else if (PlayerController.Instance != null)
        {
            PlayerController.Instance.Teleport(durak.VarisPozisyonu);
        }

        if (ToastNotification.Instance != null)
            ToastNotification.Instance.Show(durak.DurakAdi + " durağına geçildi (-" + ucret + " Egça).", 2.5f);
        return true;
    }

    // ── Slot bazli SaveSystem koprusu ──

    public void Sifirla()
    {
        acilanDuraklar.Clear();
        foreach (var kv in duraklar)
            if (kv.Value != null && kv.Value.BaslangictaAcik) acilanDuraklar.Add(kv.Key);
        OnDuraklarDegisti?.Invoke();
    }

    public void ApplySave(SaveData data)
    {
        Sifirla();
        if (data != null && data.acilanHizliSeyahatDuraklari != null)
            for (int i = 0; i < data.acilanHizliSeyahatDuraklari.Count; i++)
                if (!string.IsNullOrWhiteSpace(data.acilanHizliSeyahatDuraklari[i]))
                    acilanDuraklar.Add(data.acilanHizliSeyahatDuraklari[i].Trim());
        OnDuraklarDegisti?.Invoke();
    }

    public void WriteToSave(SaveData data)
    {
        if (data == null) return;
        data.acilanHizliSeyahatDuraklari = new List<string>(acilanDuraklar);
    }
}
