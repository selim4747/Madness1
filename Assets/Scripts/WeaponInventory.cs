// WeaponInventory.cs — Oyuncunun silah envanteri (Gunduz bos el, gece otomatik kusanma)
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using System.Collections.Generic;

public class WeaponInventory : MonoBehaviour
{
    public static WeaponInventory Instance { get; private set; }

    [Header("Tum silahlar (9 adet WeaponData asset'i)")]
    [SerializeField] private List<WeaponData> allWeapons = new List<WeaponData>();

    [Header("Baslangic")]
    [SerializeField] private WeaponData starterWeapon; // Tabanca Mk1 — Gun 1'de ucretsiz

    [Header("Gorsel")]
    [SerializeField] private SpriteRenderer weaponRenderer;

    [Header("Faz davranisi")]
    [SerializeField] private bool autoUnequipAtDay = true;
    [SerializeField] private bool autoEquipAtNight = true;

    /// <summary>WeaponType basina sahip olunan TEK silah (kademe otomatik yukselir).</summary>
    private readonly Dictionary<WeaponType, WeaponData> owned = new Dictionary<WeaponType, WeaponData>();

    public WeaponData Equipped { get; private set; }
    public bool HasAnyWeapon { get { return owned.Count > 0; } }
    public List<WeaponData> AllWeapons { get { return allWeapons; } }

    private bool hasPreferredWeapon;
    private WeaponType preferredWeaponType = WeaponType.Pistol;

