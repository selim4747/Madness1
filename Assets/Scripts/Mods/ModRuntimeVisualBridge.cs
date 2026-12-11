// ModRuntimeVisualBridge.cs — Herhangi bir karakter/obje prefabina takilir; modda eslesen PNG veya animasyon varsa otomatik degistirir
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using UnityEngine.UI;

namespace Madness.Mods
{
    public sealed class ModRuntimeVisualBridge : MonoBehaviour
    {
        [Header("Mod Hedef Kimligi (Orn: player_sprite, boss_sprite, afor_fesli)")]
        [SerializeField] private string spriteTargetId = "";
        [Tooltip("Opsiyonel: Kare kare animasyon adi (Orn: player_walk, boss_attack).")]
        [SerializeField] private string animationName = "";

        private SpriteRenderer sr;
        private Image img;
        private ModSpriteAnimator anim;

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            img = GetComponent<Image>();
            anim = GetComponent<ModSpriteAnimator>();
        }

        private void OnEnable()
        {
            ApplyVisuals();
            if (ModRuntime.Instance != null)
                ModRuntime.Instance.OnModsChanged += ApplyVisuals;
        }

        private void OnDisable()
        {
            if (ModRuntime.Instance != null)
                ModRuntime.Instance.OnModsChanged -= ApplyVisuals;
        }

        public void ApplyVisuals()
        {
            // 1) Oncelik: Mod animasyonu varsa oynat
            if (!string.IsNullOrWhiteSpace(animationName) &&
                ModExpandedLoader.TryGetAnimation(animationName, out Sprite[] frames, out float fps))
            {
                if (anim == null) anim = gameObject.AddComponent<ModSpriteAnimator>();
                anim.Play(frames, fps);
                return;
            }

            // 2) Tekil PNG sprite override varsa uygula
            if (!string.IsNullOrWhiteSpace(spriteTargetId) &&
                ModContentOverride.TryGet<Sprite>(spriteTargetId, out Sprite customSprite) && customSprite != null)
            {
                if (anim != null) anim.StopAnimation();
                if (sr != null) sr.sprite = customSprite;
                if (img != null) img.sprite = customSprite;
            }
        }
    }
}
