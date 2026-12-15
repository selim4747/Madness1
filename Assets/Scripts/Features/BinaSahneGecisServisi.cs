using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using Madness.Mods;

/// <summary>
/// Lokasyon Scene'lerini (dış dünya ve bina içleri) değiştirir.
/// Oyun sistemleri, oyuncu ve kamera GameCore Scene'inde veya DontDestroyOnLoad altında
/// kalmalı; lokasyon Scene'leri ise Additive yüklenir ve geçiş tamamlanınca eskisi boşaltılır.
/// </summary>
[DefaultExecutionOrder(-950)]
public sealed class BinaSahneGecisServisi : MonoBehaviour
{
    public const string PersistentCoreSceneName = "GameCore";

    public static BinaSahneGecisServisi Instance { get; private set; }

    private readonly Stack<DonusKonumu> donusYigini = new Stack<DonusKonumu>();
    private bool gecisSuruyor;

    private sealed class DonusKonumu
    {
        public string sceneKey;
        public string spawnId;
        public string binaId;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void OtomatikOlustur()
    {
        EnsureExists();
    }

    public static BinaSahneGecisServisi EnsureExists()
    {
        if (Instance != null) return Instance;
        GameObject go = new GameObject(nameof(BinaSahneGecisServisi));
        return go.AddComponent<BinaSahneGecisServisi>();
    }

