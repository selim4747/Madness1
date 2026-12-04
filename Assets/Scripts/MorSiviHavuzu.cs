// MorSiviHavuzu.cs — Boss'un yere doktugu mor sivi; sure sonunda yardimci dogurur
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;
using System.Collections;

public class MorSiviHavuzu : MonoBehaviour
{
    [Header("Zamanlama")]
    [Tooltip("Sivi dokuldukten kac saniye sonra yardimci ciksin.")]
    [SerializeField] private float dogumSuresi = 1.6f;
    [Tooltip("Yardimci dogduktan sonra sivinin kaybolma suresi.")]
    [SerializeField] private float kaybolmaSuresi = 0.45f;

    [Header("Gorsel")]
    [SerializeField] private SpriteRenderer siviRenderer;
    [SerializeField] private float nabizHizi = 6f;
    [SerializeField] private float nabizGenligi = 0.08f;

    [Header("Ses (opsiyonel)")]
    [SerializeField] private AudioClip dokulmeSesi;
    [SerializeField] private AudioClip dogumSesi;

    private BossController sahipBoss;
    private EnemyType yardimciTipi;
    private int aktifGun;
    private Vector3 hedefOlcek;

    public void Baslat(int gun, EnemyType tip, BossController boss)
    {
        aktifGun = gun;
        yardimciTipi = tip;
        sahipBoss = boss;

        if (siviRenderer == null) siviRenderer = GetComponentInChildren<SpriteRenderer>();
        hedefOlcek = transform.localScale;

        if (AudioManager.Instance != null && dokulmeSesi != null)
            AudioManager.Instance.PlaySfx(dokulmeSesi);

        StartCoroutine(SiviDongusu());
    }

    private IEnumerator SiviDongusu()
    {
        // 1) Yere yayilma + fokurdama beklemesi
        float t = 0f;
        while (t < dogumSuresi)
        {
            if (IptalEdilmeliMi()) { Temizle(); yield break; }

            t += Time.deltaTime;
            float acilis = Mathf.Clamp01(t / 0.25f);
            float nabiz = 1f + Mathf.Sin(t * nabizHizi) * nabizGenligi;
            transform.localScale = hedefOlcek * acilis * nabiz;
            yield return null;
        }

        if (IptalEdilmeliMi()) { Temizle(); yield break; }

        // 2) Sivinin tam ortasindan yardimciyi dogur
        if (EnemyPool.Instance != null)
        {
            GameObject yardimci = EnemyPool.Instance.Get(yardimciTipi, transform.position);
            if (yardimci != null)
            {
                EnemyController ec = yardimci.GetComponent<EnemyController>();
                if (ec != null) ec.Initialize(aktifGun);

                if (sahipBoss != null) sahipBoss.YardimciKaydet(yardimci);

                if (AudioManager.Instance != null && dogumSesi != null)
                    AudioManager.Instance.PlaySfx(dogumSesi);
            }
        }

        // 3) Sivi yere emilip kaybolur
        Color baslangicRenk = siviRenderer != null ? siviRenderer.color : Color.white;
        float k = 0f;
        while (k < kaybolmaSuresi)
        {
            k += Time.deltaTime;
            float p = Mathf.Clamp01(k / kaybolmaSuresi);
            transform.localScale = Vector3.Lerp(hedefOlcek, Vector3.zero, p);
            if (siviRenderer != null)
            {
                Color c = baslangicRenk;
                c.a = Mathf.Lerp(baslangicRenk.a, 0f, p);
                siviRenderer.color = c;
            }
            yield return null;
        }

        Temizle();
    }

    private bool IptalEdilmeliMi()
    {
        if (GameManager.Instance != null && GameManager.Instance.CurrentPhase != GamePhase.Night)
            return true;
        if (sahipBoss == null || !sahipBoss.IsBossActive)
            return true;
        return false;
    }

    private void Temizle()
    {
        if (sahipBoss != null) sahipBoss.SiviSilindi(this);
        Destroy(gameObject);
    }
}
