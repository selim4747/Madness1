using UnityEngine;

/// <summary>
/// Core kamera her lokasyonda kullanılacaksa bu bileşeni lokasyon Scene'ine ekleyin.
/// Sınırlar kapalıysa kamera o Scene'de oyuncuyu sınırlamadan takip eder.
/// </summary>
public sealed class SceneCameraBounds : MonoBehaviour
{
    [SerializeField] private bool useBounds = false;
    [SerializeField] private Vector2 minBounds = new Vector2(-20f, -20f);
    [SerializeField] private Vector2 maxBounds = new Vector2(20f, 20f);

    public bool UseBounds => useBounds;
    public Vector2 MinBounds => minBounds;
    public Vector2 MaxBounds => maxBounds;
}
