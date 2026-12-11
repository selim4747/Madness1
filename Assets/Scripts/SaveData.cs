// SaveData.cs — Tum kayit verisi (v4: Kasaba, Ic/Dis Mekan, Hediye, Ganimet, Hizli Seyahat dahil).
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using System;
using System.Collections.Generic;

[Serializable]
public class WeaponSaveEntry
{
    public int weaponType;
    public int weaponTier;
}

[Serializable]
public class ShelfSaveEntry
{
    public string bookId;
    public int stock;
    public bool isUnlocked;
}

[Serializable]
public class HikayeIlerlemeKaydi
{
    public string hikayeId;
    public string aktifSegmentId;
}

[Serializable]
public class OzelKitapDiyalogKaydi
{
    public string musteriIsmi;
    public List<string> acilanDiyaloglar = new List<string>();
}

[Serializable]
public class DedikoduKaydi
{
    public string dedikoduId;
    public bool ogrenildi;
    public bool paylasildi;
}

[Serializable]
public class CustomerSaveEntry
{
    public int prefabTipi;
    public float x, y;
    public int durum;
    public string kimlikIsmi;
    public string tasinanKitapId;
    public float bekleyisSayaci;
    public float sabirSayaci;
}

[Serializable]
public class RequiredModSaveEntry
{
    public string modId = "";
    public string modIdentity = "";
    public string version = "";
}

[Serializable]
public class SaveData
{
    public int saveSchemaVersion = 4;
    public string slotName = "";
    public List<RequiredModSaveEntry> requiredMods = new List<RequiredModSaveEntry>();
    public List<Madness.Mods.ModSaveEntry> modStates = new List<Madness.Mods.ModSaveEntry>();

    // --- OTURUM DURUMU ---
    public bool oturumDurumuVar = false;
    public float playerX = 0f;
    public float playerY = 0f;
    public float dayTimeRemaining = 0f;
    public int currentPhase = (int)GamePhase.Day;
    public float mesaiSayaci = 0f;
    public List<CustomerSaveEntry> aktifMusteriler = new List<CustomerSaveEntry>();

    // --- Genel ilerleme ---
    public int currentDay = 1;
    public int gold = 0;
    public bool tutorialCompleted = false;

    // --- Slot bilgisi ---
    public string saveTimestamp = "";
    public float totalPlayTimeSeconds = 0f;

    // --- Karakter statlari ---
    public int maxHealth = 10;
    public float damageStat = 2f;
    public float speedStat = 1.5f;

    // --- Yukseltme seviyeleri ---
    public int healthLevel = 0;
    public int damageLevel = 0;
    public int speedLevel = 0;
    public int personnelCapacityLevel = 0;
    public int spotlightWidthLevel = 0;

    // --- Ekonomi Enflasyonu ---
    public float ekonomiEnflasyonCarpani = 1f;

    // --- Silahlar ---
    public List<WeaponSaveEntry> ownedWeapons = new List<WeaponSaveEntry>();
    public int equippedWeaponType = (int)WeaponType.Pistol;

    // --- Dukkan / Raf ---
    public int shopsUnlocked = 1;
    public List<ShelfSaveEntry> shelves = new List<ShelfSaveEntry>();
    public List<int> unlockedDeskIndices = new List<int>();

    // --- Musteri / Memnuniyet ---
    public float dailyCapacity = 10f;
    public float lastSatisfactionRatio = 1f;

    // --- Katalog & Basarimlar ---
    public List<string> discoveredBookIds = new List<string>();
    public List<string> metCustomerNames = new List<string>();
    public List<string> revealedCustomerPreferences = new List<string>();
    public List<string> unlockedAchievementIds = new List<string>();
    public bool metaBasarimTamamlandi = false;
    public bool ozelRafAcikMi = false;
    public List<IliskiKaydi> musteriIliskileri = new List<IliskiKaydi>();
    public List<DedikoduKaydi> dedikoduKayitlari = new List<DedikoduKaydi>();

    public int totalJokerBooksSold = 0;
    public int totalUniqueBooksSold = 0;
    public int totalWeaponsPurchased = 0;
    public int totalWeaponTypesMaxed = 0;
    public int totalStudyDeskSessionsServed = 0;
    public int totalFesSwapCount = 0;
    public int totalRegularCustomersCount = 0;

    // --- Kumulatif sayaclar ---
    public int totalBooksSold = 0;
    public int totalMythicBooksSold = 0;
    public int totalThievesCaught = 0;
    public int totalStudentsServed = 0;
    public int totalBossesKilled = 0;
    public int totalDealerOffersAccepted = 0;
    public int highestDayReached = 1;

    public int totalEnemiesKilled = 0;
    public int totalGoldEarnedLifetime = 0;
    public int totalUpgradesPurchased = 0;
    public int totalGardenVisitsServed = 0;
    public int totalStoryGuestsMet = 0;
    public int totalUniqueCustomersMet = 0;
    public int totalLowHealthSurvivals = 0;
    public int totalVIPCustomersServed = 0;

    // --- Hikaye ---
    public List<string> triggeredStoryEventIds = new List<string>();
    public List<string> tanisilanKonukIdleri = new List<string>();
    public List<string> tamamlananOzelHikayeler = new List<string>();
    public List<HikayeIlerlemeKaydi> aktifOzelHikayeIlerlemeleri = new List<HikayeIlerlemeKaydi>();
    public List<OzelKitapDiyalogKaydi> acilanOzelKitapDiyaloglari = new List<OzelKitapDiyalogKaydi>();
    public bool fesOlayiOldu = false;
    public bool fesAforda = false;

    // --- Gunduz 2.0 (Slot bazli) ---
    public List<NPCKayitDurumu> npcKayitDurumlari = new List<NPCKayitDurumu>();
    public bool aforIseAlindi = false;
    public int aforKademe = 0;
    public int ozelSaticiJokerStogu = 0;

    // --- v2 Sistemleri (Slot bazli) ---
    public List<EnvanterSlotKaydi> envanterSlotlari = new List<EnvanterSlotKaydi>();
    public List<HeykelKaideKaydi> heykelKaideleri = new List<HeykelKaideKaydi>();
    public List<MusteriKitapGecmisiKaydi> musteriKitapGecmisleri = new List<MusteriKitapGecmisiKaydi>();
    public List<KaraKitapBildirimKaydi> karaKitapBildirimleri = new List<KaraKitapBildirimKaydi>();
    public GunlukOlayKaydi gunlukOlayKaydi = new GunlukOlayKaydi();

    // --- v3 Kasaba & Ic/Dis Mekan Sistemleri (Slot bazli) ---
    public string aktifBinaId = "kutuphane";
    public int aktifKatIndex = 0;
    public int sonGanimetHediyeGunu = -1;
    public List<string> bugunToplananGanimetIdleri = new List<string>();
    public List<string> bugunHediyeVerilenNpcler = new List<string>();
    public List<string> acilanHizliSeyahatDuraklari = new List<string>();

    // --- Ayarlar ---
    public float musicVolume = 0.7f;
    public float sfxVolume = 1f;
    public int language = (int)GameLanguage.Turkish;
}
