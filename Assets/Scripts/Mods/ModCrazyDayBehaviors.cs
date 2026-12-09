// ModCrazyDayBehaviors.cs — IL2CPP uyumlu cilgin GUNDUZ mod mekanikleri
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace Madness.Mods
{
    public static class ModCrazyDayBehaviors
    {
        private static CrazyDayRunner runner;

        public static void UnloadAll()
        {
            if (runner != null)
            {
                UnityEngine.Object.Destroy(runner.gameObject);
                runner = null;
            }
        }

        private static CrazyDayRunner EnsureRunner()
        {
            if (runner != null) return runner;
            GameObject go = new GameObject("ModCrazyDayRunner");
            UnityEngine.Object.DontDestroyOnLoad(go);
            runner = go.AddComponent<CrazyDayRunner>();
            return runner;
        }

        public static bool TryRegister(string owner, string key, ModBehaviorEntry b)
        {
            switch (key)
            {
                case "caffeine_rush":        BindCaffeineRush(owner, b);       return true;
                case "giant_tiny_customers": BindGiantTinyCustomers(owner, b); return true;
                case "rainbow_customers":    BindRainbowCustomers(owner, b);   return true;
                case "crazy_market":         BindCrazyMarket(owner, b);        return true;
                case "heal_on_sale":         BindHealOnSale(owner, b);         return true;
                case "chatter_chaos":        BindChatterChaos(owner, b);       return true;
                default: return false;
            }
        }

        // 1) Kafein Krizi: Musteri hizi (multiplier: hiz carpani, orn. 2.5)
        private static void BindCaffeineRush(string owner, ModBehaviorEntry b)
        {
            float mult = Mathf.Clamp(b.multiplier > 0f ? b.multiplier : 2.5f, 0.3f, 5f);
            EnsureRunner().EnableCaffeine(mult);
        }

        // 2) Dev & Cuce Musteriler (multiplier: min olcek, secondaryMultiplier: max olcek)
        private static void BindGiantTinyCustomers(string owner, ModBehaviorEntry b)
        {
            float minS = Mathf.Clamp(b.multiplier > 0f ? b.multiplier : 0.5f, 0.25f, 1.5f);
            float maxS = Mathf.Clamp(b.secondaryMultiplier > 0f ? b.secondaryMultiplier : 2.2f, minS, 3.5f);
            EnsureRunner().EnableScaleChaos(minS, maxS);
        }

        // 3) Gokkusagi Musteriler (threshold: renk degisme araligi sn)
        private static void BindRainbowCustomers(string owner, ModBehaviorEntry b)
        {
            float interval = Mathf.Clamp(b.threshold > 0f ? b.threshold : 0.35f, 0.1f, 3f);
            EnsureRunner().EnableRainbow(interval);
        }

        // 4) Deli Fiyat Borsasi (multiplier: min carpan 0.2, secondaryMultiplier: max carpan 4.0)
        private static void BindCrazyMarket(string owner, ModBehaviorEntry b)
        {
            float minM = Mathf.Clamp(b.multiplier > 0f ? b.multiplier : 0.2f, 0.05f, 1f);
            float maxM = Mathf.Clamp(b.secondaryMultiplier > 1f ? b.secondaryMultiplier : 4f, minM, 10f);

            ModEventBus.Subscribe<SaleContext>(ctx =>
            {
                float r = Random.Range(minM, maxM);
                ctx.Price = Mathf.Max(1, Mathf.RoundToInt(ctx.Price * r));
                if (ctx.Customer != null)
                {
                    FloatingText.Renk renk = r >= 1.5f ? FloatingText.Renk.Altin :
                                             (r < 0.7f ? FloatingText.Renk.Hasar : FloatingText.Renk.Notr);
                    FloatingText.Spawn(ctx.Customer.transform.position + Vector3.up * 0.5f,
                        "Borsa x" + r.ToString("0.0") + "!", renk);
                }
            }, b.priority, owner);
        }

        // 5) Sifali Kasa: Satista can yenileme (chance: 0..1, amount: +can)
        private static void BindHealOnSale(string owner, ModBehaviorEntry b)
        {
            float chance = Mathf.Clamp01(b.chance <= 0f ? 0.5f : b.chance);
            int heal = Mathf.Max(1, b.amount);

            ModEventBus.Subscribe<SaleContext>(ctx =>
            {
                if (PlayerStats.Instance == null || PlayerStats.Instance.IsDead) return;
                if (Random.value > chance) return;

                PlayerStats.Instance.Heal(heal);
                FloatingText.Spawn(PlayerStats.Instance.transform.position, "+" + heal + " Can", FloatingText.Renk.Iyilesme);
            }, b.priority, owner);
        }

        // 6) Geveze Kutuphane (threshold: kac saniyede bir rastgele laf ciksin)
        private static void BindChatterChaos(string owner, ModBehaviorEntry b)
        {
            float interval = Mathf.Clamp(b.threshold > 0f ? b.threshold : 4f, 1f, 20f);
            EnsureRunner().EnableChatter(interval, b.label);
        }

        // ── Gunduz efekt kosucusu ──
        private sealed class CrazyDayRunner : MonoBehaviour
        {
            private static readonly string[] VarsayilanLaflar =
            {
                "Wi-Fi sifresi ne?",
                "Bu kitabın sonu kotu!",
                "Indirim yok mu abi?",
                "Klima acik mi?",
                "Yazarin amcasiyim ben!",
                "Geceleri ses geliyor mu?",
                "Kasa cok yavas!",
                "Bunu film yapsinlar!"
            };

            private bool caffeineEnabled;
            private float speedMult = 2.5f;

            private bool scaleEnabled;
            private float minScale = 0.5f;
            private float maxScale = 2.2f;

            private bool rainbowEnabled;
            private float rainbowInterval = 0.35f;
            private float rainbowTimer;
            private float hue;

            private bool chatterEnabled;
            private float chatterInterval = 4f;
            private float chatterTimer;
            private string customChatter;

            private float scanTimer;

            public void EnableCaffeine(float mult) { caffeineEnabled = true; speedMult = mult; }
            public void EnableScaleChaos(float min, float max) { scaleEnabled = true; minScale = min; maxScale = max; }
            public void EnableRainbow(float interval) { rainbowEnabled = true; rainbowInterval = interval; }
            public void EnableChatter(float interval, string custom)
            {
                chatterEnabled = true;
                chatterInterval = interval;
                customChatter = custom;
                chatterTimer = interval;
            }

            private void Update()
            {
                bool isDay = GameManager.Instance == null || GameManager.Instance.CurrentPhase == GamePhase.Day;
                if (!isDay) return;

                if (caffeineEnabled || scaleEnabled)
                {
                    scanTimer -= Time.deltaTime;
                    if (scanTimer <= 0f)
                    {
                        scanTimer = 1.2f;
                        CustomerController[] customers = FindObjectsByType<CustomerController>(FindObjectsSortMode.None);
                        for (int i = 0; i < customers.Length; i++)
                        {
                            if (caffeineEnabled)
                            {
                                NavMeshAgent agent = customers[i].GetComponent<NavMeshAgent>();
                                if (agent != null && agent.speed < 3.5f * speedMult)
                                    agent.speed = 3.5f * speedMult;
                            }
                            if (scaleEnabled)
                            {
                                float s = Random.Range(minScale, maxScale);
                                customers[i].transform.localScale = new Vector3(s * 2f, s * 2f, 1f);
                            }
                        }
                    }
                }

                if (rainbowEnabled)
                {
                    rainbowTimer -= Time.deltaTime;
                    if (rainbowTimer <= 0f)
                    {
                        rainbowTimer = rainbowInterval;
                        hue = (hue + 0.13f) % 1f;
                        Color c = Color.HSVToRGB(hue, 0.65f, 1f);
                        CustomerController[] customers = FindObjectsByType<CustomerController>(FindObjectsSortMode.None);
                        for (int i = 0; i < customers.Length; i++)
                        {
                            SpriteRenderer sr = customers[i].GetComponentInChildren<SpriteRenderer>();
                            if (sr != null) sr.color = c;
                        }
                    }
                }

                if (chatterEnabled)
                {
                    chatterTimer -= Time.deltaTime;
                    if (chatterTimer <= 0f)
                    {
                        chatterTimer = chatterInterval;
                        CustomerController[] customers = FindObjectsByType<CustomerController>(FindObjectsSortMode.None);
                        if (customers.Length > 0)
                        {
                            CustomerController c = customers[Random.Range(0, customers.Length)];
                            string msg = !string.IsNullOrEmpty(customChatter)
                                ? customChatter
                                : VarsayilanLaflar[Random.Range(0, VarsayilanLaflar.Length)];
                            FloatingText.Spawn(c.transform.position + Vector3.up * 0.7f, msg, FloatingText.Renk.Notr);
                        }
                    }
                }
            }
        }
    }
}