// CustomerController.cs — Musteri yapay zekasi (v3.1: ModExpandedLoader canli mod NPC havuzu + Kitap Takibi + Heykel Sabri)
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using UnityEngine.AI;
using Madness.Mods;
using System;
using System.Collections.Generic;

public class CustomerController : MonoBehaviour
{
    [Header("Müşterinin Türü (Data)")]
    [SerializeField] private CustomerData profile;
    public CustomerData Profile { get { return profile; } }

    [Header("Gorunum (opsiyonel — bos birakilirsa hicbir sey bozulmaz)")]
    [Tooltip("NPC'nin ana govde SpriteRenderer'i — yon donusu (flipX) icin.")]
    [SerializeField] private SpriteRenderer bodyRenderer;

    [Header("Cinsiyete Gore Govde (opsiyonel — ikisi de bos birakilirsa eski tek-govde davranisi aynen calisir)")]
    [Tooltip("Erkek karakterler secildiginde AKTIF edilecek govde objesi.")]
    [SerializeField] private GameObject erkekGorunumu;
    [Tooltip("Kadin karakterler secildiginde AKTIF edilecek govde objesi.")]
    [SerializeField] private GameObject kadinGorunumu;
    [Tooltip("Tisort/kiyafet katmani — SecilenKimlik'in kendi tisortSprite'i varsa buraya atanir.")]
    [SerializeField] private SpriteRenderer tisortRenderer;
    [Tooltip("Animator Controller HENUZ yoksa bos birak — kod otomatik atlar, hata vermez.")]
    [SerializeField] private Animator animator;

    public NPCKimligi SecilenKimlik { get; private set; }
    public bool DigerKisilikAktifMi { get; private set; }

    private void DigerKisiligiBelirle()
    {
        DigerKisilikAktifMi = SecilenKimlik != null && SecilenKimlik.cokluKisilikliMi &&
                               UnityEngine.Random.value < SecilenKimlik.digerKisilikIhtimali;
    }

    public BookData CarriedBook { get; set; }
    public float CounterArrivalTime { get; set; }
    public event Action<CustomerController, bool> OnFinished;

    private NavMeshAgent agent;
    private ShelfController targetShelf;
    private BookData targetOzelKitap;

    private enum State { Spawning, GoingToShelf, WaitingAtShelf, GoingToCounter, WaitingAtCounter, GoingToGarden, SittingInGarden, GoingToStudyDesk, StudyingAtDesk, Leaving, GoingToGate }
    private State state = State.Spawning;

    private Transform bahceMasasi;
    private Vector3 moddedInitialTarget;
    private bool hasModdedInitialTarget;

    private float bahceTimer = 0f;
    private float benimKalmaSurem = 25f;
    public bool BahcedeMi { get { return state == State.SittingInGarden; } }

    [Header("2. Duzey Ogrenci Ayarlari")]
    [Tooltip("Kitabini aldiktan sonra, calisma masasina gitmeyi (masa musaitse) deneme ihtimali.")]
    [Range(0f, 100f)]
    [SerializeField] private float calismayiDenemeSansi = 50f;
    private Transform calismaMasasi;
    private float calismaTimer = 0f;

    private Transform kapiNoktasi;
    private Transform gecitNoktasi;
    private bool cikistaGecitGecildi;

    private float waitTimer = 0f;
    public float maxWaitTime = 5f;

    private float patienceTimer = 0f;
    public float maxPatienceTime = 30f;
    public float PatienceNormalized => maxPatienceTime > 0f ? 1f - Mathf.Clamp01(patienceTimer / maxPatienceTime) : 1f;

    private float leavingTimer = 0f;
    private const float MAX_LEAVING_SECONDS = 60f;

    private float gardenGoingTimer = 0f;
    private const float MAX_GARDEN_GOING_SECONDS = 25f;
    private float PARTIAL_PATH_ISINLAMA_SANIYE => portalConfig != null ? portalConfig.partialPathIsinlamaSaniye : 5f;
    private float partialPathSuresi = 0f;

    private bool sohbetDuraklatildi;
    private bool sohbetBitti;
    private float sohbetDuraklamaSayaci;

