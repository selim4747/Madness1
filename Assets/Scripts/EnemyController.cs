// EnemyController.cs — Canavar yapay zekasi (NavMesh, havuz uyumlu, dash + on/arka gorunum)
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using Madness.Mods;

public class EnemyController : NavMeshMover
{
    private enum DashDurumu { Yok, Hazirlik, Atiliyor }

    [Header("Veri")]
    [SerializeField] private EnemyData data;

    [Header("Gorsel")]
    [SerializeField] private SpriteRenderer bodyRenderer;
    [Tooltip("Opsiyonel — bos birakilirsa hicbir sey bozulmaz. Doluysa hasar/olum aninda tetiklenir.")]
    [SerializeField] private ProseduralHareketAnimasyonu hareketAnimasyonu;
    [SerializeField] private GameObject enemyProjectilePrefab;
    [SerializeField] private Transform firePoint;
    [Tooltip("Animator Controller HENUZ yoksa bos birak — kod otomatik atlar, hata vermez.")]
    [SerializeField] private Animator animator;

    [Header("Yonlu Gorunumler (Opsiyonel — bos birakilirsa mevcut sprite korunur)")]
    [Tooltip("Asagi / oyuncuya dogru hareket ederken (onden gorunum).")]
    [SerializeField] private Sprite onSprite;
    [Tooltip("Yukari / sirti donuk hareket ederken (arkadan gorunum).")]
    [SerializeField] private Sprite arkaSprite;
    [Tooltip("Asagi / one dogru dash atarken (bos birakilirsa onSprite kullanilir).")]
    [SerializeField] private Sprite onDashSprite;
    [Tooltip("Yukari / arkaya dogru dash atarken (bos birakilirsa arkaSprite kullanilir).")]
    [SerializeField] private Sprite arkaDashSprite;
    [Tooltip("Dash oncesi kisa hazirlikta karakterin alacagi uyari rengi.")]
    [SerializeField] private Color dashHazirlikRengi = new Color(0.85f, 0.45f, 1f);

    public EnemyType Type { get { return data != null ? data.type : EnemyType.FastWeak; } }
    public bool IsAlive { get; private set; }
    public bool IsElite { get; private set; }

    private float currentHealth;
    private float maxHealth;
    private float currentDamage;
    private float attackTimer;
    private Transform player;

    // Dash durumu
    private DashDurumu dashDurumu = DashDurumu.Yok;
    private float dashCooldownTimer;
    private float dashTimer;
    private Vector2 dashDirection;
    private bool dashVurdu;
    private bool yukariBakiyorMu;

