# Madness — Gündüz 2.0 Paketi V3 (Madness Expanded Mod Runtime)

Bu paket, **MadModder v2** ile üretilen `.madnessmod` (SVE tarzı 2.0 genişleme) paketlerini **Unity Editor / AssetBundle olmadan** hem PC'de hem Android IL2CPP'de doğrudan çalıştırır.

## Paket İçeriği (`Assets/Scripts/Mods/`)
- `ModVisualRuntimeLoader.cs` — `visuals.json` dosyasını okur, gün/faz koşuluna (`minDay`, `Day`/`Night`) göre PNG sprite'ları `FilterMode.Point` ile yükleyip `ModContentOverride`'a kaydeder.
- `ModSpriteAnimator.cs` — Kare kare PNG animasyonlarını oynatır (`ModVisualRuntimeLoader.TryAttachAnimation(obj, "anim_adi")`).
- `ModRuleEngine.cs` — `rules.json` içindeki `WHEN -> THEN` kurallarını Android IL2CPP'de %100 native çalıştırır.
- `ModExpandedContentLoader.cs` — `content_expanded.json` içindeki yeni NPC'leri (`NPCBilgiData`), dedikoduları (`DedikoduData`), Özel/Joker kitapları, mahalle/bulmaca noktalarını ve günlük olayları yükler.

## `ModRuntime.cs` İçine 3 Satırlık Bağlantı

`ReloadModSelection()` içinde `UnloadAll` kısmına ekle:
```csharp
ModVisualRuntimeLoader.UnloadAll();
ModRuleEngine.UnloadAll();
ModExpandedContentLoader.UnloadAll();
```

`ModConfigApplier.ApplyAll(this);` altına ekle:
```csharp
try { ModVisualRuntimeLoader.LoadAll(this); } catch (Exception ex) { Debug.LogError(ex); }
try { ModRuleEngine.ApplyAll(this); } catch (Exception ex) { Debug.LogError(ex); }
try { ModExpandedContentLoader.LoadAll(this); } catch (Exception ex) { Debug.LogError(ex); }
```
