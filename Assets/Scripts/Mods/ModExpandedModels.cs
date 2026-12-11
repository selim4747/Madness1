// ModExpandedModels.cs — MadModder v4 (genres, items, statues, custom multi-floor buildings, npcs, books, patches)
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using System;
using System.Collections.Generic;

namespace Madness.Mods
{
    [Serializable]
    public sealed class ModVisualsFile
    {
        public List<ModSpriteOverrideEntry> sprites = new List<ModSpriteOverrideEntry>();
        public List<ModAnimationEntry> animations = new List<ModAnimationEntry>();
    }

    [Serializable]
    public sealed class ModSpriteOverrideEntry
    {
        public string targetId = "";
        public string path = "";
        public float ppu = 16f;
    }

    [Serializable]
    public sealed class ModAnimationEntry
    {
        public string name = "";
        public float fps = 8f;
        public float ppu = 16f;
        public List<string> frames = new List<string>();
    }

    [Serializable]
    public sealed class ModPatchesFile
    {
        public List<ModPatchEntry> patches = new List<ModPatchEntry>();
    }

    [Serializable]
    public sealed class ModPatchEntry
    {
        public string id = "";
        public string action = "";
        public string target = "";
        public string value = "";
        public ModPatchWhen when = new ModPatchWhen();
    }

    [Serializable]
    public sealed class ModPatchWhen
    {
        public int minDay = 1;
        public int maxDay = 0;
        public string friendshipNpc = "";
        public int minFriendship = 0;
        public string phase = "Any";
    }

    [Serializable]
    public sealed class ModExpandedContentFile
    {
        public int schemaVersion = 4;
        public List<ModExpandedGenreDto> genres = new List<ModExpandedGenreDto>();
        public List<ModExpandedNpcDto> npcs = new List<ModExpandedNpcDto>();
        public List<ModExpandedGossipDto> gossips = new List<ModExpandedGossipDto>();
        public List<ModExpandedBookDto> books = new List<ModExpandedBookDto>();
        public List<ModExpandedLocationDto> locations = new List<ModExpandedLocationDto>();
        public List<ModExpandedItemDto> items = new List<ModExpandedItemDto>();
        public List<ModExpandedStatueDto> statues = new List<ModExpandedStatueDto>();
        public List<ModExpandedBuildingDto> buildings = new List<ModExpandedBuildingDto>();
    }

    [Serializable]
    public sealed class ModExpandedBuildingDto
    {
        public string arsaId = "";
        public string binaAdi = "";
        public string binaTipi = "Ev"; // Ev, Dukkan, Atolye
        public string disSpritePath = "";
        public float disPpu = 16f;
        public List<string> sakinNpcler = new List<string>();
        public List<ModBinaKatDto> katlar = new List<ModBinaKatDto>();
    }

    [Serializable]
    public sealed class ModBinaKatDto
    {
        public int katIndex = 0;
        public string zeminSpritePath = "";
        public float ppu = 16f;
        public float girisOffsetX = 0f;
        public float girisOffsetY = -4f;
        public float cikisKapiX = 0f;
        public float cikisKapiY = -6f;
        public float merdivenYukariX = 5f;
        public float merdivenYukariY = 4f;
        public float merdivenAsagiX = -5f;
        public float merdivenAsagiY = 4f;
        public List<ModKutuDto> duvarKutulari = new List<ModKutuDto>();
    }

    [Serializable]
    public sealed class ModKutuDto
    {
        public float x = 0f;
        public float y = 0f;
        public float w = 1f;
        public float h = 1f;
    }

    [Serializable]
    public sealed class ModExpandedGenreDto
    {
        public string turId = "";
        public string gorunenAd = "";
    }

    [Serializable]
    public sealed class ModExpandedItemDto
    {
        public string esyaId = "";
        public string esyaAdi = "";
        public string aciklama = "";
        public string kategori = "Genel";
        public int maksStack = 25;
        public int satisFiyati = 0;
        public string bagliHeykelId = "";
        public string iconPath = "";
    }

    [Serializable]
    public sealed class ModExpandedStatueDto
    {
        public string heykelId = "";
        public string heykelAdi = "";
        public string aciklama = "";
        public int fiyat = 600;
        public string bonusTipi = "SatisFiyatiYuzde";
        public float bonusDegeri = 0.10f;
        public string envanterEsyaId = "";
        public string spritePath = "";
    }

    [Serializable]
    public sealed class ModExpandedNpcDto
    {
        public string npcIsmi = "";
        public string gorunenAd = "";
        public string aileAdi = "";
        public string meslek = "";
        public string lakap = "";
        public List<string> akrabalar = new List<string>();
        public string kitapZevki = "";
        public string gercekKimlik = "";
        public int baslangicMaxSamimiyet = 25;
        public List<SamimiyetTavanKurali> tavanGenislemeKurallari = new List<SamimiyetTavanKurali>();
        public string sikilmaCumlesi = "";
        public List<ModExpandedEventDto> siraliOlaylar = new List<ModExpandedEventDto>();
        public List<string> genelSohbetler = new List<string>();
        public string portraitPath = "";
    }

    [Serializable]
    public sealed class ModExpandedEventDto
    {
        public string olayId = "";
        public int gerekenSamimiyet = 0;
        public string acilanAlan = "NotEkle";
        public string pcBilgiNotu = "";
        public List<string> satirlar = new List<string>();
    }

    [Serializable]
    public sealed class ModExpandedGossipDto
    {
        public string dedikoduId = "";
        public string kaynakIsim = "";
        public string hedefIsim = "";
        public int minimumGun = 1;
        public string hedefBinaId = "";
        public string kiskirtEtkisi = "Yok";
        public string ogrenmeMetni = "";
        public string paylasimTepkiMetni = "";
    }

    [Serializable]
    public sealed class ModExpandedBookDto
    {
        public string kitapAdi = "";
        public bool ozelKitapMi = true;
        public string hedefNpcIsmi = "";
        public string turId = "";
        public int fiyat = 250;
        public int gunlukStok = 1;
        public string coverPath = "";
    }

    [Serializable]
    public sealed class ModExpandedLocationDto
    {
        public string binaId = "";
        public string gorunenAd = "";
        public int acilmaGunu = 25;
        public float x = 0f;
        public float y = 0f;
        public string odulTipi = "Altin";
        public int odulMiktari = 100;
        public string kesifSonucMetni = "";
        public string spritePath = "";
    }
}
