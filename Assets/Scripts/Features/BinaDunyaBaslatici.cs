using System.Collections;
using UnityEngine;

/// <summary>
/// GameCore Scene'ine eklendiğinde oyun başlangıcında seçilen dış dünya lokasyonunu açar.
/// Scene dosyalarına dokunulmadı; bu bileşeni Core hiyerarşisini hazırlarken ekleyin.
/// </summary>
public sealed class BinaDunyaBaslatici : MonoBehaviour
{
    [Header("İlk lokasyon")]
    [SerializeField] private string ilkSceneAdi = "DisDunya";
    [SerializeField] private string ilkSpawnId = "baslangic";
    [SerializeField] private string ilkBinaId = BinaGecisYoneticisi.DisDunyaId;
    [Tooltip("İlk Scene bir mod AssetBundle'ındaysa mod kimliğini yazın.")]
    [SerializeField] private string modId = "";

    private IEnumerator Start()
    {
        // GameCore içindeki Player/GameManager/SaveSystem Awake ve Start sıralaması tamamlansın.
        yield return null;

        if (string.IsNullOrWhiteSpace(ilkSceneAdi) || string.IsNullOrWhiteSpace(ilkSpawnId))
            yield break;

        BinaSahneGecisServisi servis = BinaSahneGecisServisi.EnsureExists();
        if (!servis.TryStartLocation(ilkSceneAdi, ilkSpawnId, ilkBinaId, modId))
            Debug.LogError("[BinaDunyaBaslatici] İlk lokasyon Scene'i başlatılamadı: " + ilkSceneAdi);
    }
}
