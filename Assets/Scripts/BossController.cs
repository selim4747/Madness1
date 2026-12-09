// BossController.cs — 3 fazli boss savasi + mor sividan yardimci dogurma
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using UnityEngine.AI;
using System;
using System.Collections.Generic;
using Random = UnityEngine.Random;
using Madness.Mods;

public class BossController : NavMeshMover
{
    public static BossController Instance { get; private set; }

    [Header("Veri")]
    [SerializeField] private BossData data;

    [Header("Referanslar")]
    [SerializeField] private GameObject areaDamagePrefab;
    [SerializeField] private EnemyType minionType = EnemyType.BossYardimci;
    [SerializeField] private SpriteRenderer bodyRenderer;
    [Tooltip("Opsiyonel — doluysa boss her dogdugunda buraya isinlanir. Bos birakilirsa sahnedeki mevcut yerinde cikar.")]
    [SerializeField] private Transform spawnPoint;

    [Header("Mor Sivi & Yardimci")]
    [SerializeField] private GameObject morSiviPrefab;
    [Tooltip("Aciksa boss 1. fazdan itibaren mor sivi doker. Kapaliysa sadece Faz 2 ve 3'te doker.")]
    [SerializeField] private bool faz1deDeSiviDok = true;
    [SerializeField] private float siviDokmeMesafesi = 1.5f;

    public bool IsBossActive { get; private set; }
    public int CurrentPhase { get; private set; } = 1;
    public float HealthRatio { get { return maxHealth > 0f ? currentHealth / maxHealth : 0f; } }

    public event Action<float> OnHealthRatioChanged;
    public event Action<bool> OnBossActiveChanged;

    private float currentHealth;
    private float maxHealth;
    private float currentDamage;
    private float attackTimer;
    private float summonTimer;
    private float areaTimer;
    private Transform player;
    private readonly List<GameObject> activeMinions = new List<GameObject>();
    private readonly List<MorSiviHavuzu> aktifSivilar = new List<MorSiviHavuzu>();
    private int currentDay;

