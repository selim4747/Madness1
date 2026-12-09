// ModCrazyBehaviors.cs — IL2CPP uyumlu cilgin mod mekanikleri (behaviors.json ile aktif edilir)
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Madness.Mods
{
    public static class ModCrazyBehaviors
    {
        private static CrazyRunner runner;

        public static void UnloadAll()
        {
            Time.timeScale = 1f;
            if (runner != null)
            {
                UnityEngine.Object.Destroy(runner.gameObject);
                ModCrazyDayBehaviors.UnloadAll();
                runner = null;
            }
        }

        private static CrazyRunner EnsureRunner()
        {
            if (runner != null) return runner;
            GameObject go = new GameObject("ModCrazyRunner");
            UnityEngine.Object.DontDestroyOnLoad(go);
            runner = go.AddComponent<CrazyRunner>();
            return runner;
        }

        public static bool TryRegister(string owner, string key, ModBehaviorEntry b)
        {
            switch (key)
            {
                case "explosive_kills":  BindExplosiveKills(owner, b);  return true;
                case "kill_slowmo":      BindKillSlowMo(owner, b);      return true;
                case "glass_cannon":     BindGlassCannon(owner, b);     return true;
                case "thorns_aura":      BindThornsAura(owner, b);      return true;
                case "roulette_sales":   BindRouletteSales(owner, b);   return true;
                case "disco_night":      BindDiscoNight(owner, b);      return true;
                case "turbo_phase":      BindTurboPhase(owner, b);      return true;
                case "giant_tiny_chaos": BindGiantTinyChaos(owner, b);  return true;
                default: return ModCrazyDayBehaviors.TryRegister(owner, key, b);
            }
        }

        // 1) Patlayan canavarlar (threshold: yaricap, amount: patlama hasari, chance: 0..1)
        private static void BindExplosiveKills(string owner, ModBehaviorEntry b)
        {
            float radius = b.threshold > 0f ? b.threshold : 2.5f;
            float dmg = b.amount > 0 ? b.amount : 4f;
            float chance = Mathf.Clamp01(b.chance <= 0f ? 1f : b.chance);
            bool patliyor = false; // Sonsuz zincir korumasi

            ModEventBus.Subscribe<EnemyKilledContext>(ctx =>
            {
                if (patliyor || Random.value > chance) return;
                patliyor = true;
                try
                {
                    FloatingText.Spawn(ctx.Position, "BOOM!", FloatingText.Renk.Hasar);
                    Collider2D[] hits = Physics2D.OverlapCircleAll(ctx.Position, radius);
                    for (int i = 0; i < hits.Length; i++)
                    {
                        if (hits[i] == null) continue;
                        EnemyController ec = hits[i].GetComponent<EnemyController>();
                        if (ec != null && ec.IsAlive) ec.TakeDamage(dmg);

                        BossController boss = hits[i].GetComponent<BossController>();
                        if (boss != null && boss.IsBossActive) boss.TakeDamage(dmg);
                    }
                }
                finally { patliyor = false; }
            }, b.priority, owner);
        }

        // 2) Matrix agir cekim (chance: 0..1, multiplier: zaman hizi 0.35, threshold: sure sn)
        private static void BindKillSlowMo(string owner, ModBehaviorEntry b)
        {
            float chance = Mathf.Clamp01(b.chance <= 0f ? 0.35f : b.chance);
            float scale = Mathf.Clamp(b.multiplier > 0f ? b.multiplier : 0.35f, 0.1f, 0.9f);
            float duration = Mathf.Clamp(b.threshold > 0f ? b.threshold : 0.25f, 0.05f, 1.5f);

            ModEventBus.Subscribe<EnemyKilledContext>(ctx =>
            {
                if (Random.value > chance) return;
                EnsureRunner().TriggerSlowMo(scale, duration);
            }, b.priority, owner);
        }

        // 3) Cam Top (multiplier: oyuncu hasar carpani, secondaryMultiplier: alinan hasar carpani)
        private static void BindGlassCannon(string owner, ModBehaviorEntry b)
        {
            float dealMult = b.multiplier > 0f ? b.multiplier : 4f;
            float takeMult = b.secondaryMultiplier > 0f ? b.secondaryMultiplier : 4f;

            ModEventBus.Subscribe<DamageContext>(ctx =>
            {
                if (ctx.Target is PlayerStats)
                    ctx.Amount *= takeMult;
                else if (ctx.Target is EnemyController || ctx.Target is BossController)
                    ctx.Amount *= dealMult;
            }, b.priority, owner);
        }

        // 4) Diken Zirhi (threshold: yaricap, amount: geri donen hasar)
        private static void BindThornsAura(string owner, ModBehaviorEntry b)
        {
            float radius = b.threshold > 0f ? b.threshold : 3f;
            float dmg = b.amount > 0 ? b.amount : 5f;

            ModEventBus.Subscribe<DamageContext>(ctx =>
            {
                if (!(ctx.Target is PlayerStats) || PlayerStats.Instance == null) return;
                Vector3 pos = PlayerStats.Instance.transform.position;
                FloatingText.Spawn(pos + Vector3.up * 0.4f, "DIKEN!", FloatingText.Renk.Altin);

                Collider2D[] hits = Physics2D.OverlapCircleAll(pos, radius);
                for (int i = 0; i < hits.Length; i++)
                {
                    if (hits[i] == null) continue;
                    EnemyController ec = hits[i].GetComponent<EnemyController>();
                    if (ec != null && ec.IsAlive) ec.TakeDamage(dmg);

                    BossController boss = hits[i].GetComponent<BossController>();
                    if (boss != null && boss.IsBossActive) boss.TakeDamage(dmg);
                }
            }, b.priority, owner);
        }

        // 5) Kumarbaz Kasa (chance: jackpot sansi, multiplier: jackpot carpani, secondaryAmount: kayip fiyati)
        private static void BindRouletteSales(string owner, ModBehaviorEntry b)
        {
            float chance = Mathf.Clamp01(b.chance <= 0f ? 0.5f : b.chance);
            float winMult = b.multiplier > 1f ? b.multiplier : 3f;
            int losePrice = Mathf.Max(1, b.secondaryAmount);

            ModEventBus.Subscribe<SaleContext>(ctx =>
            {
                bool won = Random.value <= chance;
                ctx.Price = won ? Mathf.RoundToInt(ctx.Price * winMult) : losePrice;

                if (ctx.Customer != null)
                {
                    FloatingText.Spawn(
                        ctx.Customer.transform.position + Vector3.up * 0.5f,
                        won ? "JACKPOT! +" + ctx.Price : "Bozuk yok: " + losePrice,
                        won ? FloatingText.Renk.Altin : FloatingText.Renk.Hasar);
                }
            }, b.priority, owner);
        }

        // 6) Disko Gece (threshold: renk degisme hizi sn)
        private static void BindDiscoNight(string owner, ModBehaviorEntry b)
        {
            float interval = Mathf.Clamp(b.threshold > 0f ? b.threshold : 0.25f, 0.08f, 2f);
            EnsureRunner().EnableDisco(interval);
        }

        // 7) Turbo Faz (multiplier: zaman hizi, label: "night" veya "day" veya "all")
        private static void BindTurboPhase(string owner, ModBehaviorEntry b)
        {
            float speed = Mathf.Clamp(b.multiplier > 0f ? b.multiplier : 1.4f, 0.4f, 2.5f);
            string target = string.IsNullOrWhiteSpace(b.label) ? "night" : b.label.Trim().ToLowerInvariant();

            ModEventBus.Subscribe<PhaseChangedContext>(ctx =>
            {
                bool active = target == "all" ||
                              (target == "night" && ctx.NextPhase == GamePhase.Night) ||
                              (target == "day" && ctx.NextPhase == GamePhase.Day);
                EnsureRunner().SetBaseTimeScale(active ? speed : 1f);
            }, b.priority, owner);
        }

        // 8) Dev & Cuce Kaosu (multiplier: min olcek, secondaryMultiplier: max olcek)
        private static void BindGiantTinyChaos(string owner, ModBehaviorEntry b)
        {
            float minScale = Mathf.Clamp(b.multiplier > 0f ? b.multiplier : 0.5f, 0.25f, 1.5f);
            float maxScale = Mathf.Clamp(b.secondaryMultiplier > 0f ? b.secondaryMultiplier : 2.2f, minScale, 4f);
            EnsureRunner().EnableScaleChaos(minScale, maxScale);
        }

        // ── Arka plan efekt kosucusu ──
        private sealed class CrazyRunner : MonoBehaviour
        {
            private float baseTimeScale = 1f;
            private Coroutine slowMoRoutine;

            private bool discoEnabled;
            private float discoInterval = 0.25f;
            private float discoTimer;
            private float hue;

            private bool scaleChaosEnabled;
            private float minScale = 0.5f;
            private float maxScale = 2.2f;
            private float scaleTimer;

            public void SetBaseTimeScale(float scale)
            {
                baseTimeScale = scale;
                if (slowMoRoutine == null) Time.timeScale = baseTimeScale;
            }

            public void TriggerSlowMo(float scale, float duration)
            {
                if (slowMoRoutine != null) StopCoroutine(slowMoRoutine);
                slowMoRoutine = StartCoroutine(SlowMoCo(scale, duration));
            }

            private IEnumerator SlowMoCo(float scale, float duration)
            {
                Time.timeScale = scale;
                yield return new WaitForSecondsRealtime(duration);
                Time.timeScale = baseTimeScale;
                slowMoRoutine = null;
            }

            public void EnableDisco(float interval)
            {
                discoEnabled = true;
                discoInterval = interval;
            }

            public void EnableScaleChaos(float min, float max)
            {
                scaleChaosEnabled = true;
                minScale = min;
                maxScale = max;
            }

            private void Update()
            {
                bool isNight = GameManager.Instance != null && GameManager.Instance.CurrentPhase == GamePhase.Night;

                if (discoEnabled && isNight)
                {
                    discoTimer -= Time.unscaledDeltaTime;
                    if (discoTimer <= 0f)
                    {
                        discoTimer = discoInterval;
                        hue = (hue + 0.17f) % 1f;
                        Color c = Color.HSVToRGB(hue, 0.75f, 1f);
                        EnemyController[] enemies = FindObjectsByType<EnemyController>(FindObjectsSortMode.None);
                        for (int i = 0; i < enemies.Length; i++)
                        {
                            SpriteRenderer sr = enemies[i].GetComponentInChildren<SpriteRenderer>();
                            if (sr != null) sr.color = c;
                        }
                    }
                }

                if (scaleChaosEnabled && isNight)
                {
                    scaleTimer -= Time.deltaTime;
                    if (scaleTimer <= 0f)
                    {
                        scaleTimer = 2f;
                        EnemyController[] enemies = FindObjectsByType<EnemyController>(FindObjectsSortMode.None);
                        for (int i = 0; i < enemies.Length; i++)
                        {
                            float s = Random.Range(minScale, maxScale);
                            enemies[i].transform.localScale = new Vector3(s * 2f, s * 2f, 1f);
                        }
                    }
                }
            }

            private void OnDestroy()
            {
                Time.timeScale = 1f;
            }
        }
    }
}