    /// <summary>
    /// GameCore açıldıktan sonra ilk lokasyonu yükler. GameCore aktif Scene olmalı;
    /// başlangıçta dönüş geçmişi oluşturulmaz.
    /// </summary>
    public bool TryStartLocation(
        string sceneName,
        string spawnId,
        string binaId,
        string modId = "",
        bool kameraSiniriUygula = false,
        Vector2 kameraMin = default,
        Vector2 kameraMax = default)
    {
        if (gecisSuruyor) return false;

        Scene coreScene = SceneManager.GetSceneByName(PersistentCoreSceneName);
        Scene sourceScene = SceneManager.GetActiveScene();
        PlayerController player = PlayerController.Instance;
        if (!coreScene.IsValid() || !coreScene.isLoaded || sourceScene != coreScene)
        {
            Debug.LogError("[BinaSahneGecisServisi] İlk lokasyon yalnızca aktif GameCore Scene'inden başlatılabilir.");
            return false;
        }
        if (player == null || !CoreSceneVeyaKalici(player.gameObject, coreScene))
        {
            Debug.LogError("[BinaSahneGecisServisi] Oyuncu GameCore Scene'inde veya DontDestroyOnLoad altında bulunmalı.");
            return false;
        }
        if (GameManager.Instance != null && !CoreSceneVeyaKalici(GameManager.Instance.gameObject, coreScene)) return false;
        if (SaveSystem.Instance != null && !CoreSceneVeyaKalici(SaveSystem.Instance.gameObject, coreScene)) return false;
        if (BinaGecisYoneticisi.Instance != null && !CoreSceneVeyaKalici(BinaGecisYoneticisi.Instance.gameObject, coreScene)) return false;
        if (CameraFollow.Instance != null && !CoreSceneVeyaKalici(CameraFollow.Instance.gameObject, coreScene)) return false;
        if (string.IsNullOrWhiteSpace(spawnId) || !SceneAnahtariniBul(sceneName, modId, out string targetKey)) return false;

        WorldLoadContext context = ModEventBus.Publish(new WorldLoadContext
        {
            WorldId = string.IsNullOrWhiteSpace(modId) ? (binaId ?? sceneName) : modId.Trim(),
            SceneName = sceneName.Trim(),
            Additive = true
        });
        if (context == null || context.CancelLoad) return false;

        StartCoroutine(GecisYukle(
            sourceScene,
            coreScene,
            player,
            targetKey,
            spawnId.Trim(),
            binaId,
            null,
            false,
            kameraSiniriUygula,
            kameraMin,
            kameraMax));
        gecisSuruyor = true;
        return true;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>
    /// Bir bina/lokasyon Scene'ine girer. Kaynak Scene'deki dönüş spawn ID'sini
    /// saklar; iç mekânın çıkış kapısı TryReturnToPreviousLocation çağırmalıdır.
    /// modId boş değilse Scene, ilgili mod AssetBundle'ında aranır.
    /// </summary>
    public bool TryEnterLocation(
        string sceneName,
        string spawnId,
        string binaId,
        string returnSpawnId,
        string sourceBinaId,
        string modId = "",
        bool kameraSiniriUygula = false,
        Vector2 kameraMin = default,
        Vector2 kameraMax = default)
    {
        if (gecisSuruyor)
        {
            Debug.LogWarning("[BinaSahneGecisServisi] Önceki Scene geçişi hâlâ sürüyor.");
            return false;
        }

        if (string.IsNullOrWhiteSpace(sceneName) || string.IsNullOrWhiteSpace(spawnId) || string.IsNullOrWhiteSpace(returnSpawnId))
        {
            Debug.LogWarning("[BinaSahneGecisServisi] Scene adı, giriş spawn ID'si ve dönüş spawn ID'si zorunludur.");
            return false;
        }

        if (!GecisOrtamiHazirMi(out Scene coreScene, out Scene sourceScene, out PlayerController player))
            return false;

        if (!SceneAnahtariniBul(sceneName.Trim(), modId, out string targetKey))
            return false;

        if (SceneAnahtari(sourceScene) == targetKey)
        {
            Debug.LogWarning("[BinaSahneGecisServisi] Hedef Scene zaten etkin lokasyon.");
            return false;
        }

        WorldLoadContext context = ModEventBus.Publish(new WorldLoadContext
        {
            WorldId = string.IsNullOrWhiteSpace(modId) ? (binaId ?? sceneName) : modId.Trim(),
            SceneName = sceneName.Trim(),
            Additive = true
        });
        if (context == null || context.CancelLoad)
        {
            Debug.LogWarning("[BinaSahneGecisServisi] Mod olayı Scene geçişini iptal etti: " + sceneName);
            return false;
        }

        StartCoroutine(GecisYukle(
            sourceScene,
            coreScene,
            player,
            targetKey,
            spawnId.Trim(),
            binaId,
            new DonusKonumu
            {
                sceneKey = SceneAnahtari(sourceScene),
                spawnId = returnSpawnId.Trim(),
                binaId = string.IsNullOrWhiteSpace(sourceBinaId) ? BinaGecisYoneticisi.DisDunyaId : sourceBinaId.Trim()
            },
            false,
            kameraSiniriUygula,
            kameraMin,
            kameraMax));
        gecisSuruyor = true;
        return true;
    }

    /// <summary>Aktif iç mekândan, son girilen lokasyondaki kayıtlı kapı noktasına döner.</summary>
    public bool TryReturnToPreviousLocation(
        string hedefBinaId = "",
        bool kameraSiniriUygula = false,
        Vector2 kameraMin = default,
        Vector2 kameraMax = default)
    {
        if (gecisSuruyor || donusYigini.Count == 0)
        {
            if (donusYigini.Count == 0)
                Debug.LogWarning("[BinaSahneGecisServisi] Dönüş konumu yok. Önce bir Scene kapısından giriş yapılmalı.");
            return false;
        }

        if (!GecisOrtamiHazirMi(out Scene coreScene, out Scene sourceScene, out PlayerController player))
            return false;

        DonusKonumu donus = donusYigini.Peek();
        if (string.IsNullOrWhiteSpace(donus.sceneKey) || string.IsNullOrWhiteSpace(donus.spawnId))
        {
            Debug.LogError("[BinaSahneGecisServisi] Kayıtlı dönüş Scene'i veya spawn ID'si boş.");
            return false;
        }

        StartCoroutine(GecisYukle(
            sourceScene,
            coreScene,
            player,
            donus.sceneKey,
            donus.spawnId,
            string.IsNullOrWhiteSpace(hedefBinaId) ? donus.binaId : hedefBinaId.Trim(),
            null,
            true,
            kameraSiniriUygula,
            kameraMin,
            kameraMax));
        gecisSuruyor = true;
        return true;
    }

    public void DonusKonumlariniTemizle()
    {
        donusYigini.Clear();
    }

    private IEnumerator GecisYukle(
        Scene sourceScene,
        Scene coreScene,
        PlayerController player,
        string targetKey,
        string targetSpawnId,
        string targetBinaId,
        DonusKonumu eklenecekDonus,
        bool donusYiginindanCikar,
        bool kameraSiniriUygula,
        Vector2 kameraMin,
        Vector2 kameraMax)
    {
        bool targetWasLoaded = false;
        Scene targetScene = YukluSceneBul(targetKey);
        targetWasLoaded = targetScene.IsValid() && targetScene.isLoaded;

        if (!targetWasLoaded)
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(targetKey, LoadSceneMode.Additive);
            if (load == null)
            {
                Debug.LogError("[BinaSahneGecisServisi] Scene yükleme isteği başlatılamadı: " + targetKey);
                gecisSuruyor = false;
                yield break;
            }

            yield return load;
            targetScene = YukluSceneBul(targetKey);
        }

        if (!targetScene.IsValid() || !targetScene.isLoaded)
        {
            Debug.LogError("[BinaSahneGecisServisi] Yüklenen Scene bulunamadı: " + targetKey);
            if (!targetWasLoaded) yield return SceneManager.UnloadSceneAsync(targetKey);
            gecisSuruyor = false;
            yield break;
        }

        SceneSpawnPoint spawn = SpawnNoktasiBul(targetScene, targetSpawnId);
        if (spawn == null)
        {
            Debug.LogError("[BinaSahneGecisServisi] '" + targetSpawnId + "' ID'li SceneSpawnPoint bulunamadı: " + targetScene.name);
            if (!targetWasLoaded) yield return SceneManager.UnloadSceneAsync(targetScene);
            SceneManager.SetActiveScene(sourceScene);
            gecisSuruyor = false;
            yield break;
        }

        if (!SceneManager.SetActiveScene(targetScene))
        {
            Debug.LogError("[BinaSahneGecisServisi] Hedef Scene aktif yapılamadı: " + targetScene.name);
            if (!targetWasLoaded) yield return SceneManager.UnloadSceneAsync(targetScene);
            SceneManager.SetActiveScene(sourceScene);
            gecisSuruyor = false;
            yield break;
        }

        player.Teleport(spawn.transform.position);
        KameraAyarla(targetScene, kameraSiniriUygula, kameraMin, kameraMax);

        if (donusYiginindanCikar && donusYigini.Count > 0)
            donusYigini.Pop();
        if (eklenecekDonus != null)
            donusYigini.Push(eklenecekDonus);

        if (BinaGecisYoneticisi.Instance != null)
            BinaGecisYoneticisi.Instance.SahneKonumunuGuncelle(targetBinaId, 0);

        if (sourceScene.IsValid() && sourceScene.isLoaded && sourceScene != targetScene && sourceScene != coreScene)
        {
            AsyncOperation unload = SceneManager.UnloadSceneAsync(sourceScene);
            if (unload != null) yield return unload;
        }

        gecisSuruyor = false;
    }

