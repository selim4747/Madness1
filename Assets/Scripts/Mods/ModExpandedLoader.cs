// ModExpandedLoader.cs — Madness Content Patcher & Expanded Motoru (PC & Android IL2CPP %100 uyumlu)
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

            if (activePatches.Count > 0)
            {
                const string patchOwner = "__madness_content_patcher";
                activeOwners.Add(patchOwner);
                ModEventBus.Subscribe<DayContext>(_ => EvaluatePatches(), 0, patchOwner);
                ModEventBus.Subscribe<PhaseChangedContext>(_ => EvaluatePatches(), 0, patchOwner);
                ModEventBus.Subscribe<SaleContext>(ApplyPricePatches, 0, patchOwner);
            }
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
                        if (!string.IsNullOrWhiteSpace(n.portraitPath))
                        {
                            Sprite p = LoadPngSprite(SafePath(modDir, n.portraitPath), 16f);
                            if (p != null) ModContentOverride.Register(owner, "portrait_" + n.npcIsmi, p);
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

                // Ozel sprite'li coklu katli mod evleri / dukkanlari (hazir sablon yok!)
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
                    }
                }

                Debug.Log("[ModExpandedLoader] " + modId + " yuklendi: " +
                          loadedNpcs.Count + " NPC, " + loadedBooks.Count + " kitap, " +
                          loadedItems.Count + " esya, " + loadedStatues.Count + " heykel, " +
                          loadedBuildings.Count + " bina.");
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
