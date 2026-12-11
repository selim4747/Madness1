// YukariDedektifi.cs — Sadece Unity Editor'de calisan debug yardimcisi (APK'da sessiz)
// NJG Games | Delilik | Unity 6 | UTF-8 with BOM
using UnityEngine;

public class YukariDedektifi : MonoBehaviour
{
#if UNITY_EDITOR
    private Vector3 onceki;
    private Rigidbody2D rb;

    private void Start()
    {
        onceki = transform.position;
        rb = GetComponent<Rigidbody2D>();
    }

    private void LateUpdate()
    {
        Vector3 fark = transform.position - onceki;
        if (Mathf.Abs(fark.y) > 0.001f)
        {
            Vector2 vel = rb != null ? rb.linearVelocity : Vector2.zero;
            Debug.Log($"[DEDEKTIF] Frame:{Time.frameCount} | Y fark:{fark.y:F4} | YeniPos:{transform.position} | Vel:{vel} | Grav:{(rb != null ? rb.gravityScale : -1)}");
        }
        onceki = transform.position;
    }
#endif
}
