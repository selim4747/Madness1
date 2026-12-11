// ThiefController.cs — Hirsiz yapay zekasi (Afor Kademe 3 + Heykel yavaslatma + GunlukOlay odul)
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;

public class ThiefController : NavMeshMover
{
    private enum State { GoingToShelf, Fleeing, Caught, GoingToGate }

    [Header("Gorsel")]
    [SerializeField] private GameObject alertIcon;
    [SerializeField] private SpriteRenderer bodyRenderer;
    [SerializeField] private SpriteRenderer stolenBookIcon;

    [Header("Odul")]
    [SerializeField] private int catchReward = 100;

    [Header("Hiz")]
    [Tooltip("Kacarken normal (defaultSpeed) hizin kac kati hizla kosacagi. 1 = fark yok.")]
    [SerializeField] private float kacisHizCarpani = 1.6f;

    private State state;
    private ShelfController targetShelf;
    private Transform doorPoint;
    private Transform gecitNoktasi;
    private bool cikistaGecitGecildi;
    private bool hasStolen;

    private float HizYavaslatmaCarpaniAl()
    {
        float carpan = 1f;
        if (AforIseAlmaYoneticisi.Instance != null)
            carpan *= AforIseAlmaYoneticisi.Instance.HirsizHizCarpaniAl();
        if (HeykelYoneticisi.Instance != null)
            carpan *= HeykelYoneticisi.Instance.HirsizHizCarpaniAl();
        return Mathf.Clamp(carpan, 0.25f, 1.5f);
    }

    public void Initialize(Transform door, ShelfController shelf, Transform gate = null)
    {
        doorPoint = door;
        gecitNoktasi = gate;
        targetShelf = shelf;
        state = gecitNoktasi != null ? State.GoingToGate : State.GoingToShelf;
        hasStolen = false;

        if (alertIcon != null) alertIcon.SetActive(true);
        if (stolenBookIcon != null) stolenBookIcon.enabled = false;

        if (AudioManager.Instance != null) AudioManager.Instance.PlayAlarm();

        // Afor Kademe 3 (Hirsiz Gozcusu) uyarisi ve hiz yavaslatmasi
        if (AforIseAlmaYoneticisi.Instance != null)
            AforIseAlmaYoneticisi.Instance.HirsizUyarisiVer();

        SetSpeed(defaultSpeed * HizYavaslatmaCarpaniAl());

        if (agent != null && !agent.isOnNavMesh)
        {
            UnityEngine.AI.NavMeshHit hit;
            if (UnityEngine.AI.NavMesh.SamplePosition(transform.position, out hit, 5f, UnityEngine.AI.NavMesh.AllAreas))
                agent.Warp(hit.position);
            else
                DevLog.Warning($"[NAVMESH] {gameObject.name} NavMesh uzerinde degil — doorPoint'i kontrol et.");
        }

        if (gecitNoktasi != null) MoveThroughGate(gecitNoktasi.position);
        else MoveTo(targetShelf.ApproachPosition);
    }

    private void Update()
    {
        IsinlanmaSayaciniAzalt();

        if (state == State.Caught) return;

        if (GameManager.Instance.CurrentPhase != GamePhase.Day && state != State.Fleeing)
        {
            StartFleeing();
            return;
        }

        if (!HasArrived) return;

        if (state == State.GoingToGate)
        {
            state = State.GoingToShelf;
            RestoreNormalBraking();
            MoveTo(targetShelf != null ? targetShelf.ApproachPosition : transform.position);
        }
        else if (state == State.GoingToShelf)
        {
            StealAndFlee();
        }
        else if (state == State.Fleeing)
        {
            if (gecitNoktasi != null && !cikistaGecitGecildi)
            {
                cikistaGecitGecildi = true;
                RestoreNormalBraking();
                if (doorPoint != null && Vector3.Distance(transform.position, doorPoint.position) > 0.15f)
                {
                    MoveTo(doorPoint.position);
                    return;
                }
            }
            Escape();
        }
    }

    private void StealAndFlee()
    {
        if (targetShelf != null && targetShelf.TryTakeOne())
        {
            hasStolen = true;

            if (stolenBookIcon != null)
            {
                stolenBookIcon.enabled = true;
                stolenBookIcon.sprite = targetShelf.book.bookCover;
            }
        }

        StartFleeing();
    }

    private void StartFleeing()
    {
        if (state == State.Fleeing) return;
        state = State.Fleeing;
        cikistaGecitGecildi = false;
        SetSpeed(defaultSpeed * kacisHizCarpani * HizYavaslatmaCarpaniAl());
        if (gecitNoktasi != null) MoveThroughGate(gecitNoktasi.position);
        else if (doorPoint != null) MoveTo(doorPoint.position);
    }

    private void MoveThroughGate(Vector3 target)
    {
        if (agent != null) { agent.autoBraking = false; agent.stoppingDistance = 0f; }
        MoveTo(target);
    }

    private void RestoreNormalBraking()
    {
        if (agent != null) { agent.autoBraking = true; agent.stoppingDistance = stoppingDistance; }
    }

    private void Escape()
    {
        if (hasStolen && ToastNotification.Instance != null)
            ToastNotification.Instance.Show("Hırsız bir kitap çalıp kaçtı!", 3f);

        Destroy(gameObject);
    }

    public void GetCaught()
    {
        if (state == State.Caught) return;
        state = State.Caught;

        Stop();

        if (hasStolen && targetShelf != null)
        {
            targetShelf.ReturnOne();
            hasStolen = false;
        }

        int finalOdul = catchReward;
        if (GunlukOlayYoneticisi.Instance != null)
            finalOdul = Mathf.RoundToInt(finalOdul * GunlukOlayYoneticisi.Instance.HirsizOdulCarpaniAl());

        if (EconomyManager.Instance != null) EconomyManager.Instance.AddGold(finalOdul);
        if (SatisfactionTracker.Instance != null) SatisfactionTracker.Instance.RecordPositiveEvent();
        if (GunlukHedefYoneticisi.Instance != null) GunlukHedefYoneticisi.Instance.HirsizYakalandi();
        PlayerProgressStats.AddThiefCaught();

        if (ToastNotification.Instance != null) ToastNotification.Instance.Show("Hırsızı yakaladın! +" + finalOdul + " Para", 3f);
        Destroy(gameObject);
    }
}
