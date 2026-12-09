// ModBehaviorLibrary.cs — IL2CPP uyumlu, disaridan behaviors.json ile aktif edilen gomulu mod mekanikleri
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Madness.Mods
{
    [Serializable]
    public sealed class ModBehaviorFile
    {
        public List<ModBehaviorEntry> behaviors = new List<ModBehaviorEntry>();
    }

    [Serializable]
    public sealed class ModBehaviorEntry
    {
        public string type = "";
        public bool enabled = true;
        public int priority = 0;

        // Ortak parametreler — her mekanik yalnizca kendi kullandiklarini okur
        public float chance = 1f;          // 0..1 ihtimal (kritik, elit, vampir, kacinma, bahsis)
        public float multiplier = 1f;      // carpan (kritik hasar, elit can/hasar, kombo bonusu)
        public float secondaryMultiplier = 1f; // ikinci carpan (ornegin elit hasari veya maksimum kombo)
        public int amount = 0;             // sabit sayi (can yenileme, altin odulu, gunluk maas/kira)
        public int secondaryAmount = 0;    // ikinci sabit sayi (elit altin odulu veya kac gunde bir boss)
        public float threshold = 0f;       // esik deger (dusuk can orani vb.)
        public string label = "";          // opsiyonel bildirim / yazi etiketi
    }

    /// <summary>
    /// Harici mod klasorlerindeki behaviors.json dosyalarini okur ve oyuna gomulu
    /// C# mekaniklerini ModEventBus uzerinden aktif eder. IL2CPP'de %100 calisir.
    /// </summary>
    public static class ModBehaviorLibrary
    {
        private const string FileName = "behaviors.json";
        private static readonly HashSet<string> activeOwners =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public static void UnloadAll()
        {
            foreach (string owner in activeOwners)
                ModEventBus.UnsubscribeOwner(owner);
            activeOwners.Clear();
            ModCrazyBehaviors.UnloadAll();
        }

        public static void ApplyAll(ModRuntime runtime)
        {
            UnloadAll();
            if (runtime == null) return;

            for (int i = 0; i < runtime.LoadedManifests.Count; i++)
            {
                ModManifest manifest = runtime.LoadedManifests[i];
                if (manifest == null || !manifest.enabled) continue;
                if (!string.IsNullOrEmpty(runtime.GetDependencyError(manifest))) continue;

                string modDir = runtime.GetModDirectory(manifest.id);
                if (string.IsNullOrEmpty(modDir)) continue;

                string path = Path.Combine(modDir, FileName);
                if (!File.Exists(path)) continue;

                try
                {
                    ModBehaviorFile file = JsonUtility.FromJson<ModBehaviorFile>(File.ReadAllText(path));
                    if (file == null || file.behaviors == null || file.behaviors.Count == 0) continue;

                    string owner = manifest.id + "__behavior";
                    int count = 0;

                    for (int j = 0; j < file.behaviors.Count; j++)
                    {
                        ModBehaviorEntry entry = file.behaviors[j];
                        if (entry == null || !entry.enabled || string.IsNullOrWhiteSpace(entry.type)) continue;

                        if (RegisterBehavior(owner, manifest.id, entry))
                            count++;
                        else
                            runtime.ReportDiagnostic(manifest.id, "Bilinmeyen behavior tipi: " + entry.type, false);
                    }

                    if (count > 0)
                    {
                        activeOwners.Add(owner);
                        Debug.Log("[ModBehaviors] " + manifest.id + " icin " + count + " gomulu mekanik aktif edildi.");
                    }
                }
                catch (Exception ex)
                {
                    runtime.ReportDiagnostic(manifest.id, "behaviors.json okunamadi: " + ex.Message, true);
                }
            }
        }

        private static bool RegisterBehavior(string owner, string modId, ModBehaviorEntry b)
        {
            string key = b.type.Trim().ToLowerInvariant();
            switch (key)
            {
                case "vampiric_kills":     BindVampiricKills(owner, b); return true;
                case "blood_bounty":       BindBloodBounty(owner, b); return true;
                case "elite_swarm":        BindEliteSwarm(owner, b); return true;
                case "critical_hits":      BindCriticalHits(owner, b); return true;
                case "dodge_shield":       BindDodgeShield(owner, b); return true;
                case "low_hp_armor":       BindLowHpArmor(owner, b); return true;
                case "sale_streak":        BindSaleStreak(owner, b); return true;
                case "lucky_tip":          BindLuckyTip(owner, b); return true;
                case "daily_gold":         BindDailyGold(owner, b); return true;
                case "boss_rush":          BindBossRush(owner, b); return true;
                default: return ModCrazyBehaviors.TryRegister(owner, key, b);
            }
        }

        // 1) Oldurulen canavardan can yenileme (chance: 0..1, amount: +can)
        private static void BindVampiricKills(string owner, ModBehaviorEntry b)
        {
            float chance = Mathf.Clamp01(b.chance);
            int heal = Mathf.Max(1, b.amount);

            ModEventBus.Subscribe<EnemyKilledContext>(ctx =>
            {
                if (PlayerStats.Instance == null || PlayerStats.Instance.IsDead) return;
                if (Random.value > chance) return;

                PlayerStats.Instance.Heal(heal);
                FloatingText.Spawn(PlayerStats.Instance.transform.position, "+" + heal + " Can", FloatingText.Renk.Iyilesme);
            }, b.priority, owner);
        }

        // 2) Oldurulen canavardan altin odulu (amount: normal, secondaryAmount: elit)
        private static void BindBloodBounty(string owner, ModBehaviorEntry b)
        {
            int normalGold = Mathf.Max(0, b.amount);
            int eliteGold = b.secondaryAmount > 0 ? b.secondaryAmount : normalGold * 2;
            float chance = Mathf.Clamp01(b.chance <= 0f ? 1f : b.chance);

            ModEventBus.Subscribe<EnemyKilledContext>(ctx =>
            {
                if (EconomyManager.Instance == null) return;
                if (Random.value > chance) return;

                int reward = ctx.WasElite ? eliteGold : normalGold;
                if (reward <= 0) return;

                EconomyManager.Instance.AddGold(reward);
                FloatingText.Spawn(ctx.Position, "+" + reward + " Egca", FloatingText.Renk.Altin);
            }, b.priority, owner);
        }

        // 3) Rastgele canavarlari elit yapma (chance: 0..1, multiplier: can, secondaryMultiplier: hasar)
        private static void BindEliteSwarm(string owner, ModBehaviorEntry b)
        {
            float chance = Mathf.Clamp01(b.chance);
            float hpMult = b.multiplier > 0f ? b.multiplier : 1.75f;
            float dmgMult = b.secondaryMultiplier > 0f ? b.secondaryMultiplier : 1.35f;

            ModEventBus.Subscribe<EnemySpawnContext>(ctx =>
            {
                if (ctx.IsElite || Random.value > chance) return;
                ctx.IsElite = true;
                ctx.HealthMultiplier *= hpMult;
                ctx.DamageMultiplier *= dmgMult;
            }, b.priority, owner);
        }

        // 4) Oyuncu atislarina kritik vurus ekleme (chance: 0..1, multiplier: hasar carpani)
        private static void BindCriticalHits(string owner, ModBehaviorEntry b)
        {
            float chance = Mathf.Clamp01(b.chance);
            float mult = b.multiplier > 1f ? b.multiplier : 2f;
            string text = string.IsNullOrEmpty(b.label) ? "KRITIK!" : b.label;

            ModEventBus.Subscribe<DamageContext>(ctx =>
            {
                bool isEnemy = ctx.Target is EnemyController || ctx.Target is BossController;
                if (!isEnemy || Random.value > chance) return;

                ctx.Amount *= mult;
                Component comp = ctx.Target as Component;
                if (comp != null)
                    FloatingText.Spawn(comp.transform.position + Vector3.up * 0.4f, text, FloatingText.Renk.Altin);
            }, b.priority, owner);
        }

        // 5) Oyuncuya gelen hasardan kacinma sansi (chance: 0..1)
        private static void BindDodgeShield(string owner, ModBehaviorEntry b)
        {
            float chance = Mathf.Clamp01(b.chance);
            string text = string.IsNullOrEmpty(b.label) ? "KACINDI!" : b.label;

            ModEventBus.Subscribe<DamageContext>(ctx =>
            {
                if (!(ctx.Target is PlayerStats)) return;
                if (Random.value > chance) return;

                ctx.Cancelled = true;
                ctx.CancelReason = "dodge_shield";
                if (PlayerStats.Instance != null)
                    FloatingText.Spawn(PlayerStats.Instance.transform.position, text, FloatingText.Renk.Notr);
            }, b.priority, owner);
        }

        // 6) Can dusukken hasar azaltma (threshold: 0.35 = %35 can alti, multiplier: 0.5 = yari hasar)
        private static void BindLowHpArmor(string owner, ModBehaviorEntry b)
        {
            float ratioLimit = b.threshold > 0f ? Mathf.Clamp01(b.threshold) : 0.35f;
            float dmgMult = Mathf.Clamp(b.multiplier > 0f ? b.multiplier : 0.5f, 0.05f, 1f);

            ModEventBus.Subscribe<DamageContext>(ctx =>
            {
                PlayerStats ps = ctx.Target as PlayerStats;
                if (ps == null || ps.MaxHealth <= 0) return;

                float ratio = (float)ps.CurrentHealth / ps.MaxHealth;
                if (ratio <= ratioLimit)
                    ctx.Amount *= dmgMult;
            }, b.priority, owner);
        }

        // 7) Gunduz satis kombosu (multiplier: satis basi +% bonus, secondaryMultiplier: tavan carpan)
        private static void BindSaleStreak(string owner, ModBehaviorEntry b)
        {
            float perSaleBonus = b.multiplier > 0f ? b.multiplier : 0.1f;
            float maxMult = b.secondaryMultiplier > 1f ? b.secondaryMultiplier : 2f;
            int streak = 0;

            ModEventBus.Subscribe<PhaseChangedContext>(ctx =>
            {
                if (ctx.NextPhase == GamePhase.Day) streak = 0;
            }, b.priority, owner);

            ModEventBus.Subscribe<SaleContext>(ctx =>
            {
                streak++;
                float mult = Mathf.Min(maxMult, 1f + (streak - 1) * perSaleBonus);
                ctx.Price = Mathf.RoundToInt(ctx.Price * mult);
            }, b.priority, owner);
        }

        // 8) Kitap satisinda sansli ekstra bahsis (chance: 0..1, amount: +altin)
        private static void BindLuckyTip(string owner, ModBehaviorEntry b)
        {
            float chance = Mathf.Clamp01(b.chance);
            int bonus = Mathf.Max(1, b.amount);
            string text = string.IsNullOrEmpty(b.label) ? "Bahsis +" + bonus : b.label;

            ModEventBus.Subscribe<SaleContext>(ctx =>
            {
                if (Random.value > chance) return;
                ctx.Price += bonus;
                if (ctx.Customer != null)
                    FloatingText.Spawn(ctx.Customer.transform.position, text, FloatingText.Renk.Altin);
            }, b.priority, owner);
        }

        // 9) Her gun basinda sabit altin ekle (maas) veya kes (kira) (amount: + veya -)
        private static void BindDailyGold(string owner, ModBehaviorEntry b)
        {
            int delta = b.amount;
            if (delta == 0) return;
            string label = b.label;

            ModEventBus.Subscribe<DayContext>(ctx =>
            {
                if (EconomyManager.Instance == null) return;
                if (delta > 0)
                {
                    EconomyManager.Instance.AddGold(delta);
                    if (ToastNotification.Instance != null)
                        ToastNotification.Instance.Show(
                            string.IsNullOrEmpty(label) ? "Gunluk Destek: +" + delta + " Egca" : label + " (+" + delta + ")", 3f);
                }
                else
                {
                    int cost = -delta;
                    EconomyManager.Instance.TrySpendGold(cost);
                    if (ToastNotification.Instance != null)
                        ToastNotification.Instance.Show(
                            string.IsNullOrEmpty(label) ? "Gunluk Kira: -" + cost + " Egca" : label + " (-" + cost + ")", 3f);
                }
            }, b.priority, owner);
        }

        // 10) Sik Boss Modu (secondaryAmount: her N gunde bir boss, 1 = her gece boss)
        private static void BindBossRush(string owner, ModBehaviorEntry b)
        {
            int everyNDays = Mathf.Max(1, b.secondaryAmount);
            float hpMult = b.multiplier > 0f ? b.multiplier : 1f;

            ModEventBus.Subscribe<NightContext>(ctx =>
            {
                if (ctx.Day % everyNDays == 0)
                    ctx.IsBossNight = true;
            }, b.priority, owner);

            if (Mathf.Abs(hpMult - 1f) > 0.001f)
            {
                ModEventBus.Subscribe<BossSpawnContext>(ctx =>
                {
                    ctx.HealthMultiplier *= hpMult;
                }, b.priority, owner);
            }
        }
    }
}