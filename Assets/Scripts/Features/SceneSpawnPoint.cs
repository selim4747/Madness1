using UnityEngine;

/// <summary>
/// Bir Scene içindeki adlandırılmış doğma noktasıdır. Kapılar arası Scene geçişleri
/// Transform referansı yerine bu kararlı ID'yi kullanır.
/// </summary>
public sealed class SceneSpawnPoint : MonoBehaviour
{
    [SerializeField] private string spawnId = "giris";

    public string SpawnId => spawnId;
}