    private bool GecisOrtamiHazirMi(out Scene coreScene, out Scene sourceScene, out PlayerController player)
    {
        coreScene = SceneManager.GetSceneByName(PersistentCoreSceneName);
        sourceScene = SceneManager.GetActiveScene();
        player = PlayerController.Instance;

        if (!coreScene.IsValid() || !coreScene.isLoaded)
        {
            Debug.LogError("[BinaSahneGecisServisi] '" + PersistentCoreSceneName + "' adlı kalıcı oyun Scene'i yüklü değil. Scene geçişleri için GameManager, SaveSystem, oyuncu ve ortak sistemleri bu Scene'e taşıyın.");
            return false;
        }

        if (!sourceScene.IsValid() || !sourceScene.isLoaded || sourceScene.name == PersistentCoreSceneName)
        {
            Debug.LogError("[BinaSahneGecisServisi] Etkin Scene bir dış dünya veya bina lokasyonu olmalı; Core Scene'den doğrudan geçiş yapılmaz.");
            return false;
        }

        if (player == null || !CoreSceneVeyaKalici(player.gameObject, coreScene))
        {
            Debug.LogError("[BinaSahneGecisServisi] Oyuncu GameCore Scene'inde veya DontDestroyOnLoad altında bulunmalı.");
            return false;
        }

        if (CameraFollow.Instance != null && !CoreSceneVeyaKalici(CameraFollow.Instance.gameObject, coreScene))
        {
            Debug.LogError("[BinaSahneGecisServisi] CameraFollow lokasyon Scene'inde; GameCore Scene'ine taşınmalı.");
            return false;
        }

        if (GameManager.Instance != null && !CoreSceneVeyaKalici(GameManager.Instance.gameObject, coreScene))
        {
            Debug.LogError("[BinaSahneGecisServisi] GameManager lokasyon Scene'inde; GameCore Scene'ine taşınmalı.");
            return false;
        }

        if (SaveSystem.Instance != null && !CoreSceneVeyaKalici(SaveSystem.Instance.gameObject, coreScene))
        {
            Debug.LogError("[BinaSahneGecisServisi] SaveSystem lokasyon Scene'inde; GameCore Scene'ine taşınmalı.");
            return false;
        }

        if (BinaGecisYoneticisi.Instance != null && !CoreSceneVeyaKalici(BinaGecisYoneticisi.Instance.gameObject, coreScene))
        {
            Debug.LogError("[BinaSahneGecisServisi] BinaGecisYoneticisi lokasyon Scene'inde; GameCore Scene'ine taşınmalı.");
            return false;
        }

        return true;
    }

