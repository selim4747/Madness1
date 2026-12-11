// SistemKoprusuYoneticisi.cs — Mevcut sistemleri oyunu bozmadan ModEventBus uzerinden birbirine baglar
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using Madness.Mods;

public class SistemKoprusuYoneticisi : MonoBehaviour
{
    public static SistemKoprusuYoneticisi Instance { get; private set; }
    private const string BridgeOwner = "__core_system_bridge";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void OtomatikKur()
    {
        if (Instance != null) return;
        GameObject go = new GameObject("SistemKoprusuYoneticisi");
        DontDestroyOnLoad(go);
        go.AddComponent<SistemKoprusuYoneticisi>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        AboneOl();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            ModEventBus.UnsubscribeOwner(BridgeOwner);
            Instance = null;
        }
    }

    private void AboneOl()
    {
        ModEventBus.UnsubscribeOwner(BridgeOwner);
        ModEventBus.Subscribe<SaleContext>(HandleSatis, 100, BridgeOwner);
        ModEventBus.Subscribe<EnemySpawnContext>(HandleDusmanSpawn, 100, BridgeOwner);
        ModEventBus.Subscribe<EnemyKilledContext>(HandleDusmanOldu, 100, BridgeOwner);
    }

    private void HandleSatis(SaleContext ctx)
    {
        if (ctx == null || ctx.Cancelled || ctx.Book == null) return;

        // 1) Gunluk Olay fiyat carpani (Sehirde Trend 2x, Sinav Haftasi 1.35x)
        if (GunlukOlayYoneticisi.Instance != null)
        {
            float olayCarpani = GunlukOlayYoneticisi.Instance.FiyatCarpaniAl(ctx.Book.AktifTurId());
            if (Mathf.Abs(olayCarpani - 1f) > 0.001f)
                ctx.Price = Mathf.Max(1, Mathf.RoundToInt(ctx.Price * olayCarpani));
        }

        // 2) Heykel kaidesi satis fiyati pasif bonusu
        if (HeykelYoneticisi.Instance != null)
        {
            float heykelCarpani = HeykelYoneticisi.Instance.SatisFiyatCarpaniAl();
            if (heykelCarpani > 1.001f)
                ctx.Price = Mathf.Max(1, Mathf.RoundToInt(ctx.Price * heykelCarpani));
        }

        // 3) Musterinin aldigi kitabi kaydet (ayni kitabi tekrar almamasi icin)
        string musteriIsmi = (ctx.Customer != null && ctx.Customer.SecilenKimlik != null)
            ? ctx.Customer.SecilenKimlik.musteriIsmi
            : "";

        if (MusteriKitapGecmisiYoneticisi.Instance != null && !string.IsNullOrEmpty(musteriIsmi))
            MusteriKitapGecmisiYoneticisi.Instance.KitapAlindiKaydet(musteriIsmi, ctx.Book.bookId);

        // 4) KaraKitapOzelData satildiysa X gun gorunmeme sayacini baslat
        if (ctx.Book is KaraKitapOzelData ozel && KaraKitapBildirimYoneticisi.Instance != null && !string.IsNullOrEmpty(musteriIsmi))
            KaraKitapBildirimYoneticisi.Instance.SatisTamamlandi(ozel, musteriIsmi);

        // 5) Gunluk hedef sayacini ilerlet
        if (GunlukHedefYoneticisi.Instance != null)
            GunlukHedefYoneticisi.Instance.KitapSatildi();

        // 6) Heykel ekstra samimiyet bonusu varsa uygula
        if (HeykelYoneticisi.Instance != null && SamimiyetVeBilgiYoneticisi.Instance != null && !string.IsNullOrEmpty(musteriIsmi))
        {
            int ekstra = HeykelYoneticisi.Instance.SamimiyetEkstraAl();
            if (ekstra > 0) SamimiyetVeBilgiYoneticisi.Instance.SamimiyetDegistir(musteriIsmi, ekstra);
        }
    }

    private void HandleDusmanSpawn(EnemySpawnContext ctx)
    {
        if (ctx == null || ctx.Cancelled || ctx.CancelSpawn) return;

        // Ust Katlardan Sesler gunluk olayi: gece canavarlari daha guclu
        if (GunlukOlayYoneticisi.Instance != null)
        {
            float zorluk = GunlukOlayYoneticisi.Instance.GeceZorlukCarpaniAl();
            if (zorluk > 1.001f)
            {
                ctx.HealthMultiplier *= zorluk;
                ctx.DamageMultiplier *= Mathf.Lerp(1f, zorluk, 0.5f);
            }
        }
    }

    private void HandleDusmanOldu(EnemyKilledContext ctx)
    {
        if (ctx == null) return;

        // Ust Katlardan Sesler olayi aktifse her oldurulen canavar ekstra altin birakir
        if (GunlukOlayYoneticisi.Instance != null && EconomyManager.Instance != null)
        {
            float odulCarpani = GunlukOlayYoneticisi.Instance.GeceOdulCarpaniAl();
            if (odulCarpani > 1.001f)
            {
                int bonus = Mathf.RoundToInt((ctx.WasElite ? 20 : 8) * (odulCarpani - 1f));
                if (bonus > 0)
                {
                    EconomyManager.Instance.AddGold(bonus);
                    FloatingText.Spawn(ctx.Position, "+" + bonus, FloatingText.Renk.Altin);
                }
            }
        }
    }
}
