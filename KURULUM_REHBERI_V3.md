# Madness — Expanded & Content Patcher Motoru (V3)

Bu paket, **MadModder 2.0** uygulamasıyla oluşturulan `.madnessmod` (SWE tarzı 2.0 genişleme) paketlerini **Unity Editor veya AssetBundle gerekmeden** doğrudan PC ve Android IL2CPP'de çalıştırır.

## Dosyalar
1. `Assets/Scripts/Mods/ModExpandedModels.cs` — `visuals.json`, `expanded_content.json` ve `patches.json` veri modelleri.
2. `Assets/Scripts/Mods/ModSpriteAnimator.cs` — Moddan gelen kare kare PNG animasyon oynatıcı.
3. `Assets/Scripts/Mods/ModRuntimeVisualBridge.cs` — İstediğin karaktere/prefaba tak (`player_sprite`, `boss_sprite`, `afor_fesli` vb.), mod görseli veya animasyonu gelince otomatik değiştirir.
4. `Assets/Scripts/Mods/ModExpandedLoader.cs` — PNG yükleyici, Content Patcher (`when` gün/faz/samimiyet kuralları) ve genişleme içerik deposu.

## ModRuntime.cs İçine 2 Satırlık Bağlantı
`ModRuntime.cs` içinde:
1. `ReloadModSelection()` başında (`ModContentPackageLoader.UnloadAll();` altına):
   `ModExpandedLoader.UnloadAll();`
2. `ReloadModSelection()` içinde (`ModContentPackageLoader.LoadAll(this);` altına):
   `try { ModExpandedLoader.LoadAll(this); } catch (Exception ex) { Debug.LogError("[ModRuntime] Expanded yuklenemedi: " + ex); }`
