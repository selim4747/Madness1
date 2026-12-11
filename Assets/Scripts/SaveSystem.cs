// SaveSystem.cs — 5 isimlendirilebilir slot + gun basi otomatik snapshot (v4: Tum kasaba sistemleri dahil)
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using Madness.Mods;
using System;
using System.IO;
using System.Collections;

public class SaveSystem : MonoBehaviour
{
    public static SaveSystem Instance { get; private set; }
    public SaveData Current { get; private set; } = new SaveData();

    public const int SlotCount = 5;
    private const string SnapshotFileName = "day_snapshot.json";

    public int ActiveSlot { get; private set; } = -1;

    public static int PendingLoadSlot = -1;
    public const int PendingNewGame = -2;
    private static int pendingNewGameSlot = 0;

    private float sessionStartTime;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        sessionStartTime = Time.unscaledTime;
    }

    public static SaveSystem EnsureExists()
    {
        if (Instance != null) return Instance;
        return new GameObject("SaveSystem").AddComponent<SaveSystem>();
    }

    private void Start()
    {
        StartCoroutine(OtomatikKayitDongusu());
    }

    private IEnumerator OtomatikKayitDongusu()
    {
        WaitForSeconds bekleme = new WaitForSeconds(10f);
        while (true)
        {
            yield return bekleme;
            if (ActiveSlot >= 0) SaveToSlot(ActiveSlot);
        }
    }

    private string SlotPath(int slot) => Path.Combine(Application.persistentDataPath, "save_slot_" + slot + ".json");
    private string SnapshotPath => Path.Combine(Application.persistentDataPath, SnapshotFileName);

    private void OnApplicationPause(bool paused) { if (paused && ActiveSlot >= 0) SaveToSlot(ActiveSlot); }
    private void OnApplicationQuit() { if (ActiveSlot >= 0) SaveToSlot(ActiveSlot); }

    public static void RequestLoadSlot(int slot) { if (slot >= 0 && slot < SlotCount) PendingLoadSlot = slot; }
    public static void RequestNewGame(int slot) { if (slot >= 0 && slot < SlotCount) { PendingLoadSlot = PendingNewGame; pendingNewGameSlot = slot; } }

    public bool ConsumePendingIntent()
    {
        if (PendingLoadSlot == PendingNewGame)
        {
            StartFreshGame(pendingNewGameSlot);
            PendingLoadSlot = -1;
            return false;
        }
        if (PendingLoadSlot >= 0)
        {
            LoadFromSlot(PendingLoadSlot);
            PendingLoadSlot = -1;
            return true;
        }
        return false;
    }

    public void SaveSnapshot()
    {
        GatherFromScene();
        WriteJson(SnapshotPath, Current, false);
    }

    public void LoadSnapshot()
    {
        SaveData loaded = ReadJson(SnapshotPath);
        if (loaded == null) return;
        Current = loaded;
        ApplyToScene();
    }

    public void SaveToSlot(int slot)
    {
        if (!IsValidSlot(slot)) { DevLog.Warning("[SaveSystem] Geçersiz slot: " + slot); return; }
        GatherFromScene();
        if (string.IsNullOrWhiteSpace(Current.slotName)) Current.slotName = "Kayıt " + (slot + 1);
        Current.saveTimestamp = DateTime.Now.ToString("dd.MM.yyyy HH:mm");
        Current.totalPlayTimeSeconds += Time.unscaledTime - sessionStartTime;
        sessionStartTime = Time.unscaledTime;

        WriteJson(SlotPath(slot), Current, true);
        ActiveSlot = slot;
    }

    public bool SlotExists(int slot) => File.Exists(SlotPath(slot));

    public bool HasAnySave()
    {
        for (int i = 0; i < SlotCount; i++)
            if (SlotExists(i)) return true;
        return false;
    }

    public string GetSlotName(int slot)
    {
        SaveData data = PeekSlot(slot);
        return data == null || string.IsNullOrWhiteSpace(data.slotName) ? "Kayıt " + (slot + 1) : data.slotName;
    }

    public bool RenameSlot(int slot, string name)
    {
        if (!IsValidSlot(slot) || !SlotExists(slot)) return false;
        SaveData data = PeekSlot(slot);
        if (data == null) return false;
        data.slotName = string.IsNullOrWhiteSpace(name) ? "Kayıt " + (slot + 1) : name.Trim();
        WriteJson(SlotPath(slot), data, true);
        if (ActiveSlot == slot) Current.slotName = data.slotName;
        return true;
    }

    public SaveData[] GetAllSlotSummaries()
    {
        SaveData[] result = new SaveData[SlotCount];
        for (int i = 0; i < SlotCount; i++) result[i] = PeekSlot(i);
        return result;
    }

    public string GetRequiredModsText(int slot)
    {
        SaveData data = PeekSlot(slot);
        if (data == null || data.requiredMods == null || data.requiredMods.Count == 0) return "Gereken mod yok";
        System.Text.StringBuilder text = new System.Text.StringBuilder();
        for (int i = 0; i < data.requiredMods.Count; i++)
        {
            RequiredModSaveEntry mod = data.requiredMods[i];
            if (mod == null) continue;
            if (text.Length > 0) text.Append(", ");
            text.Append(string.IsNullOrEmpty(mod.modIdentity) ? mod.modId : mod.modIdentity);
        }
        return text.ToString();
    }

    public void LoadFromSlot(int slot)
    {
        if (!IsValidSlot(slot)) return;
        SaveData loaded = ReadJson(SlotPath(slot));
        if (loaded == null) return;

        Current = loaded;
        ActiveSlot = slot;
        sessionStartTime = Time.unscaledTime;
        ApplyToScene();
    }

    public void DeleteSlot(int slot)
    {
        if (!IsValidSlot(slot)) return;
        if (SlotExists(slot)) File.Delete(SlotPath(slot));
        if (ActiveSlot == slot) ActiveSlot = -1;
    }

    public void StartFreshGame(int slot)
    {
        if (!IsValidSlot(slot)) return;
        Current = new SaveData();
        ActiveSlot = slot;
        sessionStartTime = Time.unscaledTime;

        PlayerProgressStats.ResetAll();
        if (SamimiyetVeBilgiYoneticisi.Instance != null) SamimiyetVeBilgiYoneticisi.Instance.Sifirla();
        if (AforIseAlmaYoneticisi.Instance != null) AforIseAlmaYoneticisi.Instance.Sifirla();
        if (OzelKitapSaticisi.Instance != null) OzelKitapSaticisi.Instance.Sifirla();
        if (EnvanterYoneticisi.Instance != null) EnvanterYoneticisi.Instance.Sifirla();
        if (HeykelYoneticisi.Instance != null) HeykelYoneticisi.Instance.Sifirla();
        if (MusteriKitapGecmisiYoneticisi.Instance != null) MusteriKitapGecmisiYoneticisi.Instance.Sifirla();
        if (KaraKitapBildirimYoneticisi.Instance != null) KaraKitapBildirimYoneticisi.Instance.Sifirla();
        if (GunlukOlayYoneticisi.Instance != null) GunlukOlayYoneticisi.Instance.Sifirla();
        if (BinaGecisYoneticisi.Instance != null) BinaGecisYoneticisi.Instance.Sifirla();
        if (SokakGanimetVeHediyeYoneticisi.Instance != null) SokakGanimetVeHediyeYoneticisi.Instance.Sifirla();
        if (HizliSeyahatYoneticisi.Instance != null) HizliSeyahatYoneticisi.Instance.Sifirla();
        if (File.Exists(SnapshotPath)) File.Delete(SnapshotPath);
    }

    public SaveData PeekSlot(int slot) => IsValidSlot(slot) ? ReadJson(SlotPath(slot)) : null;
    private bool IsValidSlot(int slot) => slot >= 0 && slot < SlotCount;

    private void WriteJson(string path, SaveData data, bool prettyPrint)
    {
        try
        {
            string temp = path + ".tmp";
            string backup = path + ".bak";
            File.WriteAllText(temp, JsonUtility.ToJson(data, prettyPrint));
            if (!File.Exists(path))
            {
                File.Move(temp, path);
            }
            else
            {
                try { File.Replace(temp, path, backup); }
                catch (PlatformNotSupportedException) { File.Copy(path, backup, true); File.Delete(path); File.Move(temp, path); }
                catch (IOException) { File.Copy(path, backup, true); File.Delete(path); File.Move(temp, path); }
            }
        }
        catch (Exception e) { DevLog.Error("[SaveSystem] Kayit yazilamadi: " + e.Message); }
    }

    private SaveData ReadJson(string path)
    {
        if (!File.Exists(path)) return null;
        try
        {
            SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            if (data == null) DevLog.Warning("[SaveSystem] Kayit bos: " + path);
            return data;
        }
        catch (Exception e)
        {
            DevLog.Error("[SaveSystem] Kayit bozuk, atlaniyor: " + e.Message);
            return null;
        }
    }

    private void ApplyToScene()
    {
        ModRuntime.EnsureExists().ApplySave(Current);
        PlayerProgressStats.ApplySave(Current);
        BookCatalogUI.ApplySaveStatic(Current);

        if (EconomyManager.Instance != null) EconomyManager.Instance.ApplySave(Current);
        if (PlayerStats.Instance != null) PlayerStats.Instance.ApplySave(Current);
        if (WeaponInventory.Instance != null) WeaponInventory.Instance.ApplySave(Current);
        if (ShopManager.Instance != null) ShopManager.Instance.ApplySave(Current);
        if (CharacterUpgradeManager.Instance != null) CharacterUpgradeManager.Instance.ApplySave(Current);
        if (PersonnelCapacityUpgrade.Instance != null) PersonnelCapacityUpgrade.Instance.ApplySave(Current);
        if (PlayerSpotlightController.Instance != null) PlayerSpotlightController.Instance.ApplySave(Current);
        if (StudentDeskManager.Instance != null) StudentDeskManager.Instance.ApplySave(Current);
        if (SatisfactionTracker.Instance != null) SatisfactionTracker.Instance.ApplySave(Current);
        if (AchievementManager.Instance != null) AchievementManager.Instance.ApplySave(Current);
        if (StoryManager.Instance != null) StoryManager.Instance.ApplySave(Current);
        CustomerCatalogUI.ApplySaveStatic(Current);
        if (FesYonetici.Instance != null) FesYonetici.Instance.ApplySave(Current);
        if (HikayeKonuguYoneticisi.Instance != null) HikayeKonuguYoneticisi.Instance.ApplySave(Current);
        if (GeciciHikayeKonuguYoneticisi.Instance != null) GeciciHikayeKonuguYoneticisi.Instance.ApplySave(Current);
        if (OzelKitapDiyaloglariYoneticisi.Instance != null) OzelKitapDiyaloglariYoneticisi.Instance.ApplySave(Current);
        if (OzelRafController.Instance != null) OzelRafController.Instance.ApplySave(Current);
        if (SadikMusteriYoneticisi.Instance != null) SadikMusteriYoneticisi.Instance.ApplySave(Current);
        if (DedikoduYoneticisi.Instance != null) DedikoduYoneticisi.Instance.ApplySave(Current);
        if (SatinAlmaEnflasyonYoneticisi.Instance != null) SatinAlmaEnflasyonYoneticisi.Instance.ApplySave(Current);
        if (SamimiyetVeBilgiYoneticisi.Instance != null) SamimiyetVeBilgiYoneticisi.Instance.ApplySave(Current);
        if (AforIseAlmaYoneticisi.Instance != null) AforIseAlmaYoneticisi.Instance.ApplySave(Current);
        if (OzelKitapSaticisi.Instance != null) OzelKitapSaticisi.Instance.ApplySave(Current);
        if (EnvanterYoneticisi.Instance != null) EnvanterYoneticisi.Instance.ApplySave(Current);
        if (HeykelYoneticisi.Instance != null) HeykelYoneticisi.Instance.ApplySave(Current);
        if (MusteriKitapGecmisiYoneticisi.Instance != null) MusteriKitapGecmisiYoneticisi.Instance.ApplySave(Current);
        if (KaraKitapBildirimYoneticisi.Instance != null) KaraKitapBildirimYoneticisi.Instance.ApplySave(Current);
        if (GunlukOlayYoneticisi.Instance != null) GunlukOlayYoneticisi.Instance.ApplySave(Current);
        if (BinaGecisYoneticisi.Instance != null) BinaGecisYoneticisi.Instance.ApplySave(Current);
        if (SokakGanimetVeHediyeYoneticisi.Instance != null) SokakGanimetVeHediyeYoneticisi.Instance.ApplySave(Current);
        if (HizliSeyahatYoneticisi.Instance != null) HizliSeyahatYoneticisi.Instance.ApplySave(Current);
        if (GameManager.Instance != null) GameManager.Instance.ApplySave(Current);
        if (AudioManager.Instance != null) AudioManager.Instance.ApplySave(Current);
        if (LocalizationManager.Instance != null) LocalizationManager.Instance.ApplySave(Current);
    }

    private void GatherFromScene()
    {
        ModRuntime.EnsureExists().WriteToSave(Current);
        PlayerProgressStats.WriteToSave(Current);
        BookCatalogUI.WriteToSaveStatic(Current);

        if (EconomyManager.Instance != null) EconomyManager.Instance.WriteToSave(Current);
        if (PlayerStats.Instance != null) PlayerStats.Instance.WriteToSave(Current);
        if (WeaponInventory.Instance != null) WeaponInventory.Instance.WriteToSave(Current);
        if (ShopManager.Instance != null) ShopManager.Instance.WriteToSave(Current);
        if (CharacterUpgradeManager.Instance != null) CharacterUpgradeManager.Instance.WriteToSave(Current);
        if (PersonnelCapacityUpgrade.Instance != null) PersonnelCapacityUpgrade.Instance.WriteToSave(Current);
        if (PlayerSpotlightController.Instance != null) PlayerSpotlightController.Instance.WriteToSave(Current);
        if (StudentDeskManager.Instance != null) StudentDeskManager.Instance.WriteToSave(Current);
        if (SatisfactionTracker.Instance != null) SatisfactionTracker.Instance.WriteToSave(Current);
        if (AchievementManager.Instance != null) AchievementManager.Instance.WriteToSave(Current);
        if (StoryManager.Instance != null) StoryManager.Instance.WriteToSave(Current);
        CustomerCatalogUI.WriteToSaveStatic(Current);
        if (FesYonetici.Instance != null) FesYonetici.Instance.WriteToSave(Current);
        if (HikayeKonuguYoneticisi.Instance != null) HikayeKonuguYoneticisi.Instance.WriteToSave(Current);
        if (GeciciHikayeKonuguYoneticisi.Instance != null) GeciciHikayeKonuguYoneticisi.Instance.WriteToSave(Current);
        if (OzelKitapDiyaloglariYoneticisi.Instance != null) OzelKitapDiyaloglariYoneticisi.Instance.WriteToSave(Current);
        if (OzelRafController.Instance != null) OzelRafController.Instance.WriteToSave(Current);
        if (SadikMusteriYoneticisi.Instance != null) SadikMusteriYoneticisi.Instance.WriteToSave(Current);
        if (DedikoduYoneticisi.Instance != null) DedikoduYoneticisi.Instance.WriteToSave(Current);
        if (SatinAlmaEnflasyonYoneticisi.Instance != null) SatinAlmaEnflasyonYoneticisi.Instance.WriteToSave(Current);
        if (SamimiyetVeBilgiYoneticisi.Instance != null) SamimiyetVeBilgiYoneticisi.Instance.WriteToSave(Current);
        if (AforIseAlmaYoneticisi.Instance != null) AforIseAlmaYoneticisi.Instance.WriteToSave(Current);
        if (OzelKitapSaticisi.Instance != null) OzelKitapSaticisi.Instance.WriteToSave(Current);
        if (EnvanterYoneticisi.Instance != null) EnvanterYoneticisi.Instance.WriteToSave(Current);
        if (HeykelYoneticisi.Instance != null) HeykelYoneticisi.Instance.WriteToSave(Current);
        if (MusteriKitapGecmisiYoneticisi.Instance != null) MusteriKitapGecmisiYoneticisi.Instance.WriteToSave(Current);
        if (KaraKitapBildirimYoneticisi.Instance != null) KaraKitapBildirimYoneticisi.Instance.WriteToSave(Current);
        if (GunlukOlayYoneticisi.Instance != null) GunlukOlayYoneticisi.Instance.WriteToSave(Current);
        if (BinaGecisYoneticisi.Instance != null) BinaGecisYoneticisi.Instance.WriteToSave(Current);
        if (SokakGanimetVeHediyeYoneticisi.Instance != null) SokakGanimetVeHediyeYoneticisi.Instance.WriteToSave(Current);
        if (HizliSeyahatYoneticisi.Instance != null) HizliSeyahatYoneticisi.Instance.WriteToSave(Current);
        if (GameManager.Instance != null) GameManager.Instance.WriteToSave(Current);
        if (AudioManager.Instance != null) AudioManager.Instance.WriteToSave(Current);
        if (LocalizationManager.Instance != null) LocalizationManager.Instance.WriteToSave(Current);
    }
}
