// CutscenePlayer.cs — Video + zamanli altyazi oynaticisi (Disaridan MP4 + StreamingAssets + VideoClip destekli)
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using TMPro;
using System;
using System.Collections;
using System.IO;

public class CutscenePlayer : MonoBehaviour
{
    public static CutscenePlayer Instance { get; private set; }

    [Serializable]
    private class CutsceneCaptionFile
    {
        public CutsceneCaption[] captions;
    }

    [Header("Ekran")]
    [SerializeField] private GameObject root;
    [SerializeField] private VideoPlayer videoPlayer;
    [SerializeField] private AudioSource voiceOverSource;
    [SerializeField] private CanvasGroup fadeCanvasGroup;

    [Header("Altyazi — iki ayri metin (isim + konusma)")]
    [SerializeField] private TextMeshProUGUI captionSpeakerLabel;
    [SerializeField] private TextMeshProUGUI captionTextLabel;

    [Header("Atlama")]
    [SerializeField] private GameObject skipButtonRoot;
    [SerializeField] private Button skipButton;

    private bool skipRequested;
    private bool isPlaying;
    private bool videoHatasiOldu;
    private bool pcDurumuKaydedildi;
    private bool oncekiPcButonuAktif;
    private bool oncekiPcEkraniAktif;

    private string HariciCutsceneKlasoru => Path.Combine(Application.persistentDataPath, "Cutscenes");

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        if (root != null) root.SetActive(false);
        if (skipButton != null) skipButton.onClick.AddListener(RequestSkip);

