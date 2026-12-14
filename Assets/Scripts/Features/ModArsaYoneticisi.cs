using UnityEngine;
using Madness.Mods;
using Madness.Store;
using System;
using System.Collections.Generic;

public class ModArsaYoneticisi : MonoBehaviour
{
    public static ModArsaYoneticisi Instance { get; private set; }

    private readonly Dictionary<string, ModArsaNoktasi> arsalar =
        new Dictionary<string, ModArsaNoktasi>(StringComparer.OrdinalIgnoreCase);

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        ModArsaNoktasi[] sahnedekiler = FindObjectsByType<ModArsaNoktasi>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < sahnedekiler.Length; i++) ArsaKaydet(sahnedekiler[i]);

        if (ModRuntime.Instance != null)
            ModRuntime.Instance.OnModsChanged += ModBinalariniUygula;

        ModBinalariniUygula();
    }

    private void OnDestroy()
    {
        if (ModRuntime.Instance != null)
            ModRuntime.Instance.OnModsChanged -= ModBinalariniUygula;
    }

    public void ArsaKaydet(ModArsaNoktasi arsa)
    {
        if (arsa == null || string.IsNullOrWhiteSpace(arsa.ArsaId)) return;
        arsalar[arsa.ArsaId.Trim()] = arsa;
    }

    public void ModBinalariniUygula()
    {
        foreach (var kv in arsalar)
            if (kv.Value != null) kv.Value.BosHaleDondur();

        IReadOnlyList<ModExpandedBuildingDto> modBinalar = ModExpandedLoader.LoadedBuildings;
        if (modBinalar == null) return;

        int cepIndex = 0;
        for (int i = 0; i < modBinalar.Count; i++)
        {
            ModExpandedBuildingDto b = modBinalar[i];
            if (b == null || string.IsNullOrWhiteSpace(b.arsaId)) continue;
            if (arsalar.TryGetValue(b.arsaId.Trim(), out ModArsaNoktasi arsa) && arsa != null)
            {
                arsa.ModBinasiniKur(b, cepIndex);
                cepIndex++;
            }
        }
    }

    public List<ModArsaNoktasi> AcikModArsalariniAl()
    {
        List<ModArsaNoktasi> liste = new List<ModArsaNoktasi>();
        foreach (var kv in arsalar)
            if (kv.Value != null && kv.Value.ModIleAcildiMi) liste.Add(kv.Value);
        return liste;
    }
}