    /// <summary>Havuzdan alinip sahneye konunca cagrilir.</summary>
    public void Initialize(int day, float healthMultiplier = 1f, float damageMultiplier = 1f)
    {
        maxHealth = data.GetHealthForDay(day) * Mathf.Max(0f, healthMultiplier);
        currentHealth = maxHealth;
        currentDamage = data.GetDamageForDay(day) * Mathf.Max(0f, damageMultiplier);

        SetSpeed(data.moveSpeed);
        attackTimer = 0f;
        IsAlive = true;
        IsElite = false;

        dashDurumu = DashDurumu.Yok;
        dashCooldownTimer = 0.8f; // Dogar dogmaz ilk karede dash atmasin
        dashTimer = 0f;
        dashDirection = Vector2.down;
        dashVurdu = false;
        yukariBakiyorMu = false;

        if (bodyRenderer != null)
        {
            bodyRenderer.color = Color.white;
            if (onSprite != null) bodyRenderer.sprite = onSprite;
        }

        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) player = playerObj.transform;
        }
    }

    /// <summary>Mod sistemi tarafindan elit isaretlenir (yalnizca gorsel ipucu + olum olayi).</summary>
    public void SetElite(bool elite)
    {
        IsElite = elite;
        if (elite && bodyRenderer != null) bodyRenderer.color = new Color(1f, 0.55f, 0.55f);
    }

    private void Update()
    {
        if (!IsAlive || player == null) return;
        if (GameManager.Instance.CurrentPhase != GamePhase.Night) return;

        if (attackTimer > 0f) attackTimer -= Time.deltaTime;
        if (dashCooldownTimer > 0f) dashCooldownTimer -= Time.deltaTime;

        if (dashDurumu != DashDurumu.Yok)
        {
            UpdateDash();
            return;
        }

        if (data.canDash && TryStartDash())
        {
            return;
        }

        if (data.isRanged) UpdateRanged();
        else UpdateMelee();

        UpdateFacing(CurrentVelocity, false);
    }

    private bool TryStartDash()
    {
        if (dashCooldownTimer > 0f) return false;

        float dist = DistanceTo(player.position);
        if (dist > data.dashTriggerRange || dist < data.dashMinRange) return false;

        Vector2 toPlayer = (Vector2)(player.position - transform.position);
        if (toPlayer.sqrMagnitude < 0.0001f) return false;

        dashDirection = toPlayer.normalized;
        dashDurumu = DashDurumu.Hazirlik;
        dashTimer = Mathf.Max(0.05f, data.dashWindupTime);
        dashVurdu = false;

        Stop();
        if (bodyRenderer != null) bodyRenderer.color = dashHazirlikRengi;
        UpdateFacing(dashDirection, false);
        return true;
    }

    private void UpdateDash()
    {
        dashTimer -= Time.deltaTime;

        if (dashDurumu == DashDurumu.Hazirlik)
        {
            // Hazirlik suresince oyuncuya donuk bekle
            Vector2 toPlayer = (Vector2)(player.position - transform.position);
            if (toPlayer.sqrMagnitude > 0.0001f)
                dashDirection = toPlayer.normalized;

            UpdateFacing(dashDirection, false);

            if (dashTimer <= 0f)
            {
                dashDurumu = DashDurumu.Atiliyor;
                dashTimer = Mathf.Max(0.05f, data.dashDuration);
                if (bodyRenderer != null) bodyRenderer.color = VarsayilanRenk();

                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlaySfx(data.dashSound != null ? data.dashSound : data.attackSound);

                UpdateFacing(dashDirection, true);
            }
            return;
        }

        // DashDurumu.Atiliyor — NavMesh duvarlarindan cikmadan hizla atil
        Vector3 step = (Vector3)(dashDirection * data.dashSpeed * Time.deltaTime);
        if (agent != null && agent.isOnNavMesh)
            agent.Move(step);
        else
            transform.position += step;

        UpdateFacing(dashDirection, true);

        // Oyuncuya carpma kontrolu (tek dash'te en fazla 1 kez vurur)
        if (!dashVurdu && Vector2.Distance(transform.position, player.position) <= data.dashHitRadius)
        {
            dashVurdu = true;
            float dmg = currentDamage * Mathf.Max(0.1f, data.dashDamageMultiplier);
            if (PlayerStats.Instance != null) PlayerStats.Instance.TakeDamage(dmg);
        }

        if (dashTimer <= 0f)
        {
            dashDurumu = DashDurumu.Yok;
            dashCooldownTimer = Mathf.Max(0.2f, data.dashCooldown);
            if (bodyRenderer != null) bodyRenderer.color = VarsayilanRenk();
            UpdateFacing(dashDirection, false);
        }
    }

    private Color VarsayilanRenk()
    {
        return IsElite ? new Color(1f, 0.55f, 0.55f) : Color.white;
    }

    private void UpdateMelee()
    {
        MoveTo(player.position);

        if (DistanceTo(player.position) > data.attackRange) return;
        if (attackTimer > 0f) return;

        attackTimer = data.attackCooldown;
        PlayerStats.Instance.TakeDamage(currentDamage);
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(data.attackSound);
    }

    private void UpdateRanged()
    {
        float distance = DistanceTo(player.position);

        // Tercih ettigi mesafeyi korumaya calisir
        if (distance > data.preferredDistance * 1.2f)
        {
            MoveTo(player.position);
        }
        else if (distance < data.preferredDistance * 0.7f)
        {
            Vector3 away = transform.position + (transform.position - player.position).normalized * 2f;
            MoveTo(away);
        }
        else
        {
            Stop();
        }

        if (distance > data.preferredDistance * 1.5f) return;
        if (attackTimer > 0f) return;

        attackTimer = data.attackCooldown;
        FireProjectile();
    }

    private void FireProjectile()
    {
        if (enemyProjectilePrefab == null || firePoint == null) return;

        Vector2 dir = ((Vector2)(player.position - firePoint.position)).normalized;
        GameObject go = Instantiate(enemyProjectilePrefab, firePoint.position, Quaternion.identity);
        go.GetComponent<EnemyProjectile>().Launch(dir, data.projectileSpeed, currentDamage);

        if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(data.attackSound);
    }

    private void UpdateFacing(Vector2 yon, bool dashAtiyorMu)
    {
        if (bodyRenderer != null)
        {
            if (Mathf.Abs(yon.x) > 0.05f) bodyRenderer.flipX = yon.x < 0f;

            // Yukari gidiyorsa arkadan gorunum, asagi gidiyorsa onden gorunum
            if (yon.y > 0.05f) yukariBakiyorMu = true;
            else if (yon.y < -0.05f) yukariBakiyorMu = false;

            Sprite hedefSprite = null;
            if (dashAtiyorMu)
            {
                hedefSprite = yukariBakiyorMu
                    ? (arkaDashSprite != null ? arkaDashSprite : arkaSprite)
                    : (onDashSprite != null ? onDashSprite : onSprite);
            }
            else
            {
                hedefSprite = yukariBakiyorMu ? arkaSprite : onSprite;
            }

            if (hedefSprite != null) bodyRenderer.sprite = hedefSprite;
        }

        if (animator != null && animator.runtimeAnimatorController != null)
        {
            float speedSq = dashAtiyorMu ? (data.dashSpeed * data.dashSpeed) : CurrentVelocity.sqrMagnitude;
            animator.SetFloat("Speed", speedSq);
        }
    }

    public void TakeDamage(float amount)
    {
        if (!IsAlive) return;
        DamageContext damageContext = ModEventBus.Publish(new DamageContext { Target = this, Amount = amount });
        if (damageContext.Cancelled) return;
        amount = Mathf.Max(0f, damageContext.Amount);

        currentHealth -= amount;
        StartCoroutine(FlashHit());
        if (hareketAnimasyonu != null) hareketAnimasyonu.HasarTepkisiOynat();
        FloatingText.Spawn(transform.position, "-" + Mathf.RoundToInt(amount), FloatingText.Renk.Notr);

        if (currentHealth <= 0f) Die();
    }

    private System.Collections.IEnumerator FlashHit()
    {
        if (bodyRenderer == null) yield break;

        bodyRenderer.color = new Color(1f, 0.5f, 0.5f);
        yield return new WaitForSeconds(0.08f);
        if (IsAlive && bodyRenderer != null)
            bodyRenderer.color = dashDurumu == DashDurumu.Hazirlik ? dashHazirlikRengi : VarsayilanRenk();
    }

    private void Die()
    {
        IsAlive = false;
        dashDurumu = DashDurumu.Yok;
        Stop();
        if (AudioManager.Instance != null && data != null) AudioManager.Instance.PlaySfx(data.deathSound);
        DeathPuffEffect.Spawn(transform.position, new Color(0.6f, 0.15f, 0.15f));

        PlayerProgressStats.AddEnemyKilled();

        try { ModEventBus.Publish(new EnemyKilledContext { EnemyType = Type, WasElite = IsElite, Position = transform.position }); }
        catch (System.Exception ex) { Debug.LogException(ex); }

        if (WaveManager.Instance != null) WaveManager.Instance.OnEnemyKilled(this);
    }

    /// <summary>Oyuncu olunce / gece bitince zorla temizlenir.</summary>
    public void ForceDespawn()
    {
        IsAlive = false;
        dashDurumu = DashDurumu.Yok;
        Stop();
    }
}
