// ModSpriteAnimator.cs — Modlardan gelen kare kare PNG animasyonlarini SpriteRenderer veya UI Image uzerinde oynatir
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using UnityEngine.UI;

namespace Madness.Mods
{
    public sealed class ModSpriteAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer targetRenderer;
        [SerializeField] private Image targetImage;

        private Sprite[] frames;
        private float fps = 8f;
        private float timer;
        private int index;

        private void Awake()
        {
            if (targetRenderer == null) targetRenderer = GetComponent<SpriteRenderer>();
            if (targetImage == null) targetImage = GetComponent<Image>();
        }

        public void Play(Sprite[] newFrames, float newFps)
        {
            frames = newFrames;
            fps = Mathf.Max(1f, newFps);
            index = 0;
            timer = 0f;
            if (frames != null && frames.Length > 0) ApplyFrame(frames[0]);
        }

        public void StopAnimation()
        {
            frames = null;
        }

        private void Update()
        {
            if (frames == null || frames.Length <= 1) return;
            timer += Time.deltaTime;
            float step = 1f / fps;
            if (timer >= step)
            {
                timer -= step;
                index = (index + 1) % frames.Length;
                ApplyFrame(frames[index]);
            }
        }

        private void ApplyFrame(Sprite sp)
        {
            if (targetRenderer != null) targetRenderer.sprite = sp;
            if (targetImage != null) targetImage.sprite = sp;
        }
    }
}