    private static bool CoreSceneVeyaKalici(GameObject go, Scene coreScene)
    {
        return go != null && (go.scene == coreScene || go.scene.name == "DontDestroyOnLoad");
    }

    private static bool SceneAnahtariniBul(string sceneName, string modId, out string sceneKey)
    {
        sceneKey = null;
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogError("[BinaSahneGecisServisi] Scene adı boş olamaz.");
            return false;
        }

        if (!string.IsNullOrWhiteSpace(modId))
        {
            if (ModSceneLoader.TryResolveScenePath(modId.Trim(), sceneName, out sceneKey))
                return true;
            Debug.LogError("[BinaSahneGecisServisi] Mod '" + modId + "' içinde '" + sceneName + "' adlı Scene bulunamadı.");
            return false;
        }

        Scene loaded = SceneManager.GetSceneByName(sceneName);
        if (loaded.IsValid() && loaded.isLoaded)
        {
            sceneKey = string.IsNullOrWhiteSpace(loaded.path) ? loaded.name : loaded.path;
            return true;
        }

        if (Application.CanStreamedLevelBeLoaded(sceneName))
        {
            sceneKey = sceneName;
            return true;
        }

        Debug.LogError("[BinaSahneGecisServisi] '" + sceneName + "' Build Settings'te bulunamadı. Scene'i Build Settings'e ekleyin.");
        return false;
    }

    private static Scene YukluSceneBul(string sceneKey)
    {
        Scene byPath = SceneManager.GetSceneByPath(sceneKey);
        if (byPath.IsValid() && byPath.isLoaded) return byPath;

        Scene byName = SceneManager.GetSceneByName(sceneKey);
        if (byName.IsValid() && byName.isLoaded) return byName;

        string name = Path.GetFileNameWithoutExtension(sceneKey);
        if (!string.IsNullOrWhiteSpace(name))
        {
            byName = SceneManager.GetSceneByName(name);
            if (byName.IsValid() && byName.isLoaded) return byName;
        }
        return default;
    }

    private static string SceneAnahtari(Scene scene)
    {
        return !string.IsNullOrWhiteSpace(scene.path) ? scene.path : scene.name;
    }

    private static SceneSpawnPoint SpawnNoktasiBul(Scene scene, string spawnId)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            SceneSpawnPoint[] points = roots[i].GetComponentsInChildren<SceneSpawnPoint>(true);
            for (int j = 0; j < points.Length; j++)
                if (points[j] != null && string.Equals(points[j].SpawnId, spawnId, System.StringComparison.OrdinalIgnoreCase))
                    return points[j];
        }
        return null;
    }

    private static void KameraAyarla(Scene scene, bool overrideBounds, Vector2 minBounds, Vector2 maxBounds)
    {
        if (CameraFollow.Instance == null) return;

        if (overrideBounds)
        {
            CameraFollow.Instance.SetBounds(minBounds, maxBounds, true);
            return;
        }

        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            SceneCameraBounds settings = roots[i].GetComponentInChildren<SceneCameraBounds>(true);
            if (settings == null) continue;
            if (settings.UseBounds)
                CameraFollow.Instance.SetBounds(settings.MinBounds, settings.MaxBounds, true);
            else
                CameraFollow.Instance.ClearBounds();
            return;
        }

        CameraFollow.Instance.ClearBounds();
    }
}