    [SerializeField] private NavMeshPortalConfig portalConfig;

    private Vector3 sonHedef;
    private bool hedefVar = false;
    private int isinlanmaBeklemeKaresi = 0;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

        if (agent != null)
        {
            agent.updateRotation = false;
            agent.updateUpAxis = false;
        }

        if (bodyRenderer == null) bodyRenderer = GetComponent<SpriteRenderer>();
        if (bodyRenderer == null) bodyRenderer = GetComponentInChildren<SpriteRenderer>();

        if (profile != null)
        {
            int bugun = GameManager.Instance != null ? GameManager.Instance.CurrentDay : 1;

            List<NPCKimligi> bugunUygunlar = new List<NPCKimligi>();
            if (profile.karakterHavuzu != null)
            {
                for (int i = 0; i < profile.karakterHavuzu.Count; i++)
                {
                    NPCKimligi k = profile.karakterHavuzu[i];
                    if (k != null && k.BuGunGelebilirMi(bugun)) bugunUygunlar.Add(k);
                }
            }

            MusteriTipi buTip = MusteriTipi.Normal;
            if (profile.preferredRarity == Rarity.Rare) buTip = MusteriTipi.Zengin;
            else if (profile.preferredRarity == Rarity.Legendary || profile.preferredRarity == Rarity.Mythic) buTip = MusteriTipi.VIP;

            List<NPCKimligi> ekHavuz = HikayeKonuguYoneticisi.EkHavuzuAl(buTip);
            if (ekHavuz != null)
            {
                for (int i = 0; i < ekHavuz.Count; i++)
                {
                    NPCKimligi k = ekHavuz[i];
                    if (k != null && k.BuGunGelebilirMi(bugun)) bugunUygunlar.Add(k);
                }
            }

            // MOD NPC HAVUZU (MadModder .madnessmod paketlerinden gelen canli NPC'ler)
            bool ogrenciProfiliMi = CustomerSpawner.Instance != null && profile == CustomerSpawner.Instance.ogrenciCustomerData;
            string modTipFiltresi = ogrenciProfiliMi ? "Ogrenci" : buTip.ToString();
            List<NPCKimligi> modHavuz = ModExpandedLoader.GetModNpcKimlikleri(modTipFiltresi);
            for (int i = 0; i < modHavuz.Count; i++)
            {
                NPCKimligi k = modHavuz[i];
                if (k != null && k.BuGunGelebilirMi(bugun)) bugunUygunlar.Add(k);
            }

            if (bugunUygunlar.Count == 0 && profile.karakterHavuzu != null)
            {
                for (int i = 0; i < profile.karakterHavuzu.Count; i++)
                {
                    NPCKimligi k = profile.karakterHavuzu[i];
                    if (k != null && !k.ozelGunKarakteri) bugunUygunlar.Add(k);
                }
            }

            if (GeciciHikayeKonuguYoneticisi.Instance != null)
            {
                bugunUygunlar.RemoveAll(k => k != null && GeciciHikayeKonuguYoneticisi.Instance.SuAnKonukMu(k.musteriIsmi));
            }

            if (bugunUygunlar.Count == 0) return;

            SecilenKimlik = SadikMusteriYoneticisi.Instance != null
                            ? SadikMusteriYoneticisi.Instance.AgirlikliSec(bugunUygunlar)
                            : bugunUygunlar[UnityEngine.Random.Range(0, bugunUygunlar.Count)];

            DigerKisiligiBelirle();

            if (erkekGorunumu != null || kadinGorunumu != null)
            {
                bool kadinMi = SecilenKimlik.cinsiyet == Cinsiyet.Kadin;
                if (erkekGorunumu != null) erkekGorunumu.SetActive(!kadinMi);
                if (kadinGorunumu != null) kadinGorunumu.SetActive(kadinMi);

                GameObject aktifGorunum = kadinMi ? kadinGorunumu : erkekGorunumu;
                if (aktifGorunum != null)
                {
                    SpriteRenderer aktifRenderer = aktifGorunum.GetComponent<SpriteRenderer>();
                    if (aktifRenderer != null) bodyRenderer = aktifRenderer;
                }
            }

            if (SecilenKimlik.tisortSprite != null)
            {
                if (tisortRenderer != null) tisortRenderer.sprite = SecilenKimlik.tisortSprite;
                else if (bodyRenderer != null) bodyRenderer.sprite = SecilenKimlik.tisortSprite;
            }

            CustomerCatalogUI.MarkMet(SecilenKimlik.musteriIsmi);

            maxPatienceTime *= Mathf.Max(0.2f, SecilenKimlik.sabirCarpani);
            if (HeykelYoneticisi.Instance != null)
                maxPatienceTime *= HeykelYoneticisi.Instance.MusteriSabirCarpaniAl();
            maxWaitTime *= Mathf.Max(0.2f, SecilenKimlik.incelemeSuresiCarpani);
        }
    }

    public void Baslat(object param1 = null, object param2 = null, object param3 = null, object param4 = null, object param5 = null, object param6 = null)
    {
        kapiNoktasi = param1 as Transform;
        gecitNoktasi = param6 as Transform;

        if (gecitNoktasi != null)
        {
            state = State.GoingToGate;
            MoveThroughGate(gecitNoktasi.position);
        }
        else
        {
            RafAraVeyaKasayaGit();
        }
    }

    private void RafAraVeyaKasayaGit()
    {
        if (SecilenKimlik == null)
        {
            DevLog.Error("🚨 HATA: Müşterinin kimliği yok! Inspector'dan CustomerData içine Karakter eklemeyi unuttun!");
            LeaveUnsatisfied();
            return;
        }

        var registry = ShelfRegistry.EnsureExists();
        var tumRaflar = registry.GetActiveShelves();

        List<ShelfController> uygunRaflar;
        if (MusteriKitapGecmisiYoneticisi.Instance != null)
        {
            uygunRaflar = MusteriKitapGecmisiYoneticisi.Instance.MusteriIcinUygunRaflariFiltrele(SecilenKimlik, tumRaflar);
        }
        else
        {
            uygunRaflar = new List<ShelfController>();
            foreach (var raf in tumRaflar)
            {
                if (raf != null && raf.gameObject.activeInHierarchy && !raf.DevrilmisMi && raf.HasStock &&
                    SecilenKimlik.KitabiSeverMi(raf.raftakiKitap))
                {
                    uygunRaflar.Add(raf);
                }
            }
        }

        if (uygunRaflar.Count > 0)
        {
            targetShelf = uygunRaflar[UnityEngine.Random.Range(0, uygunRaflar.Count)];
            state = State.GoingToShelf;
            Vector3 hedefNokta = hasModdedInitialTarget
                ? moddedInitialTarget
                : (targetShelf.ApproachPosition != Vector3.zero ? targetShelf.ApproachPosition : targetShelf.transform.position);
            MoveTo(hedefNokta);
            DevLog.Info("🚶‍♂️ [BİLGİ] " + SecilenKimlik.musteriIsmi + " aradığı kitabı buldu, rafa gidiyor.");
        }
        else
        {
            BookData ozelKitap = OzelRafController.Instance != null
                                  ? OzelRafController.Instance.EnUygunKitabiBul(SecilenKimlik) : null;

            if (ozelKitap != null)
            {
                targetShelf = null;
                targetOzelKitap = ozelKitap;
                state = State.GoingToShelf;
                MoveTo(OzelRafController.Instance.ApproachPosition);
                DevLog.Info("✨ [ÖZEL RAF] " + SecilenKimlik.musteriIsmi + " özel rafta '" + ozelKitap.kitapAdi + "' buldu, oraya gidiyor.");
                return;
            }

            DevLog.Warning("👀 [DİKKAT] " + SecilenKimlik.musteriIsmi + " aradığı yeni kitabı bulamadı, kasaya gidiyor!");
            CarriedBook = null;
            GoToCounter();
        }
    }

    void Update()
    {
        if (Mathf.Abs(transform.position.z) > 0.01f)
        {
            transform.position = new Vector3(transform.position.x, transform.position.y, 0f);
        }

        if (agent == null || !agent.isActiveAndEnabled) return;

        if (sohbetDuraklatildi)
        {
            sohbetDuraklamaSayaci -= Time.deltaTime;
            if (sohbetBitti && sohbetDuraklamaSayaci <= 0f)
            {
                sohbetDuraklatildi = false;
                agent.isStopped = false;
                if (hedefVar) agent.SetDestination(sonHedef);
            }
            else
            {
                return;
            }
        }

        if (agent.pathPending) return;

        if (bodyRenderer != null && Mathf.Abs(agent.velocity.x) > 0.05f)
            bodyRenderer.flipX = agent.velocity.x < 0f;

        if (animator != null && animator.runtimeAnimatorController != null)
            animator.SetFloat("Speed", agent.velocity.sqrMagnitude);

        if (HedefeVardiMi())
        {
            if (state == State.GoingToGate)
            {
                state = State.Spawning;
                RestoreNormalBraking();
                RafAraVeyaKasayaGit();
            }
            else if (state == State.GoingToShelf)
            {
                state = State.WaitingAtShelf;
                waitTimer = 0f;
                DevLog.Info("📖 [EYLEM] " + SecilenKimlik.musteriIsmi + " kitabı inceliyor (5 Saniye)...");
            }
            else if (state == State.GoingToCounter)
            {
                state = State.WaitingAtCounter;
                patienceTimer = 0f;
                CounterArrivalTime = Time.time;

                DevLog.Info("⏱️ [SIRA] " + SecilenKimlik.musteriIsmi + " kasaya vardı. Masaya kayıt yapılıyor!");

                CounterController kasa = CounterController.Instance;
                if (kasa != null)
                {
                    kasa.RegisterWaitingCustomer(this);
                }
                else
                {
                    DevLog.Error("🚨 HATA: Sahnede CounterController bulunamadı! Kasa objeni kontrol et.");
                }
            }
            else if (state == State.GoingToGarden)
            {
                state = State.SittingInGarden;
                bahceTimer = 0f;
                benimKalmaSurem = BahceYoneticisi.Instance != null
                                   ? BahceYoneticisi.Instance.RastgeleKalmaSuresi() : 25f;
                DevLog.Info("🌳 [BAHÇE] " + SecilenKimlik.musteriIsmi + " masaya oturdu, sohbete açık (" + benimKalmaSurem.ToString("F0") + " sn kalacak).");
            }
            else if (state == State.GoingToStudyDesk)
            {
                state = State.StudyingAtDesk;
                calismaTimer = 0f;
                DevLog.Info("📚 [ÖĞRENCİ] " + SecilenKimlik.musteriIsmi + " masaya oturdu, çalışıyor.");
            }
            else if (state == State.Leaving)
            {
                if (gecitNoktasi != null && !cikistaGecitGecildi)
                {
                    cikistaGecitGecildi = true;
                    RestoreNormalBraking();
                    Vector3 bahceCikis = CikisNoktasi();
                    if (Vector3.Distance(transform.position, bahceCikis) > 0.15f)
                    {
                        MoveTo(bahceCikis);
                        return;
                    }
                }
                DevLog.Info("👋 [ÇIKIŞ] " + SecilenKimlik.musteriIsmi + " bahçe çıkış noktasına ulaştı.");
                OnFinished?.Invoke(this, false);
                Destroy(gameObject);
            }
        }

        if (state == State.WaitingAtShelf)
        {
            waitTimer += Time.deltaTime;
            if (waitTimer >= maxWaitTime)
            {
                HandleArrivedAtShelf();
            }
        }

        if (state == State.WaitingAtCounter)
        {
            patienceTimer += Time.deltaTime;
            if (patienceTimer >= maxPatienceTime)
            {
                DevLog.Warning("😡 [İSYAN] " + SecilenKimlik.musteriIsmi + " kasada ağaç oldu, dükkanı terk ediyor!");
                LeaveUnsatisfied();
            }
        }

        if (state == State.SittingInGarden)
        {
            bahceTimer += Time.deltaTime;
            if (bahceTimer >= benimKalmaSurem)
            {
                BahceyiTerkEt();
            }
        }

        if (state == State.StudyingAtDesk)
        {
            calismaTimer += Time.deltaTime;
            float beklemeSuresi = OgrenciCalismaMasalari.Instance != null
                                   ? OgrenciCalismaMasalari.Instance.MasaBeklemeSuresi : 20f;

            if (calismaTimer >= beklemeSuresi)
            {
                DevLog.Info("📚 [ÖĞRENCİ] " + SecilenKimlik.musteriIsmi + " çalışmayı bitirip kitabı rafa bırakıyor.");
                PlayerProgressStats.AddStudyDeskSession();

                if (targetShelf != null) targetShelf.ReturnOne();
                CarriedBook = null;

                if (OgrenciCalismaMasalari.Instance != null && calismaMasasi != null)
                    OgrenciCalismaMasalari.Instance.MasayiBirak(calismaMasasi);
                calismaMasasi = null;

                state = State.Leaving;
                leavingTimer = 0f;
                OnFinished?.Invoke(this, false);
                CikisaYuru();
            }
        }

        if (state == State.GoingToGarden)
        {
            gardenGoingTimer += Time.deltaTime;

            if (agent != null && agent.pathStatus == UnityEngine.AI.NavMeshPathStatus.PathPartial)
            {
                partialPathSuresi += Time.deltaTime;
                if (partialPathSuresi >= PARTIAL_PATH_ISINLAMA_SANIYE && bahceMasasi != null)
                {
                    string ad = SecilenKimlik != null ? SecilenKimlik.musteriIsmi : "Müşteri";
                    DevLog.Warning("⚡ [BAHÇE — KALICI PARTIAL] " + ad + " masaya giden yol NavMesh ile tam bağlı değil — doğrudan masaya ışınlanıyor.");
                    agent.Warp(bahceMasasi.position);
                    isinlanmaBeklemeKaresi = 3;
                    partialPathSuresi = 0f;
                }
            }
            else
            {
                partialPathSuresi = 0f;
            }

            if (gardenGoingTimer >= MAX_GARDEN_GOING_SECONDS)
            {
                string ad = SecilenKimlik != null ? SecilenKimlik.musteriIsmi : "Müşteri";
                string durum = agent != null ? agent.pathStatus.ToString() : "agent yok";
                DevLog.Warning("⚠️ [BAHÇE ZORLA TEMİZLEME] " + ad + " bahçe masasına ulaşamadı (pathStatus=" + durum + "), masa serbest bırakıldı.");

                if (BahceYoneticisi.Instance != null && bahceMasasi != null) BahceYoneticisi.Instance.MasayiBirak(bahceMasasi);
                bahceMasasi = null;

                state = State.Leaving;
                leavingTimer = 0f;
                OnFinished?.Invoke(this, false);
                CikisaYuru();
            }
        }

        if (state == State.Leaving)
        {
            leavingTimer += Time.deltaTime;
            if (leavingTimer >= MAX_LEAVING_SECONDS)
            {
                string ad = SecilenKimlik != null ? SecilenKimlik.musteriIsmi : "Müşteri";
                DevLog.Warning("⚠️ [ZORLA TEMİZLEME] " + ad + " kapıya ulaşamadı, " + MAX_LEAVING_SECONDS + " sn sonra zorla kaldırıldı.");
                Destroy(gameObject);
                return;
            }
        }
    }

    private bool HedefeVardiMi()
    {
        if (agent.pathPending) return false;

        if (isinlanmaBeklemeKaresi > 0)
        {
            isinlanmaBeklemeKaresi--;
            return false;
        }

        if (agent.pathStatus == UnityEngine.AI.NavMeshPathStatus.PathInvalid) return false;

        return agent.remainingDistance <= agent.stoppingDistance + 0.1f;
    }

    private void HandleArrivedAtShelf()
    {
        if (targetOzelKitap != null)
        {
            BookData alinan = OzelRafController.Instance != null
                               ? OzelRafController.Instance.TryTakeOne(targetOzelKitap) : null;

            CarriedBook = alinan;
            targetOzelKitap = null;

            if (alinan != null)
                DevLog.Info("✨ [ÖZEL RAF] " + SecilenKimlik.musteriIsmi + " '" + alinan.kitapAdi + "' kitabını eline aldı!");

            GoToCounter();
            return;
        }

        if (targetShelf != null)
        {
            bool ikinciDuzeyOgrenci = CustomerSpawner.Instance != null &&
                                       profile == CustomerSpawner.Instance.ogrenciCustomerData;

            if (ikinciDuzeyOgrenci && UnityEngine.Random.Range(0f, 100f) < calismayiDenemeSansi)
            {
                Transform masa = OgrenciCalismaMasalari.Instance != null
                                  ? OgrenciCalismaMasalari.Instance.MasaAyir() : null;

                if (masa != null)
                {
                    BookData kitap = targetShelf.TryTakeOne();
                    if (kitap != null)
                    {
                        CarriedBook = kitap;

                        int calismaUcreti = Mathf.RoundToInt(kitap.GetFinalPrice() * 0.2f);
                        if (EconomyManager.Instance != null) EconomyManager.Instance.AddGold(calismaUcreti);

                        calismaMasasi = masa;
                        state = State.GoingToStudyDesk;
                        MoveTo(masa.position);
                        DevLog.Info("📚 [ÖĞRENCİ] " + SecilenKimlik.musteriIsmi + " kitabı alıp çalışma masasına gidiyor (" + calismaUcreti + " Para).");
                        return;
                    }

                    OgrenciCalismaMasalari.Instance.MasayiBirak(masa);
                }
            }

            CarriedBook = targetShelf.raftakiKitap;
            DevLog.Info("🛒 [ALIŞVERİŞ] " + SecilenKimlik.musteriIsmi + " kitabı eline aldı!");
        }

        GoToCounter();
    }

    private bool BahceyeGitmeyiDene()
    {
        if (SecilenKimlik == null || !SecilenKimlik.sosyal || BahceYoneticisi.Instance == null) return false;
        if (!BahceYoneticisi.Instance.BahceyeOturulabilirMi()) return false;
        if (UnityEngine.Random.value >= BahceYoneticisi.Instance.BahceIhtimali) return false;

        Transform masa = BahceYoneticisi.Instance.MasaAyir(this);
        if (masa == null) return false;

        bahceMasasi = masa;
        bahceSohbetSayaci = 0;
        gardenGoingTimer = 0f;
        state = State.GoingToGarden;
        MoveTo(masa.position);
        DevLog.Info("🌳 [BAHÇE] " + SecilenKimlik.musteriIsmi + " rafı ziyaret ettikten sonra bahçe masasına oturmaya gidiyor.");
        return true;
    }

    private int bahceSohbetSayaci = 0;

    public void BahceSohbetiKaydet()
    {
        bahceSohbetSayaci++;
    }

    public void BahceyiTerkEt()
    {
        if (state != State.SittingInGarden && state != State.GoingToGarden) return;

        DevLog.Info("🌳 [BAHÇE] " + SecilenKimlik.musteriIsmi + " bahçeden kalkıp ayrılıyor.");
        PlayerProgressStats.AddGardenVisitServed();
        if (BahceYoneticisi.Instance != null && bahceMasasi != null) BahceYoneticisi.Instance.MasayiBirak(bahceMasasi);
        bahceMasasi = null;
        if (BahceSohbetYoneticisi.Instance != null) BahceSohbetYoneticisi.Instance.KonusmayiTemizle(this);

        state = State.Leaving;
        leavingTimer = 0f;
        OnFinished?.Invoke(this, false);
        CikisaYuru();
    }

    private Vector3 CikisNoktasi()
    {
        return kapiNoktasi != null ? kapiNoktasi.position : new Vector3(0, -15, 0);
    }

    private void CikisaYuru()
    {
        state = State.Leaving;
        leavingTimer = 0f;
        cikistaGecitGecildi = false;
        if (gecitNoktasi != null) MoveThroughGate(gecitNoktasi.position);
        else MoveTo(CikisNoktasi());
    }

    private void MoveThroughGate(Vector3 target)
    {
        if (agent != null)
        {
            agent.autoBraking = false;
            agent.stoppingDistance = 0f;
        }
        MoveTo(target);
    }

    private void RestoreNormalBraking()
    {
        if (agent != null)
        {
            agent.autoBraking = true;
            agent.stoppingDistance = 0.1f;
        }
    }

    public void MoveTo(Vector3 hedef)
    {
        if (agent == null || !agent.isActiveAndEnabled) return;

        if (!agent.isOnNavMesh)
        {
            UnityEngine.AI.NavMeshHit hit;
            if (UnityEngine.AI.NavMesh.SamplePosition(transform.position, out hit, 5f, UnityEngine.AI.NavMesh.AllAreas))
            {
                agent.Warp(hit.position);
            }
            else
            {
                DevLog.Warning("⚠️ [NAVMESH] " + gameObject.name + " NavMesh uzerinde degil, 5 birim icinde gecerli nokta da bulunamadi — hareket edemiyor.");
                return;
            }
        }

        agent.isStopped = false;
        agent.SetDestination(hedef);
        isinlanmaBeklemeKaresi = Mathf.Max(isinlanmaBeklemeKaresi, 3);
        sonHedef = hedef;
        hedefVar = true;
    }

    public void SohbetIcinDuraklat(float minimumSure = 2f)
    {
        if (agent == null || !agent.isActiveAndEnabled) return;

        sohbetDuraklatildi = true;
        sohbetBitti = false;
        sohbetDuraklamaSayaci = Mathf.Max(sohbetDuraklamaSayaci, minimumSure);
        agent.isStopped = true;
    }

    public void SohbetiBitir()
    {
        if (!sohbetDuraklatildi) return;
        sohbetBitti = true;
    }

    public void GoToCounter()
    {
        state = State.GoingToCounter;
        CounterController kasa = CounterController.Instance;
        if (kasa != null)
        {
            MoveTo(kasa.GetApproachPoint(this));
        }
        else
        {
            LeaveUnsatisfied();
        }
    }

    public void CompleteSale()
    {
        OnFinished?.Invoke(this, true);

        if (CarriedBook != null && SecilenKimlik != null)
            CustomerCatalogUI.RevealPreference(SecilenKimlik.musteriIsmi, CarriedBook.kitapTuru);

        if (BahceyeGitmeyiDene()) return;

        state = State.Leaving;
        leavingTimer = 0f;

        CikisaYuru();
        DevLog.Info("✅ [SATIŞ] " + SecilenKimlik.musteriIsmi + " ödemeyi yaptı ve mutlu ayrılıyor.");
    }

    public void LeaveUnsatisfied(bool bahceDenensin = false)
    {
        CounterController kasa = CounterController.Instance;
        if (kasa != null)
        {
            kasa.CancelApproach(this);
            OnFinished?.Invoke(this, false);
        }

        if (bahceDenensin && BahceyeGitmeyiDene()) return;

        state = State.Leaving;
        leavingTimer = 0f;

        if (BahceYoneticisi.Instance != null && bahceMasasi != null)
        {
            BahceYoneticisi.Instance.MasayiBirak(bahceMasasi);
            bahceMasasi = null;
            if (BahceSohbetYoneticisi.Instance != null) BahceSohbetYoneticisi.Instance.KonusmayiTemizle(this);
        }

        if (OgrenciCalismaMasalari.Instance != null && calismaMasasi != null)
        {
            OgrenciCalismaMasalari.Instance.MasayiBirak(calismaMasasi);
            calismaMasasi = null;
            if (targetShelf != null && CarriedBook != null) targetShelf.ReturnOne();
            CarriedBook = null;
        }

        CikisaYuru();
    }

    public void SetModdedTargetPosition(Vector3 position)
    {
        moddedInitialTarget = position;
        hasModdedInitialTarget = true;
    }

    // ==========================================
    // OTURUM KAYDI
    // ==========================================

    public CustomerSaveEntry DurumuKaydet(int prefabTipi)
    {
        CustomerSaveEntry e = new CustomerSaveEntry();
        e.prefabTipi = prefabTipi;
        e.x = transform.position.x;
        e.y = transform.position.y;
        e.durum = (int)state;
        e.kimlikIsmi = SecilenKimlik != null ? SecilenKimlik.musteriIsmi : "";
        e.tasinanKitapId = CarriedBook != null ? CarriedBook.bookId : "";
        e.bekleyisSayaci = waitTimer;
        e.sabirSayaci = patienceTimer;
        return e;
    }

    public void DurumuGeriYukle(CustomerSaveEntry e, CustomerData profilVerisi, Transform kapi)
    {
        kapiNoktasi = kapi;
        NPCKimligi bulunan = null;

        if (profilVerisi != null && profilVerisi.karakterHavuzu != null)
        {
            for (int i = 0; i < profilVerisi.karakterHavuzu.Count; i++)
            {
                if (profilVerisi.karakterHavuzu[i] != null &&
                    profilVerisi.karakterHavuzu[i].musteriIsmi == e.kimlikIsmi)
                {
                    bulunan = profilVerisi.karakterHavuzu[i];
                    break;
                }
            }
        }

        if (bulunan == null && !string.IsNullOrWhiteSpace(e.kimlikIsmi))
            bulunan = ModExpandedLoader.FindModNpcKimligi(e.kimlikIsmi);

        if (bulunan == null && SamimiyetVeBilgiYoneticisi.Instance != null && !string.IsNullOrWhiteSpace(e.kimlikIsmi))
            bulunan = SamimiyetVeBilgiYoneticisi.Instance.VeriAl(e.kimlikIsmi);

        if (bulunan != null)
        {
            SecilenKimlik = bulunan;
            DigerKisiligiBelirle();

            if (SecilenKimlik.tisortSprite != null)
            {
                if (tisortRenderer != null) tisortRenderer.sprite = SecilenKimlik.tisortSprite;
                else if (bodyRenderer != null) bodyRenderer.sprite = SecilenKimlik.tisortSprite;
            }
        }

        Vector3 kayitliKonum = new Vector3(e.x, e.y, 0f);
        if (agent != null && agent.isActiveAndEnabled)
        {
            UnityEngine.AI.NavMeshHit hit;
            if (UnityEngine.AI.NavMesh.SamplePosition(kayitliKonum, out hit, 3f, UnityEngine.AI.NavMesh.AllAreas))
                agent.Warp(hit.position);
            else
                agent.Warp(kayitliKonum);
        }
        else
        {
            transform.position = kayitliKonum;
        }

        state = (State)e.durum;
        waitTimer = e.bekleyisSayaci;
        patienceTimer = e.sabirSayaci;

        if (!string.IsNullOrEmpty(e.tasinanKitapId))
        {
            BookData[] tumKitaplar = Resources.LoadAll<BookData>("Books");
            for (int i = 0; i < tumKitaplar.Length; i++)
            {
                if (tumKitaplar[i] != null && tumKitaplar[i].bookId == e.tasinanKitapId)
                {
                    CarriedBook = tumKitaplar[i];
                    break;
                }
            }
        }

        DevamEt();
    }

    private void DevamEt()
    {
        switch (state)
        {
            case State.GoingToGate:
                if (gecitNoktasi != null) MoveTo(gecitNoktasi.position);
                else RafAraVeyaKasayaGit();
                break;
            case State.GoingToShelf:
            case State.WaitingAtShelf:
                RafAraVeyaKasayaGit();
                break;

            case State.GoingToCounter:
            case State.WaitingAtCounter:
                GoToCounter();
                break;

            case State.GoingToGarden:
            case State.SittingInGarden:
                if (BahceYoneticisi.Instance != null)
                {
                    Transform masa = BahceYoneticisi.Instance.MasaAyir(this);
                    if (masa != null) { bahceMasasi = masa; MoveTo(masa.position); }
                    else { state = State.Leaving; CikisaYuru(); }
                }
                break;

            case State.GoingToStudyDesk:
            case State.StudyingAtDesk:
                if (OgrenciCalismaMasalari.Instance != null)
                {
                    Transform masa = OgrenciCalismaMasalari.Instance.MasaAyir();
                    if (masa != null) { calismaMasasi = masa; MoveTo(masa.position); }
                    else GoToCounter();
                }
                else GoToCounter();
                break;

            case State.Leaving:
                if (gecitNoktasi != null && !cikistaGecitGecildi) MoveThroughGate(gecitNoktasi.position);
                else MoveTo(CikisNoktasi());
                break;

            default:
                RafAraVeyaKasayaGit();
                break;
        }
    }
}