    private bool IsNightNow => GameManager.Instance != null && GameManager.Instance.CurrentPhase == GamePhase.Night;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        ResolveWeaponRendererIfNeeded();
        if (autoUnequipAtDay && weaponRenderer != null)
            weaponRenderer.enabled = false;
    }

    private void Start()
    {
        ResolveWeaponRendererIfNeeded();

        if (GameManager.Instance != null)
            GameManager.Instance.OnPhaseChanged += HandlePhaseChanged;

        if (!HasAnyWeapon && starterWeapon != null)
            GrantWeapon(starterWeapon);

        ApplyPhaseWeaponState(GameManager.Instance != null ? GameManager.Instance.CurrentPhase : GamePhase.Day);
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
    }

    private void HandlePhaseChanged(GamePhase phase)
    {
        ApplyPhaseWeaponState(phase);
    }

    private void ApplyPhaseWeaponState(GamePhase phase)
    {
        if (phase == GamePhase.Night)
        {
            if (autoEquipAtNight && HasAnyWeapon)
                EquipPreferredOrFirst();
        }
        else if (autoUnequipAtDay)
        {
            Unequip();
        }
    }

    private void EquipPreferredOrFirst()
    {
        if (hasPreferredWeapon && owned.ContainsKey(preferredWeaponType))
        {
            EquipInternal(preferredWeaponType);
            return;
        }

        foreach (KeyValuePair<WeaponType, WeaponData> pair in owned)
        {
            preferredWeaponType = pair.Key;
            hasPreferredWeapon = true;
            EquipInternal(pair.Key);
            return;
        }
    }

    /// <summary>Bu silaha sahip miyiz (ayni tip, ayni veya ust kademe)?</summary>
    public bool IsOwned(WeaponData weapon)
    {
        WeaponData current;
        if (!owned.TryGetValue(weapon.type, out current)) return false;
        return (int)current.tier >= (int)weapon.tier;
    }

    /// <summary>Satin alinabilir mi? (bir onceki kademe gerekir)</summary>
    public bool CanPurchase(WeaponData weapon)
    {
        if (IsOwned(weapon)) return false;
        if (weapon.tier == WeaponTier.Mk1) return true;

        WeaponData current;
        if (!owned.TryGetValue(weapon.type, out current)) return false;
        return (int)current.tier == (int)weapon.tier - 1;
    }

    /// <summary>MarketUI'daki "Satin Al" butonundan cagrilir.</summary>
    public bool TryPurchase(WeaponData weapon)
    {
        if (!CanPurchase(weapon))
        {
            if (ToastNotification.Instance != null)
                ToastNotification.Instance.Show("Once bir onceki kademeyi almalisin.", 2.5f);
            return false;
        }

        if (!EconomyManager.Instance.TrySpendGold(weapon.price))
        {
            if (ToastNotification.Instance != null)
                ToastNotification.Instance.Show("Yeterli paran yok.", 2.5f);
            return false;
        }

        GrantWeapon(weapon);
        if (AudioManager.Instance != null) AudioManager.Instance.PlayPurchase();

        PlayerProgressStats.AddWeaponPurchased();

        int mk3Sayisi = 0;
        foreach (WeaponType tip in System.Enum.GetValues(typeof(WeaponType)))
        {
            WeaponData sahip = GetOwned(tip);
            if (sahip != null && sahip.tier == WeaponTier.Mk3) mk3Sayisi++;
        }
        PlayerProgressStats.SetWeaponTypesMaxed(mk3Sayisi);

        return true;
    }

    /// <summary>Ayni tipin eski kademesinin yerini alir (upgrade mantigi).</summary>
    private void GrantWeapon(WeaponData weapon)
    {
        owned[weapon.type] = weapon;
        preferredWeaponType = weapon.type;
        hasPreferredWeapon = true;

        if (autoUnequipAtDay && !IsNightNow)
            Unequip();
        else
            EquipInternal(weapon.type);
    }

    /// <summary>MarketUI'daki "Kusan" butonundan cagrilir.</summary>
    public void Equip(WeaponType type)
    {
        if (!owned.ContainsKey(type)) return;

        preferredWeaponType = type;
        hasPreferredWeapon = true;

        if (autoUnequipAtDay && !IsNightNow)
        {
            Unequip();
            return;
        }

        EquipInternal(type);
    }

    private void EquipInternal(WeaponType type)
    {
        WeaponData data;
        if (!owned.TryGetValue(type, out data)) return;

        Equipped = data;
        UpdateWeaponVisual(data);
    }

    /// <summary>Silahi satmaz; sadece oyuncunun elinden cikarir.</summary>
    public void Unequip()
    {
        Equipped = null;
        ResolveWeaponRendererIfNeeded();
        if (weaponRenderer != null)
            weaponRenderer.enabled = false;
    }

    private void UpdateWeaponVisual(WeaponData weapon)
    {
        ResolveWeaponRendererIfNeeded();
        if (weaponRenderer == null) return;

        if (weapon == null)
        {
            weaponRenderer.enabled = false;
            return;
        }

        if (weapon.weaponSprite != null)
            weaponRenderer.sprite = weapon.weaponSprite;

        weaponRenderer.enabled = true;
    }

    private void ResolveWeaponRendererIfNeeded()
    {
        if (weaponRenderer != null) return;

        Transform firePoint = transform.Find("FirePoint");
        if (firePoint != null)
            weaponRenderer = firePoint.GetComponent<SpriteRenderer>();
    }

    public WeaponData GetOwned(WeaponType type)
    {
        WeaponData data;
        return owned.TryGetValue(type, out data) ? data : null;
    }

    // ── Kayit koprusu ──

    public void ApplySave(SaveData data)
    {
        owned.Clear();

        for (int i = 0; i < data.ownedWeapons.Count; i++)
        {
            WeaponSaveEntry entry = data.ownedWeapons[i];
            WeaponData found = FindWeapon((WeaponType)entry.weaponType, (WeaponTier)entry.weaponTier);
            if (found != null) owned[found.type] = found;
        }

        if (!HasAnyWeapon && starterWeapon != null)
            owned[starterWeapon.type] = starterWeapon;

        if (data.equippedWeaponType >= 0 && owned.ContainsKey((WeaponType)data.equippedWeaponType))
        {
            preferredWeaponType = (WeaponType)data.equippedWeaponType;
            hasPreferredWeapon = true;
        }

        ApplyPhaseWeaponState(GameManager.Instance != null ? GameManager.Instance.CurrentPhase : GamePhase.Day);
    }

    public void WriteToSave(SaveData data)
    {
        data.ownedWeapons.Clear();

        foreach (KeyValuePair<WeaponType, WeaponData> pair in owned)
        {
            WeaponSaveEntry entry = new WeaponSaveEntry();
            entry.weaponType = (int)pair.Key;
            entry.weaponTier = (int)pair.Value.tier;
            data.ownedWeapons.Add(entry);
        }

        if (Equipped != null)
            data.equippedWeaponType = (int)Equipped.type;
        else if (hasPreferredWeapon)
            data.equippedWeaponType = (int)preferredWeaponType;
        else
            data.equippedWeaponType = -1;
    }

    private WeaponData FindWeapon(WeaponType type, WeaponTier tier)
    {
        for (int i = 0; i < allWeapons.Count; i++)
            if (allWeapons[i].type == type && allWeapons[i].tier == tier)
                return allWeapons[i];
        return null;
    }
}