using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Madness.Mods
{
    /// <summary>
    /// Modun içindeki sahneleri AssetBundle'dan yükler veya bina geçiş servisine
    /// bundle içindeki sahnenin yolunu verir. Bundle, sahne kullanıldığı sürece yükte kalır.
    /// </summary>
    public static class ModSceneLoader
    {
        public static bool LoadFromMod(string modId, string sceneName = null, bool additive = false)
        {
            AssetBundle bundle = ModAssetLoader.LoadBundle(modId);
            if (bundle == null)
            {
                Debug.LogError("[ModSceneLoader] Bundle yok: " + modId);
                return false;
            }

            string[] scenes = bundle.GetAllScenePaths();
            if (scenes == null || scenes.Length == 0)
            {
                Debug.LogError("[ModSceneLoader] Bundle içinde sahne yok: " + modId);
                return false;
            }

            string target = ResolveScenePath(scenes, sceneName);
            if (string.IsNullOrWhiteSpace(target))
            {
                Debug.LogError("[ModSceneLoader] Bundle içinde istenen Scene bulunamadı: " + modId + " / " + sceneName);
                return false;
            }

            var context = ModEventBus.Publish(new WorldLoadContext
            {
                WorldId = modId,
                SceneName = Path.GetFileNameWithoutExtension(target),
                Additive = additive
            });
            if (context.CancelLoad) return false;

            SceneManager.LoadScene(target, additive ? LoadSceneMode.Additive : LoadSceneMode.Single);
            Debug.Log("[ModSceneLoader] Sahne yüklendi: " + target);
            return true;
        }

        /// <summary>
        /// Mod AssetBundle içindeki istenen Scene'in asset path'ini döndürür.
        /// Bina geçiş servisi bunu Additive yükleyip çıkışta eski lokasyonu boşaltır.
        /// </summary>
        public static bool TryResolveScenePath(string modId, string sceneName, out string scenePath)
        {
            scenePath = null;
            if (string.IsNullOrWhiteSpace(modId)) return false;

            AssetBundle bundle = ModAssetLoader.LoadBundle(modId.Trim());
            if (bundle == null) return false;

            string[] scenes = bundle.GetAllScenePaths();
            if (scenes == null || scenes.Length == 0) return false;

            if (string.IsNullOrWhiteSpace(sceneName))
            {
                scenePath = scenes[0];
                return true;
            }

            string wanted = sceneName.Trim();
            for (int i = 0; i < scenes.Length; i++)
            {
                bool exactName = string.Equals(Path.GetFileNameWithoutExtension(scenes[i]), wanted, System.StringComparison.OrdinalIgnoreCase);
                bool exactPath = scenes[i].EndsWith(wanted + ".unity", System.StringComparison.OrdinalIgnoreCase);
                if (exactName || exactPath)
                {
                    scenePath = scenes[i];
                    return true;
                }
            }
            return false;
        }

        private static string ResolveScenePath(string[] scenes, string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName)) return scenes[0];

            for (int i = 0; i < scenes.Length; i++)
                if (string.Equals(Path.GetFileNameWithoutExtension(scenes[i]), sceneName.Trim(), System.StringComparison.OrdinalIgnoreCase) ||
                    scenes[i].EndsWith(sceneName.Trim() + ".unity", System.StringComparison.OrdinalIgnoreCase))
                    return scenes[i];

            return null;
        }

        public static string[] ListScenes(string modId)
        {
            return ModAssetLoader.GetScenePaths(modId);
        }
    }
}
