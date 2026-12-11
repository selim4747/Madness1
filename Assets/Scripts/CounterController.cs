// CounterController.cs — Kasa: bekleyen musteri kuyrugu, anlik satis, Baska Kitap Oner ve Afor kasa destegi
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using Madness.Mods;
using System;
using System.Collections.Generic;

public class CounterController : MonoBehaviour
{
    public static CounterController Instance { get; private set; }

    [Header("Kuyruk")]
    [SerializeField] private Transform[] queuePoints;
    [SerializeField] private float confirmRange = 1.8f;

    private readonly List<CustomerController> waiting = new List<CustomerController>();
    private readonly List<CustomerController> enRoute = new List<CustomerController>();

    public Vector3 GetApproachPoint(CustomerController customer)
    {
        if (!enRoute.Contains(customer) && !waiting.Contains(customer)) enRoute.Add(customer);

        if (queuePoints != null && queuePoints.Length > 0)
        {
            int index = waiting.Count + enRoute.IndexOf(customer);
            if (index < 0 || index >= queuePoints.Length) index = queuePoints.Length - 1;
            return queuePoints[index].position;
        }

        return transform.position;
    }

    public void CancelApproach(CustomerController customer)
    {
        enRoute.Remove(customer);
    }

    public int WaitingCount { get { return waiting.Count; } }

    public CustomerController SiradakiMusteri
    {
        get { return waiting.Count > 0 ? waiting[0] : null; }
    }
    public bool HasWaitingCustomer { get { return waiting.Count > 0; } }

    public event Action<CustomerController, bool> OnFinished;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public void RegisterWaitingCustomer(CustomerController customer)
    {
        enRoute.Remove(customer);
        if (waiting.Contains(customer)) return;

        waiting.Add(customer);
        customer.OnFinished += HandleCustomerFinished;
        customer.CounterArrivalTime = Time.time;

        RepositionQueue();
    }

    private void HandleCustomerFinished(CustomerController customer, bool served)
    {
        customer.OnFinished -= HandleCustomerFinished;
        waiting.Remove(customer);
        enRoute.Remove(customer);
        RepositionQueue();
    }

    private void RepositionQueue()
    {
        if (queuePoints == null || queuePoints.Length == 0) return;

        for (int i = 0; i < waiting.Count && i < queuePoints.Length; i++)
            waiting[i].MoveTo(queuePoints[i].position);
    }

    /// <summary>Afor Kademe 1+ tarafindan SendMessage ile cagrilir: kuyruktaki ilk musteriye otomatik hizmet verir.</summary>
    public bool ServeNextCustomer()
    {
        for (int i = 0; i < waiting.Count; i++)
        {
            CustomerController siradaki = waiting[i];
            if (siradaki != null)
                return ProcessCustomer(siradaki, allowAlternativeUI: false);
        }
        return false;
    }

    public bool TryConfirmNearest(Vector3 playerPosition)
    {
        CustomerController nearest = GetNearestInRange(playerPosition);
        if (nearest == null) return false;
        return ProcessCustomer(nearest, allowAlternativeUI: true);
    }

