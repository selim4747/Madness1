// MahalleBinaYoneticisi.cs — 25. gun+ mahalle kesif gorevleri
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using System;
using System.Collections.Generic;

public enum BinaOdulTipi
{
    Altin = 0,
    CanYenile = 1,
    YarinYayinciIndirimi = 2,
    YarinTrendBaslat = 3,
    LoreNotu = 4
}

[Serializable]
public class BinaKesifGorevi
{
    public string binaId;
    public string dedikoduId;
    public string ipucuMetni;
    public bool tamamlandi;
}

public class MahalleBinaYoneticisi : MonoBehaviour
{
    public static MahalleBinaYoneticisi Instance { get; private set; }

    [Header("Acilma Kurali")]
    [SerializeField] private int acilmaGunu = 25;

    private readonly Dictionary<string, BinaKesifGorevi> aktifGorevler =
        new Dictionary<string, BinaKesifGorevi>(StringComparer.OrdinalIgnoreCase);

    public event Action<BinaKesifGorevi> OnKesifAcildi;
    public event Action<BinaKesifGorevi> OnKesifTamamlandi;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public bool MahalleAcikMi()
    {
        int gun = GameManager.Instance != null ? GameManager.Instance.CurrentDay : 1;
        return gun >= acilmaGunu;
    }

    public void BinaKesfiAc(string binaId, string dedikoduId, string ipucuMetni)
    {
        if (string.IsNullOrWhiteSpace(binaId)) return;

        BinaKesifGorevi gorev = new BinaKesifGorevi
        {
            binaId = binaId.Trim(),
            dedikoduId = dedikoduId ?? "",
            ipucuMetni = ipucuMetni ?? "",
            tamamlandi = false
        };

        aktifGorevler[gorev.binaId] = gorev;

        if (ToastNotification.Instance != null)
            ToastNotification.Instance.Show("Yeni Mahalle İpucu (" + gorev.binaId + "): Oraya gidip bak!", 4f);

        if (OnKesifAcildi != null) OnKesifAcildi(gorev);
    }

    public bool BinadaAktifKesifVarMi(string binaId)
    {
        if (string.IsNullOrWhiteSpace(binaId)) return false;
        BinaKesifGorevi g;
        return aktifGorevler.TryGetValue(binaId.Trim(), out g) && g != null && !g.tamamlandi;
    }

    public BinaKesifGorevi KesfiTamamla(string binaId)
    {
        if (string.IsNullOrWhiteSpace(binaId)) return null;
        BinaKesifGorevi g;
        if (!aktifGorevler.TryGetValue(binaId.Trim(), out g) || g == null || g.tamamlandi)
            return null;

        g.tamamlandi = true;
        if (OnKesifTamamlandi != null) OnKesifTamamlandi(g);
        return g;
    }
}