        // Oyuncu/gelistirici kolay bulsun diye cihazda Cutscenes klasorunu bastan olustur
        try { Directory.CreateDirectory(HariciCutsceneKlasoru); } catch { }
    }

    public bool IsPlaying { get { return isPlaying; } }

    /// <summary>StoryManager cagirir. onComplete: video/atlama bitince (fade-out sonrasi) calisir.</summary>
    public void Play(StoryCutsceneData data, Action onComplete)
    {
        if (data == null || videoPlayer == null)
        {
            if (onComplete != null) onComplete();
            return;
        }

        string hariciVideoYolu = HariciVideoBul(data.eventId);
        if (string.IsNullOrEmpty(hariciVideoYolu) && data.videoClip == null)
        {
            // Video henuz eklenmemisse donma/hata olmadan geceye devam et
            if (onComplete != null) onComplete();
            return;
        }

        StartCoroutine(PlayRoutine(data, hariciVideoYolu, onComplete));
    }

    private string HariciVideoBul(string eventId)
    {
        if (string.IsNullOrWhiteSpace(eventId)) return null;
        string dosyaAdi = eventId.Trim() + ".mp4";

        // 1) Once cihazdaki Cutscenes klasoru (Android'de APK yeniden derlemeden eklenen videolar)
        string persistentYol = Path.Combine(HariciCutsceneKlasoru, dosyaAdi);
        if (File.Exists(persistentYol)) return persistentYol;

        // 2) Sonra StreamingAssets/Cutscenes (Windows build klasorune sonradan atilan videolar)
        string streamingYol = Path.Combine(Application.streamingAssetsPath, "Cutscenes", dosyaAdi);
        if (File.Exists(streamingYol)) return streamingYol;

        return null;
    }

    private CutsceneCaption[] AltyazilariCoz(StoryCutsceneData data)
    {
        if (!string.IsNullOrWhiteSpace(data.eventId))
        {
            string jsonAdi = data.eventId.Trim() + ".json";
            string[] adaylar =
            {
                Path.Combine(HariciCutsceneKlasoru, jsonAdi),
                Path.Combine(Application.streamingAssetsPath, "Cutscenes", jsonAdi)
            };

            for (int i = 0; i < adaylar.Length; i++)
            {
                if (!File.Exists(adaylar[i])) continue;
                try
                {
                    CutsceneCaptionFile dosya = JsonUtility.FromJson<CutsceneCaptionFile>(File.ReadAllText(adaylar[i]));
                    if (dosya != null && dosya.captions != null) return dosya.captions;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[CutscenePlayer] Altyazi JSON okunamadi: " + ex.Message);
                }
            }
        }

        return data.captions;
    }

    private void OnVideoError(VideoPlayer source, string message)
    {
        Debug.LogWarning("[CutscenePlayer] Video hatasi: " + message);
        videoHatasiOldu = true;
    }

    private IEnumerator PlayRoutine(StoryCutsceneData data, string hariciVideoYolu, Action onComplete)
    {
        isPlaying = true;
        skipRequested = false;
        videoHatasiOldu = false;

        // Cutscene sirasinda Atla disinda oyun ici PC arayuzu gorunmemeli.
        // Onceki durum kaydedilir; cutscene bitince oyuncunun arayuz durumu bozulmadan geri yuklenir.
        PcArayuzunuCutsceneIcinGizle();

        // ── Oyunu dondur: "hersey duracak" ──
        float previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;

        if (root != null) root.SetActive(true);
        if (skipButtonRoot != null) skipButtonRoot.SetActive(data.canSkip);
        if (captionSpeakerLabel != null) captionSpeakerLabel.text = "";
        if (captionTextLabel != null) captionTextLabel.text = "";

        // ── Fade-in ──
        yield return FadeCanvas(0f, 1f, data.fadeInSeconds);

        // ── Video kaynagini ayarla ──
        videoPlayer.errorReceived += OnVideoError;
        videoPlayer.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;

        if (!string.IsNullOrEmpty(hariciVideoYolu))
        {
            videoPlayer.source = VideoSource.Url;
            videoPlayer.clip = null;
            videoPlayer.url = new Uri(hariciVideoYolu).AbsoluteUri;
        }
        else
        {
            videoPlayer.source = VideoSource.VideoClip;
            videoPlayer.url = "";
            videoPlayer.clip = data.videoClip;
        }

        videoPlayer.Prepare();
        float hazirlikBekleme = 0f;
        while (!videoPlayer.isPrepared && !skipRequested && !videoHatasiOldu && hazirlikBekleme < 5f)
        {
            hazirlikBekleme += Time.unscaledDeltaTime;
            yield return null;
        }

        if (!skipRequested && !videoHatasiOldu && videoPlayer.isPrepared)
        {
            CutsceneCaption[] altyazilar = AltyazilariCoz(data);

            videoPlayer.Play();

            if (voiceOverSource != null && data.narratorVoiceOver != null)
            {
                voiceOverSource.clip = data.narratorVoiceOver;
                voiceOverSource.Play();
            }

            // Android'de Play() sonrasi isPlaying'in true olmasi 1-2 kare surebilir.
            float baslamaBekleme = 0f;
            while (!videoPlayer.isPlaying && !skipRequested && !videoHatasiOldu && baslamaBekleme < 1.5f)
            {
                baslamaBekleme += Time.unscaledDeltaTime;
                yield return null;
            }

            // ── Video oynarken altyazilari zamanina gore goster ──
            int nextCaptionIndex = 0;

            while (videoPlayer.isPlaying && !skipRequested && !videoHatasiOldu)
            {
                double t = videoPlayer.time;

                while (altyazilar != null && nextCaptionIndex < altyazilar.Length &&
                       t >= altyazilar[nextCaptionIndex].showAtSeconds)
                {
                    CutsceneCaption cap = altyazilar[nextCaptionIndex];
                    if (captionSpeakerLabel != null) captionSpeakerLabel.text = cap.speakerName;
                    if (captionTextLabel != null) captionTextLabel.text = cap.text;
                    nextCaptionIndex++;
                }

                yield return null;
            }
        }

        videoPlayer.errorReceived -= OnVideoError;
        videoPlayer.Stop();
        if (voiceOverSource != null) voiceOverSource.Stop();

        // ── Fade-out ──
        yield return FadeCanvas(1f, 0f, data.fadeOutSeconds);

        if (root != null) root.SetActive(false);
        if (captionSpeakerLabel != null) captionSpeakerLabel.text = "";
        if (captionTextLabel != null) captionTextLabel.text = "";

        // ── Oyunu geri baslat ──
        Time.timeScale = previousTimeScale;
        isPlaying = false;
        PcArayuzunuGeriYukle();

        if (onComplete != null) onComplete();
    }

    private void PcArayuzunuCutsceneIcinGizle()
    {
        if (KasaEtkilesim.Instance == null) return;

        GameObject pcButonu = KasaEtkilesim.Instance.pcButonu;
        GameObject pcEkrani = KasaEtkilesim.Instance.pcAnaEkran;

        oncekiPcButonuAktif = pcButonu != null && pcButonu.activeSelf;
        oncekiPcEkraniAktif = pcEkrani != null && pcEkrani.activeSelf;
        pcDurumuKaydedildi = pcButonu != null || pcEkrani != null;

        if (pcButonu != null) pcButonu.SetActive(false);
        if (oncekiPcEkraniAktif) KasaEtkilesim.Instance.KapatButonu();
    }

    private void PcArayuzunuGeriYukle()
    {
        if (!pcDurumuKaydedildi || KasaEtkilesim.Instance == null) return;

        if (KasaEtkilesim.Instance.pcAnaEkran != null)
            KasaEtkilesim.Instance.pcAnaEkran.SetActive(oncekiPcEkraniAktif);
        if (KasaEtkilesim.Instance.pcButonu != null)
            KasaEtkilesim.Instance.pcButonu.SetActive(oncekiPcButonuAktif);
        if (oncekiPcEkraniAktif && PlayerController.Instance != null)
            PlayerController.Instance.SetMovementLocked(true);

        pcDurumuKaydedildi = false;
    }

    private void RequestSkip()
    {
        skipRequested = true;
    }

    private IEnumerator FadeCanvas(float from, float to, float duration)
    {
        if (fadeCanvasGroup == null || duration <= 0f)
        {
            if (fadeCanvasGroup != null) fadeCanvasGroup.alpha = to;
            yield break;
        }

        float t = 0f;
        fadeCanvasGroup.alpha = from;

        while (t < duration)
        {
            t += Time.unscaledDeltaTime; // Time.timeScale = 0 iken de calismali
            fadeCanvasGroup.alpha = Mathf.Lerp(from, to, t / duration);
            yield return null;
        }

        fadeCanvasGroup.alpha = to;
    }
}
