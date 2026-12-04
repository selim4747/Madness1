// DesktopInputController.cs — Windows/macOS algilama + WASD / E / X / C + mobil buton gizleme
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using UnityEngine.InputSystem;

public class DesktopInputController : MonoBehaviour
{
    public static DesktopInputController Instance { get; private set; }

    [Header("Platform")]
    [Tooltip("Unity Editor icinde PC modunu test etmek icin ac. Gercek Windows/Mac build'de zaten otomatik aktiftir.")]
    [SerializeField] private bool editorIcindePcModu = true;

    [Header("Ayarlar")]
    [SerializeField] private bool okTuslariDaCalissin = true;

    public static bool IsDesktopMode
    {
        get
        {
#if UNITY_STANDALONE
            return true;
#elif UNITY_EDITOR
            return Instance != null && Instance.editorIcindePcModu;
#else
            return false;
#endif
        }
    }

    private bool klavyeHareketAktif;
    private bool klavyeAtesAktif;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        if (IsDesktopMode)
            MobilButonlariGizle();
    }

    private void Update()
    {
        if (IsDesktopMode)
            MobilButonlariGizle();

        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (PauseMenuController.Instance != null && PauseMenuController.Instance.IsPaused)
        {
            KlavyeGirdileriniSifirla();
            return;
        }

        BilgisayariOku(kb);
        HareketiOku(kb);
        EtkilesimiOku(kb);
        AtesiOku(kb);
    }

    private void MobilButonlariGizle()
    {
        VirtualJoystick[] joysticks = FindObjectsByType<VirtualJoystick>(FindObjectsSortMode.None);
        for (int i = 0; i < joysticks.Length; i++)
            if (joysticks[i] != null && joysticks[i].gameObject.activeSelf)
                joysticks[i].gameObject.SetActive(false);

        InteractionButton[] etkButonlari = FindObjectsByType<InteractionButton>(FindObjectsSortMode.None);
        for (int i = 0; i < etkButonlari.Length; i++)
            if (etkButonlari[i] != null && etkButonlari[i].gameObject.activeSelf)
                etkButonlari[i].gameObject.SetActive(false);

        FireButton[] atesButonlari = FindObjectsByType<FireButton>(FindObjectsSortMode.None);
        for (int i = 0; i < atesButonlari.Length; i++)
            if (atesButonlari[i] != null && atesButonlari[i].gameObject.activeSelf)
                atesButonlari[i].gameObject.SetActive(false);

        if (KasaEtkilesim.Instance != null && KasaEtkilesim.Instance.pcButonu != null && KasaEtkilesim.Instance.pcButonu.activeSelf)
            KasaEtkilesim.Instance.pcButonu.SetActive(false);
    }

    private void BilgisayariOku(Keyboard kb)
    {
        if (!kb.cKey.wasPressedThisFrame) return;
        if (KasaEtkilesim.Instance == null) return;

        // PC ekrani zaten aciksa C ile kapat; kapaliysa sadece PC yakinindayken ac
        bool ekranAcik = KasaEtkilesim.Instance.pcAnaEkran != null && KasaEtkilesim.Instance.pcAnaEkran.activeSelf;
        if (ekranAcik || KasaEtkilesim.Instance.OyuncuYakinMi)
        {
            KasaEtkilesim.Instance.BilgisayariAcKapat();
        }
    }

    private void HareketiOku(Keyboard kb)
    {
        if (PlayerController.Instance == null) return;

        float x = 0f;
        float y = 0f;

        if (kb.aKey.isPressed || (okTuslariDaCalissin && kb.leftArrowKey.isPressed)) x -= 1f;
        if (kb.dKey.isPressed || (okTuslariDaCalissin && kb.rightArrowKey.isPressed)) x += 1f;
        if (kb.sKey.isPressed || (okTuslariDaCalissin && kb.downArrowKey.isPressed)) y -= 1f;
        if (kb.wKey.isPressed || (okTuslariDaCalissin && kb.upArrowKey.isPressed)) y += 1f;

        Vector2 yon = new Vector2(x, y);
        bool tusBasili = yon.sqrMagnitude > 0.001f;

        if (tusBasili)
        {
            klavyeHareketAktif = true;
            PlayerController.Instance.SetMoveInput(yon.normalized);
        }
        else if (klavyeHareketAktif)
        {
            klavyeHareketAktif = false;
            PlayerController.Instance.SetMoveInput(Vector2.zero);
        }
    }

    private void EtkilesimiOku(Keyboard kb)
    {
        if (!kb.eKey.wasPressedThisFrame) return;
        if (PlayerInteraction.Instance == null) return;

        bool diyalogAcik = DialogueBox.Instance != null && DialogueBox.Instance.IsOpen;
        bool gunduzVeyaTutorial = GameManager.Instance == null ||
                                  GameManager.Instance.CurrentPhase == GamePhase.Day ||
                                  GameManager.Instance.CurrentPhase == GamePhase.Tutorial;

        if (diyalogAcik || gunduzVeyaTutorial)
        {
            PlayerInteraction.Instance.Interact();
        }
    }

    private void AtesiOku(Keyboard kb)
    {
        if (PlayerCombat.Instance == null) return;

        if (kb.xKey.isPressed)
        {
            klavyeAtesAktif = true;
            PlayerCombat.Instance.SetFiringInput(true);
        }
        else if (klavyeAtesAktif)
        {
            klavyeAtesAktif = false;
            PlayerCombat.Instance.SetFiringInput(false);
        }
    }

    private void KlavyeGirdileriniSifirla()
    {
        if (klavyeHareketAktif && PlayerController.Instance != null)
        {
            klavyeHareketAktif = false;
            PlayerController.Instance.SetMoveInput(Vector2.zero);
        }

        if (klavyeAtesAktif && PlayerCombat.Instance != null)
        {
            klavyeAtesAktif = false;
            PlayerCombat.Instance.SetFiringInput(false);
        }
    }

    private void OnDisable()
    {
        KlavyeGirdileriniSifirla();
    }
}