    protected override void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        base.Awake();
        gameObject.SetActive(false);
    }

    public void SpawnBoss(int day)
    {
        if (data == null)
        {
            Debug.LogError("[BossController] BossData atanmamis!");
            return;
        }

        currentDay = day;
        BossSpawnContext spawnContext = ModEventBus.Publish(new BossSpawnContext { Day = day });
        if (spawnContext.Cancelled) return;

        maxHealth = data.GetHealthForDay(day) * Mathf.Max(0f, spawnContext.HealthMultiplier);
        currentHealth = maxHealth;
        currentDamage = data.GetDamageForDay(day) * Mathf.Max(0f, spawnContext.DamageMultiplier);

        CurrentPhase = 1;
        IsBossActive = true;
        attackTimer = 0f;
        summonTimer = 1.5f; // Boss cikar cikmaz hemen kisa sure sonra ilk mor siviyi doksun
        areaTimer = data.areaDamageInterval;
        activeMinions.Clear();
        TemizleSivilar();

        if (spawnPoint != null)
            transform.position = spawnPoint.position;

        gameObject.SetActive(true);
        if (agent != null && spawnPoint != null)
            agent.Warp(spawnPoint.position);

        SetSpeed(data.baseMoveSpeed);

        if (bodyRenderer != null) bodyRenderer.color = Color.white;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) player = playerObj.transform;

        if (AudioManager.Instance != null && data.spawnSound != null)
            AudioManager.Instance.PlaySfx(data.spawnSound);

        if (OnBossActiveChanged != null) OnBossActiveChanged(true);
        if (OnHealthRatioChanged != null) OnHealthRatioChanged(1f);
    }

    private void Update()
    {
        if (!IsBossActive || player == null || data == null) return;
        if (GameManager.Instance == null || GameManager.Instance.CurrentPhase != GamePhase.Night) return;

        MoveTo(player.position);

        TickMeleeAttack();
        TickAreaDamage();

        if (faz1deDeSiviDok || CurrentPhase >= 2) TickMinionSummon();
    }

    private void TickMeleeAttack()
    {
        if (attackTimer > 0f) { attackTimer -= Time.deltaTime; return; }
        if (DistanceTo(player.position) > data.attackRange) return;

        float cooldown = data.attackCooldown;
        if (CurrentPhase >= 3) cooldown /= Mathf.Max(0.1f, data.enrageAttackSpeedMultiplier);

        attackTimer = cooldown;
        if (PlayerStats.Instance != null)
            PlayerStats.Instance.TakeDamage(currentDamage);
    }

    private void TickAreaDamage()
    {
        areaTimer -= Time.deltaTime;
        if (areaTimer > 0f) return;

        areaTimer = data.areaDamageInterval;
        if (areaDamagePrefab == null) return;

        GameObject go = Instantiate(areaDamagePrefab, player.position, Quaternion.identity);
        BossAreaDamage area = go.GetComponent<BossAreaDamage>();
        if (area != null)
        {
            area.Trigger(
                data.areaDamageRadius,
                data.areaDamageAmount,
                data.areaDamageWarningTime);
        }
    }

    private void TickMinionSummon()
    {
        CleanupMinions();
        aktifSivilar.RemoveAll(s => s == null);

        summonTimer -= Time.deltaTime;
        if (summonTimer > 0f) return;
        summonTimer = data.minionSummonInterval;

        if (activeMinions.Count + aktifSivilar.Count >= data.maxSimultaneousMinions) return;

        Vector2 rastgeleYon = Random.insideUnitCircle;
        if (rastgeleYon.sqrMagnitude < 0.001f) rastgeleYon = Vector2.down;
        Vector3 adayPos = transform.position + (Vector3)(rastgeleYon.normalized * siviDokmeMesafesi);

        // Raf veya duvar icine dokulmemesi icin en yakin gecerli NavMesh noktasini bul
        Vector3 spawnPos = transform.position;
        if (NavMesh.SamplePosition(adayPos, out NavMeshHit hit, 2f, NavMesh.AllAreas))
        {
            spawnPos = hit.position;
            spawnPos.z = transform.position.z;
        }

        if (morSiviPrefab != null)
        {
            GameObject siviObj = Instantiate(morSiviPrefab, spawnPos, Quaternion.identity);
            MorSiviHavuzu sivi = siviObj.GetComponent<MorSiviHavuzu>();
            if (sivi != null)
            {
                aktifSivilar.Add(sivi);
                sivi.Baslat(currentDay, minionType, this);
                return;
            }
        }

        // Fallback: mor sivi prefab atanmadiysa eski direkt spawn
        if (EnemyPool.Instance == null) return;
        GameObject minion = EnemyPool.Instance.Get(minionType, spawnPos);
        if (minion == null) return;

        EnemyController ec = minion.GetComponent<EnemyController>();
        if (ec != null) ec.Initialize(currentDay);
        activeMinions.Add(minion);
    }

    public void YardimciKaydet(GameObject yardimci)
    {
        if (yardimci != null && !activeMinions.Contains(yardimci))
            activeMinions.Add(yardimci);
    }

    public void SiviSilindi(MorSiviHavuzu sivi)
    {
        aktifSivilar.Remove(sivi);
    }

    private void CleanupMinions()
    {
        for (int i = activeMinions.Count - 1; i >= 0; i--)
            if (activeMinions[i] == null || !activeMinions[i].activeSelf)
                activeMinions.RemoveAt(i);
    }

    private void TemizleSivilar()
    {
        for (int i = aktifSivilar.Count - 1; i >= 0; i--)
            if (aktifSivilar[i] != null) Destroy(aktifSivilar[i].gameObject);
        aktifSivilar.Clear();
    }

    public void TakeDamage(float amount)
    {
        if (!IsBossActive) return;
        DamageContext damageContext = ModEventBus.Publish(new DamageContext { Target = this, Amount = amount });
        if (damageContext.Cancelled) return;
        amount = Mathf.Max(0f, damageContext.Amount);

        currentHealth -= amount;

        if (currentHealth <= 0f)
        {
            currentHealth = 0f;
            if (OnHealthRatioChanged != null) OnHealthRatioChanged(0f);
            Die();
            return;
        }

        // Faz gecisleri ONCE guncellenir ki UI ayni vurusta yeni faz rengini gorsun
        if (HealthRatio <= 0.33f && CurrentPhase < 3) EnterPhase(3);
        else if (HealthRatio <= 0.66f && CurrentPhase < 2) EnterPhase(2);

        if (OnHealthRatioChanged != null) OnHealthRatioChanged(HealthRatio);
    }

    private void EnterPhase(int phase)
    {
        CurrentPhase = phase;

        if (phase == 3 && data != null)
        {
            // Cilgin mod: hiz artar, saldiri hizlanir (TickMeleeAttack icinde)
            SetSpeed(data.baseMoveSpeed * data.enrageSpeedMultiplier);
            if (bodyRenderer != null) bodyRenderer.color = new Color(1f, 0.6f, 0.6f);
        }
    }

    private void Die()
    {
        IsBossActive = false;
        if (AudioManager.Instance != null && data != null && data.deathSound != null)
            AudioManager.Instance.PlaySfx(data.deathSound);

        if (EconomyManager.Instance != null && data != null)
            EconomyManager.Instance.AddGold(data.goldReward);

        PlayerProgressStats.AddBossKilled();

        DespawnMinions();
        gameObject.SetActive(false);

        if (OnBossActiveChanged != null) OnBossActiveChanged(false);
        if (WaveManager.Instance != null) WaveManager.Instance.OnBossKilled();
    }

    /// <summary>Oyuncu olunce cagrilir.</summary>
    public void DespawnBoss()
    {
        if (!IsBossActive) return;

        IsBossActive = false;
        DespawnMinions();
        gameObject.SetActive(false);

        if (OnBossActiveChanged != null) OnBossActiveChanged(false);
    }

    private void DespawnMinions()
    {
        CleanupMinions();
        for (int i = activeMinions.Count - 1; i >= 0; i--)
        {
            GameObject m = activeMinions[i];
            if (m == null) continue;

            EnemyController ec = m.GetComponent<EnemyController>();
            if (ec != null) ec.ForceDespawn();
            if (EnemyPool.Instance != null) EnemyPool.Instance.Return(minionType, m);
        }
        activeMinions.Clear();
        TemizleSivilar();
    }
}