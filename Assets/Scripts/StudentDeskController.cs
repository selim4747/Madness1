// StudentDeskController.cs — Tek bir ogrenci masasinin gorev sistemi (instance-based)
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using Random = UnityEngine.Random;

public class StudentDeskController : MonoBehaviour
{
    [Header("Kimlik")]
    [Tooltip("Kayit ve UI listesinde bu masayi tanimlayan sabit numara (1, 2, 3...). Iki masaya ayni numarayi verme!")]
    [SerializeField] private int deskIndex = 1;

    [Header("Acilis")]
    [SerializeField] private int unlockCost = 400;
    [SerializeField] private GameObject deskVisual;
    [SerializeField] private GameObject lockedVisual;

    [Header("Talep")]
    [SerializeField] private int minBooks = 2;
    [SerializeField] private int maxBooks = 4;
    [SerializeField] private float requestTimeoutSeconds = 90f;
    [SerializeField] private int rewardPerBook = 150;

    [Header("Bildirim")]
    [SerializeField] private GameObject returnPendingIcon;

    public int DeskIndex { get { return deskIndex; } }
    public int UnlockCost { get { return unlockCost; } }
    public bool IsUnlocked { get; private set; }
    public bool HasActiveRequest { get; private set; }
    public List<ShelfController> RequestedShelves { get { return requested; } }

    public List<ShelfController> BeklenenRaflar
    {
        get
        {
            List<ShelfController> liste = new List<ShelfController>();
            for (int i = 0; i < requested.Count; i++)
                if (!delivered.Contains(requested[i])) liste.Add(requested[i]);
            return liste;
        }
    }

    public event Action OnRequestChanged;

    private readonly List<ShelfController> requested = new List<ShelfController>();
    private readonly List<ShelfController> delivered = new List<ShelfController>();
    private Coroutine timeoutRoutine;

    private void Start()
    {
        RefreshVisuals();
    }

    public bool TryUnlock()
    {
        if (IsUnlocked) return false;

        if (EconomyManager.Instance == null || !EconomyManager.Instance.TrySpendGold(unlockCost))
        {
            if (ToastNotification.Instance != null)
                ToastNotification.Instance.Show("Yeterli paran yok.", 2.5f);
            return false;
        }

        IsUnlocked = true;
        RefreshVisuals();
        if (AudioManager.Instance != null) AudioManager.Instance.PlayPurchase();
        if (ToastNotification.Instance != null)
            ToastNotification.Instance.Show(deskIndex + ". Öğrenci Masası açıldı!", 3f);
        return true;
    }

    public void ApplyUnlockState(bool unlocked)
    {
        IsUnlocked = unlocked;
        RefreshVisuals();
    }

    public void CreateRequest()
    {
        if (!IsUnlocked || HasActiveRequest) return;
        if (ShopManager.Instance == null || StudentDeskManager.Instance == null) return;

        List<ShelfController> stocked = new List<ShelfController>();
        List<ShelfController> all = ShopManager.Instance.UnlockedShelves;

        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].HasStock && !StudentDeskManager.Instance.IsShelfRequestedByAnyDesk(all[i]))
                stocked.Add(all[i]);
        }

        if (stocked.Count < minBooks) return;

        for (int i = 0; i < stocked.Count; i++)
        {
            int r = Random.Range(i, stocked.Count);
            ShelfController tmp = stocked[i];
            stocked[i] = stocked[r];
            stocked[r] = tmp;
        }

        int count = Mathf.Min(Random.Range(minBooks, maxBooks + 1), stocked.Count);

        requested.Clear();
        delivered.Clear();

        for (int i = 0; i < count; i++)
        {
            requested.Add(stocked[i]);
            stocked[i].SetGlow(true);
        }

        HasActiveRequest = true;
        if (OnRequestChanged != null) OnRequestChanged();

        if (ToastNotification.Instance != null)
            ToastNotification.Instance.Show(deskIndex + ". masadaki öğrenci " + count + " kitap istiyor!", 3f);

        if (timeoutRoutine != null) StopCoroutine(timeoutRoutine);
        timeoutRoutine = StartCoroutine(TimeoutCountdown());
    }

    public bool DeliverBook(BookData book, ShelfController fromShelf)
    {
        if (!HasActiveRequest) return false;
        if (book == null || fromShelf == null) return false;
        if (!requested.Contains(fromShelf)) return false;
        if (delivered.Contains(fromShelf)) return false;

        delivered.Add(fromShelf);
        fromShelf.SetGlow(false);

        if (OnRequestChanged != null) OnRequestChanged();

        if (delivered.Count >= requested.Count) CompleteRequest();
        return true;
    }

    private void CompleteRequest()
    {
        if (timeoutRoutine != null) { StopCoroutine(timeoutRoutine); timeoutRoutine = null; }

        int reward = rewardPerBook * delivered.Count;
        if (EconomyManager.Instance != null) EconomyManager.Instance.AddGold(reward);
        if (SatisfactionTracker.Instance != null) SatisfactionTracker.Instance.RecordPositiveEvent();
        PlayerProgressStats.AddStudentServed();

        if (ToastNotification.Instance != null)
            ToastNotification.Instance.Show(deskIndex + ". masadaki öğrenci memnun ayrıldı! +" + reward + " Para", 3f);

        OgrenciTesekkurBonusu.Uygula();

        if (returnPendingIcon != null) returnPendingIcon.SetActive(true);

        StartCoroutine(ReturnBooksAfterDelay());
    }

    private IEnumerator ReturnBooksAfterDelay()
    {
        yield return new WaitForSeconds(3f);

        for (int i = 0; i < delivered.Count; i++)
            if (delivered[i] != null) delivered[i].ReturnOne();

        ClearRequest();
        if (returnPendingIcon != null) returnPendingIcon.SetActive(false);
    }

    private IEnumerator TimeoutCountdown()
    {
        yield return new WaitForSeconds(requestTimeoutSeconds);

        if (ToastNotification.Instance != null)
            ToastNotification.Instance.Show(deskIndex + ". masadaki öğrenci bekleyemedi, eli boş döndü.", 3f);

        for (int i = 0; i < delivered.Count; i++)
            if (delivered[i] != null) delivered[i].ReturnOne();

        ClearRequest();
        timeoutRoutine = null;
    }

    private void ClearRequest()
    {
        for (int i = 0; i < requested.Count; i++)
            if (requested[i] != null) requested[i].SetGlow(false);

        requested.Clear();
        delivered.Clear();
        HasActiveRequest = false;

        if (OnRequestChanged != null) OnRequestChanged();
    }

    private void RefreshVisuals()
    {
        if (deskVisual != null) deskVisual.SetActive(IsUnlocked);
        if (lockedVisual != null) lockedVisual.SetActive(!IsUnlocked);
        if (returnPendingIcon != null) returnPendingIcon.SetActive(false);
    }
}
