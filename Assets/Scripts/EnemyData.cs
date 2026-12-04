// EnemyData.cs — Tek bir canavar tipinin verisi (ScriptableObject)
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;

[CreateAssetMenu(fileName = "Enemy_", menuName = "Delilik/Enemy Data")]
public class EnemyData : ScriptableObject
{
    [Header("Kimlik")]
    public EnemyType type = EnemyType.FastWeak;
    public string displayName = "Hizli Yaratik";

    [Header("Taban istatistikler (Gun 1)")]
    public float baseHealth = 3f;
    public float baseDamage = 1f;
    public float moveSpeed = 3f;

    [Header("Saldiri")]
    public float attackRange = 1f;
    public float attackCooldown = 1f;
    public bool isRanged = false;
    public float preferredDistance = 4f;
    public float projectileSpeed = 6f;

    [Header("Dash Saldirisi (Boss Yardimcisi vb.)")]
    [Tooltip("Isaretliyse belirli mesafeden oyuncunun ustune hizla dash atar.")]
    public bool canDash = false;
    [Tooltip("Oyuncu bu mesafenin icindeyken dash baslatir.")]
    public float dashTriggerRange = 6f;
    [Tooltip("Oyuncu bundan yakinsa dash yerine normal saldiri yapar.")]
    public float dashMinRange = 1.2f;
    [Tooltip("Iki dash arasindaki bekleme suresi (saniye).")]
    public float dashCooldown = 3.5f;
    [Tooltip("Dash oncesi kisa hazirlik suresi (oyuncu kacabilsin diye).")]
    public float dashWindupTime = 0.35f;
    [Tooltip("Dash sirasindaki atilma hizi.")]
    public float dashSpeed = 12f;
    [Tooltip("Dash hareketinin suresi (saniye).")]
    public float dashDuration = 0.32f;
    [Tooltip("Dash sirasinda oyuncuya carpma yaricapi.")]
    public float dashHitRadius = 0.9f;
    [Tooltip("Dash carpisma hasar carpani (normal hasar * bu deger).")]
    public float dashDamageMultiplier = 1.25f;
    public AudioClip dashSound;

    [Header("Spawn kurallari")]
    [Range(0.1f, 5f)] public float spawnWeight = 1f; // yuksek = daha sik cikar
    public int minDayToAppear = 1; // bu gunden once hic cikmaz

    [Header("Gunluk guclenme")]
    public float healthGrowthPerDay = 1.05f;
    public float damageGrowthPerDay = 1.03f;

    [Header("Ses")]
    public AudioClip attackSound;
    public AudioClip deathSound;

    public float GetHealthForDay(int day)
    {
        return baseHealth * Mathf.Pow(healthGrowthPerDay, Mathf.Max(0, day - 1));
    }

    public float GetDamageForDay(int day)
    {
        return baseDamage * Mathf.Pow(damageGrowthPerDay, Mathf.Max(0, day - 1));
    }

    public bool CanAppearOnDay(int day)
    {
        return day >= minDayToAppear;
    }
}