    private bool ProcessCustomer(CustomerController nearest, bool allowAlternativeUI)
    {
        BookData book = nearest.CarriedBook;

        if (book == null)
        {
            if (allowAlternativeUI && AlternatifOneriPanelUI.Instance != null)
            {
                AlternatifOneriPanelUI.Instance.Ac(nearest);
                return true;
            }

            string hitap = nearest.SecilenKimlik != null ? nearest.SecilenKimlik.musteriIsmi : "efendim";
            DevLog.Info("🗣️ Kasiyer: Kusura bakmayın " + hitap + ", aradığınız kitap şu an elimizde yok!");
            nearest.LeaveUnsatisfied(bahceDenensin: true);
            return true;
        }

        int price = book.GetFinalPrice();

        // Kisiye ozel kitaplarda (KaraKitapOzelData) pazarlik/odeme carpani uygulanmaz — tam fiyat oder.
        if (!(book is KaraKitapOzelData) && nearest.SecilenKimlik != null)
            price = Mathf.RoundToInt(price * Mathf.Max(0.1f, nearest.SecilenKimlik.odemeCarpani));

        SaleContext saleContext = new SaleContext { Customer = nearest, Book = book, Price = price };
        ModEventBus.Publish(saleContext);
        if (saleContext.Cancelled) { nearest.LeaveUnsatisfied(); return true; }
        price = Mathf.Max(0, saleContext.Price);
        saleContext.Served = true;

        if (EconomyManager.Instance != null) EconomyManager.Instance.AddGold(price);
        else DevLog.Warning("💸 EconomyManager sahnede yok, para havaya uçtu!");

        FloatingText.Spawn(nearest.transform.position, "+" + price, FloatingText.Renk.Altin);

        float waited = Time.time - nearest.CounterArrivalTime;
        if (SatisfactionTracker.Instance != null) SatisfactionTracker.Instance.RecordSale(waited);

        PlayerProgressStats.AddBookSold(book.rarity);

        string musteriIsmi = nearest.SecilenKimlik != null ? nearest.SecilenKimlik.musteriIsmi : "";

        // OZEL RAF sayaclari + V2 SAMIMIYET KOPRUSU (Joker +3, Ozel +5)
        if (book is KaraKitapJokerData)
        {
            PlayerProgressStats.AddJokerBookSold();
            if (SamimiyetVeBilgiYoneticisi.Instance != null && !string.IsNullOrEmpty(musteriIsmi))
            {
                SamimiyetVeBilgiYoneticisi.Instance.JokerKitapVerildi(musteriIsmi);
                if (ToastNotification.Instance != null)
                    ToastNotification.Instance.Show(musteriIsmi + " Joker kitabı çok sevdi! (+3 Samimiyet)", 2.5f);
            }
        }
        else if (book is KaraKitapOzelData ozelKitap)
        {
            PlayerProgressStats.AddUniqueBookSold();

            if (OzelKitapDiyaloglariYoneticisi.Instance != null && !string.IsNullOrEmpty(musteriIsmi))
                OzelKitapDiyaloglariYoneticisi.Instance.KitapSatildi(ozelKitap, musteriIsmi);

            if (SamimiyetVeBilgiYoneticisi.Instance != null && !string.IsNullOrEmpty(musteriIsmi))
            {
                SamimiyetVeBilgiYoneticisi.Instance.OzelKitapVerildi(musteriIsmi);
                if (ToastNotification.Instance != null)
                    ToastNotification.Instance.Show(musteriIsmi + " kendi özel kitabını buldu! (+5 Samimiyet)", 3f);
            }
        }

        if ((book is KaraKitapJokerData || book is KaraKitapOzelData) && SarhosKitapEfekti.Instance != null)
            SarhosKitapEfekti.Instance.SansliTetikle();

        if (nearest.Profile != null &&
            (nearest.Profile.preferredRarity == Rarity.Legendary || nearest.Profile.preferredRarity == Rarity.Mythic))
        {
            PlayerProgressStats.AddVIPCustomerServed();
        }

        if (AudioManager.Instance != null) AudioManager.Instance.PlaySell();
        else DevLog.Warning("🔊 AudioManager sahnede yok, ses çalınamadı!");

        nearest.CompleteSale();
        return true;
    }

    public bool IsAnyCustomerInRange(Vector3 playerPosition)
    {
        return GetNearestInRange(playerPosition) != null;
    }

    private CustomerController GetNearestInRange(Vector3 playerPosition)
    {
        CustomerController nearest = null;
        float best = confirmRange;

        for (int i = 0; i < waiting.Count; i++)
        {
            CustomerController c = waiting[i];
            if (c == null) continue;

            float d = Vector3.Distance(playerPosition, c.transform.position);
            if (d <= best)
            {
                best = d;
                nearest = c;
            }
        }
        return nearest;
    }
}
