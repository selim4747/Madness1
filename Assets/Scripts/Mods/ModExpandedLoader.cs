// ModExpandedLoader.cs — Madness Content Patcher & Expanded Motoru + Tek Merkezli Mod NPC Fabrikasi (PC & Android IL2CPP)
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Madness.Mods
{
    public static class ModExpandedLoader
    {
        public sealed class RuntimeAnimation
        {
            public string Owner;
            public Sprite[] Frames;
            public float Fps;
        }

        private sealed class CachedModNpc
        {
            public string MusteriTipi;
            public NPCKimligi Kimlik;
        }

        private static readonly Dictionary<string, RuntimeAnimation> animations =
            new Dictionary<string, RuntimeAnimation>(StringComparer.OrdinalIgnoreCase);

        private static readonly List<ModPatchEntry> activePatches = new List<ModPatchEntry>();
        private static readonly List<ModExpandedNpcDto> loadedNpcs = new List<ModExpandedNpcDto>();
        private static readonly List<ModExpandedGossipDto> loadedGossips = new List<ModExpandedGossipDto>();
        private static readonly List<ModExpandedBookDto> loadedBooks = new List<ModExpandedBookDto>();
        private static readonly List<ModExpandedLocationDto> loadedLocations = new List<ModExpandedLocationDto>();
        private static readonly List<ModExpandedItemDto> loadedItems = new List<ModExpandedItemDto>();
        private static readonly List<ModExpandedStatueDto> loadedStatues = new List<ModExpandedStatueDto>();
        private static readonly List<ModExpandedBuildingDto> loadedBuildings = new List<ModExpandedBuildingDto>();
        private static readonly List<CachedModNpc> cachedModNpcs = new List<CachedModNpc>();
        private static readonly List<GameObject> spawnedLocationObjects = new List<GameObject>();
        private static readonly HashSet<string> activeOwners = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public static IReadOnlyList<ModExpandedNpcDto> LoadedNpcs => loadedNpcs;
        public static IReadOnlyList<ModExpandedGossipDto> LoadedGossips => loadedGossips;
        public static IReadOnlyList<ModExpandedBookDto> LoadedBooks => loadedBooks;
        public static IReadOnlyList<ModExpandedLocationDto> LoadedLocations => loadedLocations;
        public static IReadOnlyList<ModExpandedItemDto> LoadedItems => loadedItems;
        public static IReadOnlyList<ModExpandedStatueDto> LoadedStatues => loadedStatues;
        public static IReadOnlyList<ModExpandedBuildingDto> LoadedBuildings => loadedBuildings;

        public static void UnloadAll()
        {
            foreach (string owner in activeOwners)
            {
                ModEventBus.UnsubscribeOwner(owner);
                ModContentOverride.RemoveOwner(owner);
                KitapTuruKayitDefteri.ModTurleriniTemizle(owner);
            }
            activeOwners.Clear();
            animations.Clear();
            activePatches.Clear();
            loadedNpcs.Clear();
            loadedGossips.Clear();
            loadedBooks.Clear();
            loadedLocations.Clear();
            loadedItems.Clear();
            loadedStatues.Clear();
            loadedBuildings.Clear();
            cachedModNpcs.Clear();

            for (int i = 0; i < spawnedLocationObjects.Count; i++)
                if (spawnedLocationObjects[i] != null) UnityEngine.Object.Destroy(spawnedLocationObjects[i]);
            spawnedLocationObjects.Clear();
        }

        public static void LoadAll(ModRuntime runtime)
        {
            UnloadAll();
            if (runtime == null) return;

            for (int i = 0; i < runtime.LoadedManifests.Count; i++)
            {
                ModManifest manifest = runtime.LoadedManifests[i];
                if (manifest == null || !manifest.enabled) continue;
                if (!string.IsNullOrEmpty(runtime.GetDependencyError(manifest))) continue;

                string modDir = runtime.GetModDirectory(manifest.id);
                if (string.IsNullOrEmpty(modDir)) continue;

                string owner = manifest.id + "__expanded";
                activeOwners.Add(owner);

                LoadVisuals(owner, modDir, runtime, manifest.id);
                LoadExpandedContent(owner, modDir, runtime, manifest.id);
                LoadPatches(owner, modDir, runtime, manifest.id);
            }

            BuildModNpcCache();

            if (activePatches.Count > 0)
            {
                const string patchOwner = "__madness_content_patcher";
                activeOwners.Add(patchOwner);
                ModEventBus.Subscribe<DayContext>(_ => EvaluatePatches(), 0, patchOwner);
                ModEventBus.Subscribe<PhaseChangedContext>(_ => EvaluatePatches(), 0, patchOwner);
                ModEventBus.Subscribe<SaleContext>(ApplyPricePatches, 0, patchOwner);
            }
        }

        /// <summary>
        /// Mod paketlerinden gelen tum NPC'leri canli NPCKimligi olarak doner.
        /// musteriTipiFiltresi bos/null verilirse hepsi; "Normal", "Zengin", "VIP" veya "Ogrenci" verilirse ilgili havuz doner.
        /// </summary>
        public static List<NPCKimligi> GetModNpcKimlikleri(string musteriTipiFiltresi = null)
        {
            List<NPCKimligi> sonuc = new List<NPCKimligi>();
            bool filtreVar = !string.IsNullOrWhiteSpace(musteriTipiFiltresi);
            string temizFiltre = filtreVar ? musteriTipiFiltresi.Trim() : "";

            for (int i = 0; i < cachedModNpcs.Count; i++)
            {
                CachedModNpc item = cachedModNpcs[i];
                if (item == null || item.Kimlik == null) continue;
                if (filtreVar && !string.Equals(item.MusteriTipi, temizFiltre, StringComparison.OrdinalIgnoreCase)) continue;
                sonuc.Add(item.Kimlik);
            }
            return sonuc;
        }

        public static NPCKimligi FindModNpcKimligi(string npcIsmi)
        {
            if (string.IsNullOrWhiteSpace(npcIsmi)) return null;
            string aranan = npcIsmi.Trim();
            for (int i = 0; i < cachedModNpcs.Count; i++)
            {
                CachedModNpc item = cachedModNpcs[i];
                if (item != null && item.Kimlik != null &&
                    string.Equals(item.Kimlik.musteriIsmi, aranan, StringComparison.OrdinalIgnoreCase))
                    return item.Kimlik;
            }
            return null;
        }

        private static void BuildModNpcCache()
        {
            cachedModNpcs.Clear();
            HashSet<string> gorulen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < loadedNpcs.Count; i++)
            {
                ModExpandedNpcDto dto = loadedNpcs[i];
                if (dto == null || string.IsNullOrWhiteSpace(dto.npcIsmi)) continue;
                string key = dto.npcIsmi.Trim();
                if (!gorulen.Add(key)) continue;

                NPCKimligi kimlik = new NPCKimligi
                {
                    musteriIsmi = key,
                    cinsiyet = dto.cinsiyet == 0 ? Cinsiyet.Kadin : Cinsiyet.Erkek,
                    yas = dto.yas > 0 ? Mathf.Clamp(dto.yas, 10, 90) : 28,
                    loreHikayesi = string.IsNullOrWhiteSpace(dto.loreHikayesi) ? "Evrende sıradan bir vatandaş." : dto.loreHikayesi,
                    aileAdi = dto.aileAdi ?? "",
                    meslek = dto.meslek ?? "",
                    lakap = dto.lakap ?? "",
                    akrabalar = dto.akrabalar != null ? new List<string>(dto.akrabalar) : new List<string>(),
                    kitapZevkiOzelNot = dto.kitapZevki ?? "",
                    gercekKimlik = dto.gercekKimlik ?? "",
                    sabirCarpani = dto.sabirCarpani > 0.05f ? dto.sabirCarpani : 1f,
                    odemeCarpani = dto.odemeCarpani > 0.05f ? dto.odemeCarpani : 1f,
                    incelemeSuresiCarpani = dto.incelemeSuresiCarpani > 0.05f ? dto.incelemeSuresiCarpani : 1f,
                    sosyal = dto.sosyal,
                    baslangicMaxSamimiyet = dto.baslangicMaxSamimiyet > 0 ? dto.baslangicMaxSamimiyet : 25,
                    tavanGenislemeKurallari = dto.tavanGenislemeKurallari != null
                        ? new List<SamimiyetTavanKurali>(dto.tavanGenislemeKurallari)
                        : new List<SamimiyetTavanKurali>(),
                    sikilmaCumlesi = string.IsNullOrWhiteSpace(dto.sikilmaCumlesi)
                        ? "Bugünlük bu kadar sohbet yeter, biraz kitaplara bakayım."
                        : dto.sikilmaCumlesi,
                    genelSohbetler = dto.genelSohbetler != null ? new List<string>(dto.genelSohbetler) : new List<string>(),
                    ozelDiyaloglar = dto.genelSohbetler != null ? new List<string>(dto.genelSohbetler) : new List<string>(),
                    sevilenKitapIdleri = dto.sevilenKitapIdleri != null ? new List<string>(dto.sevilenKitapIdleri) : new List<string>(),
                    sevmedigiKitapIdleri = dto.sevmedigiKitapIdleri != null ? new List<string>(dto.sevmedigiKitapIdleri) : new List<string>(),
                    bayildigiEsyaIdleri = dto.bayildigiEsyaIdleri != null ? new List<string>(dto.bayildigiEsyaIdleri) : new List<string>(),
                    sevdigiEsyaIdleri = dto.sevdigiEsyaIdleri != null ? new List<string>(dto.sevdigiEsyaIdleri) : new List<string>(),
                    nefretEttigiEsyaIdleri = dto.nefretEttigiEsyaIdleri != null ? new List<string>(dto.nefretEttigiEsyaIdleri) : new List<string>(),
                    kutuphaneyeUgramaSansi = dto.kutuphaneyeUgramaSansi,
                    gunlukRutinDuraklari = dto.gunlukRutinDuraklari != null ? new List<string>(dto.gunlukRutinDuraklari) : new List<string>(),
                    siraliOlaylar = new List<SiraliOlayBlogu>(),
                    tekSeferlikSecimliOlaylar = new List<SecimliOlayBlogu>()
                };

                // Kitap turlerini ayristir (hem yerlesik KitapTuru enum'u hem mod ozel turleri)
                TurListesiniIsle(dto.sevilenTurler, kimlik.sevilenTurler, kimlik.sevilenOzelTurler);
                TurListesiniIsle(dto.sevmedigiTurler, kimlik.sevmedigiTurler, kimlik.sevmedigiOzelTurler);

                // Eski v3 modlari sadece kitapZevki ("Bilim, Tarih") yazdiysa otomatik tur esle
                if (kimlik.sevilenTurler.Count == 0 && kimlik.sevilenOzelTurler.Count == 0 && !string.IsNullOrWhiteSpace(dto.kitapZevki))
                {
                    string[] parcalar = dto.kitapZevki.Split(new[] { ',', ';', '/' }, StringSplitOptions.RemoveEmptyEntries);
                    TurListesiniIsle(parcalar, kimlik.sevilenTurler, kimlik.sevilenOzelTurler);
                }

                // Hic tur belirtilmediyse mod NPC raflara bos bakip isyan etmesin diye Roman ekle
                if (kimlik.sevilenTurler.Count == 0 && kimlik.sevilenOzelTurler.Count == 0 && kimlik.sevilenKitapIdleri.Count == 0)
                    kimlik.sevilenTurler.Add(KitapTuru.Roman);

                if (ModContentOverride.TryGet<Sprite>("portrait_" + key, out Sprite modPortre) && modPortre != null)
                    kimlik.portre = modPortre;

                if (ModContentOverride.TryGet<Sprite>("npc_body_" + key, out Sprite modGovde) && modGovde != null)
                    kimlik.tisortSprite = modGovde;

                if (dto.siraliOlaylar != null)
                {
                    for (int e = 0; e < dto.siraliOlaylar.Count; e++)
                    {
                        ModExpandedEventDto ev = dto.siraliOlaylar[e];
                        if (ev == null) continue;

                        NPCBilgiAlani alan = NPCBilgiAlani.NotEkle;
                        if (!string.IsNullOrWhiteSpace(ev.acilanAlan))
                            Enum.TryParse(ev.acilanAlan, true, out alan);

                        kimlik.siraliOlaylar.Add(new SiraliOlayBlogu
                        {
                            olayId = ev.olayId ?? "",
                            gerekenSamimiyet = ev.gerekenSamimiyet,
                            hedefNpcIsmi = ev.hedefNpcIsmi ?? "",
                            acilanAlan = alan,
                            pcBilgiNotu = ev.pcBilgiNotu ?? "",
                            satirlar = ev.satirlar != null ? new List<string>(ev.satirlar) : new List<string>()
                        });
                    }
                }

                if (dto.tekSeferlikSecimliOlaylar != null)
                {
                    for (int c = 0; c < dto.tekSeferlikSecimliOlaylar.Count; c++)
                    {
                        ModExpandedChoiceEventDto ch = dto.tekSeferlikSecimliOlaylar[c];
                        if (ch == null || string.IsNullOrWhiteSpace(ch.olayId)) continue;

                        SecimliOlayBlogu blok = new SecimliOlayBlogu
                        {
                            olayId = ch.olayId.Trim(),
                            gerekenSamimiyet = ch.gerekenSamimiyet,
                            soruMetni = ch.soruMetni ?? "",
                            secenekler = new List<SecimliDiyalogSecenegi>()
                        };

                        if (ch.secenekler != null)
                        {
                            for (int o = 0; o < ch.secenekler.Count; o++)
                            {
                                ModExpandedChoiceOptionDto opt = ch.secenekler[o];
                                if (opt == null) continue;
                                NPCBilgiAlani optAlan = NPCBilgiAlani.NotEkle;
                                if (!string.IsNullOrWhiteSpace(opt.acilanAlan))
                                    Enum.TryParse(opt.acilanAlan, true, out optAlan);

                                blok.secenekler.Add(new SecimliDiyalogSecenegi
                                {
                                    secenekMetni = opt.secenekMetni ?? "",
                                    tepkiMetni = opt.tepkiMetni ?? "",
                                    samimiyetDegisimi = opt.samimiyetDegisimi,
                                    hedefNpcIsmi = opt.hedefNpcIsmi ?? "",
                                    acilanAlan = optAlan,
                                    pcNotu = opt.pcNotu ?? ""
                                });
                            }
                        }
                        kimlik.tekSeferlikSecimliOlaylar.Add(blok);
                    }
                }

                string tip = string.IsNullOrWhiteSpace(dto.musteriTipi) ? "Normal" : dto.musteriTipi.Trim();
                cachedModNpcs.Add(new CachedModNpc { MusteriTipi = tip, Kimlik = kimlik });
            }
        }

        private static void TurListesiniIsle(IEnumerable<string> kaynak, List<KitapTuru> enumHedef, List<string> ozelHedef)
        {
            if (kaynak == null) return;
            foreach (string ham in kaynak)
            {
                if (string.IsNullOrWhiteSpace(ham)) continue;
                string temiz = ham.Trim();
                if (TryParseKitapTuru(temiz, out KitapTuru parsed))
                {
                    if (!enumHedef.Contains(parsed)) enumHedef.Add(parsed);
                }
                else
                {
                    if (!ozelHedef.Contains(temiz)) ozelHedef.Add(temiz);
                }
            }
        }

        private static bool TryParseKitapTuru(string text, out KitapTuru tur)
        {
            if (Enum.TryParse(text, true, out tur) && Enum.IsDefined(typeof(KitapTuru), tur))
                return true;

            string norm = text.ToLowerInvariant()
                .Replace("ş", "s").Replace("ı", "i").Replace("ç", "c")
                .Replace("ğ", "g").Replace("ö", "o").Replace("ü", "u")
                .Replace(" ", "");

            if (norm == "siir") { tur = KitapTuru.Siir; return true; }
            if (norm == "cizgiroman") { tur = KitapTuru.CizgiRoman; return true; }
            return Enum.TryParse(norm, true, out tur) && Enum.IsDefined(typeof(KitapTuru), tur);
        }

        public static bool TryGetAnimation(string animName, out Sprite[] frames, out float fps)
        {
            if (!string.IsNullOrWhiteSpace(animName) && animations.TryGetValue(animName.Trim(), out RuntimeAnimation anim) && anim != null)
            {
                frames = anim.Frames;
                fps = anim.Fps;
                return frames != null && frames.Length > 0;
            }
            frames = null;
            fps = 8f;
            return false;
        }

        public static Sprite LoadPngSprite(string fullPath, float ppu = 16f)
        {
            if (string.IsNullOrEmpty(fullPath) || !File.Exists(fullPath)) return null;
            try
            {
                byte[] bytes = File.ReadAllBytes(fullPath);
                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!tex.LoadImage(bytes)) return null;
                tex.filterMode = FilterMode.Point;
                tex.wrapMode = TextureWrapMode.Clamp;
                return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), Mathf.Max(1f, ppu));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ModExpandedLoader] PNG okunamadi (" + fullPath + "): " + ex.Message);
                return null;
            }
        }

        private static void LoadVisuals(string owner, string modDir, ModRuntime runtime, string modId)
        {
            string path = Path.Combine(modDir, "visuals.json");
            if (!File.Exists(path)) return;

            try
            {
                ModVisualsFile file = JsonUtility.FromJson<ModVisualsFile>(File.ReadAllText(path));
                if (file == null) return;

                if (file.sprites != null)
                {
                    for (int i = 0; i < file.sprites.Count; i++)
                    {
                        ModSpriteOverrideEntry s = file.sprites[i];
                        if (s == null || string.IsNullOrWhiteSpace(s.targetId) || string.IsNullOrWhiteSpace(s.path)) continue;
                        Sprite sp = LoadPngSprite(SafePath(modDir, s.path), s.ppu > 0f ? s.ppu : 16f);
                        if (sp != null) ModContentOverride.Register(owner, s.targetId.Trim(), sp);
                    }
                }

                if (file.animations != null)
                {
                    for (int i = 0; i < file.animations.Count; i++)
                    {
                        ModAnimationEntry a = file.animations[i];
                        if (a == null || string.IsNullOrWhiteSpace(a.name) || a.frames == null || a.frames.Count == 0) continue;
                        List<Sprite> list = new List<Sprite>();
                        float ppu = a.ppu > 0f ? a.ppu : 16f;
                        for (int f = 0; f < a.frames.Count; f++)
                        {
                            Sprite sp = LoadPngSprite(SafePath(modDir, a.frames[f]), ppu);
                            if (sp != null) list.Add(sp);
                        }
                        if (list.Count > 0)
                        {
                            animations[a.name.Trim()] = new RuntimeAnimation
                            {
                                Owner = owner,
                                Frames = list.ToArray(),
                                Fps = a.fps > 0f ? a.fps : 8f
                            };
                        }
                    }
                }
            }
            catch (Exception ex) { runtime.ReportDiagnostic(modId, "visuals.json hatasi: " + ex.Message, true); }
        }

        private static void LoadExpandedContent(string owner, string modDir, ModRuntime runtime, string modId)
        {
            string path = Path.Combine(modDir, "expanded_content.json");
            if (!File.Exists(path)) return;

            try
            {
                ModExpandedContentFile file = JsonUtility.FromJson<ModExpandedContentFile>(File.ReadAllText(path));
                if (file == null) return;

                if (file.genres != null)
                {
                    for (int i = 0; i < file.genres.Count; i++)
                    {
                        ModExpandedGenreDto g = file.genres[i];
                        if (g != null && !string.IsNullOrWhiteSpace(g.turId))
                            KitapTuruKayitDefteri.YeniTurKaydet(g.turId, g.gorunenAd, owner);
                    }
                }

                if (file.npcs != null)
                {
                    for (int i = 0; i < file.npcs.Count; i++)
                    {
                        ModExpandedNpcDto n = file.npcs[i];
                        if (n == null || string.IsNullOrWhiteSpace(n.npcIsmi)) continue;
                        string key = n.npcIsmi.Trim();
                        if (!string.IsNullOrWhiteSpace(n.portraitPath))
                        {
                            Sprite p = LoadPngSprite(SafePath(modDir, n.portraitPath), 16f);
                            if (p != null) ModContentOverride.Register(owner, "portrait_" + key, p);
                        }
                        if (!string.IsNullOrWhiteSpace(n.tisortSpritePath))
                        {
                            Sprite body = LoadPngSprite(SafePath(modDir, n.tisortSpritePath), 16f);
                            if (body != null) ModContentOverride.Register(owner, "npc_body_" + key, body);
                        }
                        loadedNpcs.Add(n);
                    }
                }

                if (file.gossips != null) loadedGossips.AddRange(file.gossips);

                if (file.books != null)
                {
                    for (int i = 0; i < file.books.Count; i++)
                    {
                        ModExpandedBookDto b = file.books[i];
                        if (b == null) continue;
                        if (!string.IsNullOrWhiteSpace(b.coverPath))
                        {
                            Sprite c = LoadPngSprite(SafePath(modDir, b.coverPath), 16f);
                            if (c != null) ModContentOverride.Register(owner, "book_" + b.kitapAdi, c);
                        }
                        loadedBooks.Add(b);
                    }
                }

                if (file.locations != null)
                {
                    for (int i = 0; i < file.locations.Count; i++)
                    {
                        ModExpandedLocationDto l = file.locations[i];
                        if (l == null || string.IsNullOrWhiteSpace(l.binaId)) continue;
                        if (!string.IsNullOrWhiteSpace(l.spritePath))
                        {
                            Sprite s = LoadPngSprite(SafePath(modDir, l.spritePath), 16f);
                            if (s != null) ModContentOverride.Register(owner, "location_" + l.binaId, s);
                        }
                        loadedLocations.Add(l);
                    }
                }

                if (file.items != null)
                {
                    for (int i = 0; i < file.items.Count; i++)
                    {
                        ModExpandedItemDto it = file.items[i];
                        if (it == null || string.IsNullOrWhiteSpace(it.esyaId)) continue;
                        if (!string.IsNullOrWhiteSpace(it.iconPath))
                        {
                            Sprite sp = LoadPngSprite(SafePath(modDir, it.iconPath), 16f);
                            if (sp != null) ModContentOverride.Register(owner, "item_" + it.esyaId.Trim(), sp);
                        }
                        loadedItems.Add(it);
                    }
                }

                if (file.statues != null)
                {
                    for (int i = 0; i < file.statues.Count; i++)
                    {
                        ModExpandedStatueDto st = file.statues[i];
                        if (st == null || string.IsNullOrWhiteSpace(st.heykelId)) continue;
                        if (!string.IsNullOrWhiteSpace(st.spritePath))
                        {
                            Sprite sp = LoadPngSprite(SafePath(modDir, st.spritePath), 16f);
                            if (sp != null) ModContentOverride.Register(owner, "statue_" + st.heykelId.Trim(), sp);
                        }
                        loadedStatues.Add(st);
                    }
                }

                if (file.buildings != null)
                {
                    for (int i = 0; i < file.buildings.Count; i++)
                    {
                        ModExpandedBuildingDto b = file.buildings[i];
                        if (b == null || string.IsNullOrWhiteSpace(b.arsaId)) continue;
                        string arsaKey = b.arsaId.Trim();

                        if (!string.IsNullOrWhiteSpace(b.disSpritePath))
                        {
                            Sprite disSp = LoadPngSprite(SafePath(modDir, b.disSpritePath), b.disPpu > 0f ? b.disPpu : 16f);
                            if (disSp != null) ModContentOverride.Register(owner, "building_ext_" + arsaKey, disSp);
                        }

                        if (b.katlar != null)
                        {
                            for (int k = 0; k < b.katlar.Count; k++)
                            {
                                ModBinaKatDto kat = b.katlar[k];
                                if (kat != null && !string.IsNullOrWhiteSpace(kat.zeminSpritePath))
                                {
                                    Sprite katSp = LoadPngSprite(SafePath(modDir, kat.zeminSpritePath), kat.ppu > 0f ? kat.ppu : 16f);
                                    if (katSp != null) ModContentOverride.Register(owner, "building_floor_" + arsaKey + "_" + k, katSp);
                                }
                            }
                        }

                        loadedBuildings.Add(b);
                        b.ownerModId = modId;
                    }
                }

                Debug.Log("[ModExpandedLoader] " + modId + " yuklendi: " +
                          loadedNpcs.Count + " NPC, " + loadedGossips.Count + " dedikodu, " +
                          loadedBooks.Count + " kitap, " + loadedItems.Count + " esya, " +
                          loadedStatues.Count + " heykel, " + loadedBuildings.Count + " bina.");
            }
            catch (Exception ex) { runtime.ReportDiagnostic(modId, "expanded_content.json hatasi: " + ex.Message, true); }
        }

        private static void LoadPatches(string owner, string modDir, ModRuntime runtime, string modId)
        {
            string path = Path.Combine(modDir, "patches.json");
            if (!File.Exists(path)) return;

            try
            {
                ModPatchesFile file = JsonUtility.FromJson<ModPatchesFile>(File.ReadAllText(path));
                if (file != null && file.patches != null)
                {
                    for (int i = 0; i < file.patches.Count; i++)
                    {
                        ModPatchEntry p = file.patches[i];
                        if (p == null) continue;
                        if (p.action == "replace_sprite" && !string.IsNullOrWhiteSpace(p.value))
                            p.value = SafePath(modDir, p.value);
                        activePatches.Add(p);
                    }
                }
            }
            catch (Exception ex) { runtime.ReportDiagnostic(modId, "patches.json hatasi: " + ex.Message, true); }
        }

        public static bool ConditionMatches(ModPatchWhen w)
        {
            if (w == null) return true;
            int day = GameManager.Instance != null ? GameManager.Instance.CurrentDay : 1;
            if (w.minDay > 0 && day < w.minDay) return false;
            if (w.maxDay > 0 && day > w.maxDay) return false;

            if (!string.IsNullOrWhiteSpace(w.phase) && !string.Equals(w.phase, "Any", StringComparison.OrdinalIgnoreCase))
            {
                if (GameManager.Instance != null)
                {
                    string cur = GameManager.Instance.CurrentPhase.ToString();
                    if (!string.Equals(cur, w.phase, StringComparison.OrdinalIgnoreCase)) return false;
                }
            }

            if (!string.IsNullOrWhiteSpace(w.friendshipNpc) && w.minFriendship > 0)
            {
                int puan = 0;
                if (SamimiyetVeBilgiYoneticisi.Instance != null)
                    puan = SamimiyetVeBilgiYoneticisi.Instance.SamimiyetAl(w.friendshipNpc);
                if (puan < w.minFriendship) return false;
            }
            return true;
        }

        private static void EvaluatePatches()
        {
            for (int i = 0; i < activePatches.Count; i++)
            {
                ModPatchEntry p = activePatches[i];
                if (p == null || !ConditionMatches(p.when)) continue;

                switch (p.action)
                {
                    case "replace_sprite":
                        Sprite sp = LoadPngSprite(p.value, 16f);
                        if (sp != null && !string.IsNullOrWhiteSpace(p.target))
                            ModContentOverride.Register("__madness_content_patcher", p.target, sp);
                        break;

                    case "show_toast":
                        if (ToastNotification.Instance != null && !string.IsNullOrWhiteSpace(p.value))
                            ToastNotification.Instance.Show(p.value, 4f);
                        break;

                    case "unlock_location":
                        if (MahalleBinaYoneticisi.Instance != null && !string.IsNullOrWhiteSpace(p.target))
                            MahalleBinaYoneticisi.Instance.BinaKesfiAc(p.target, p.id, p.value);
                        break;
                }
            }
        }

        private static void ApplyPricePatches(SaleContext ctx)
        {
            for (int i = 0; i < activePatches.Count; i++)
            {
                ModPatchEntry p = activePatches[i];
                if (p == null || p.action != "price_multiplier" || !ConditionMatches(p.when)) continue;
                if (float.TryParse(p.value, NumberStyles.Float, CultureInfo.InvariantCulture, out float mult) && mult > 0f)
                    ctx.Price = Mathf.Max(1, Mathf.RoundToInt(ctx.Price * mult));
            }
        }

        private static string SafePath(string modDir, string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath)) return "";
            string clean = relativePath.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
            string full = Path.GetFullPath(Path.Combine(modDir, clean));
            string root = Path.GetFullPath(modDir).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            return full.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? full : "";
        }
    }
}
