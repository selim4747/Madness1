# Madness — Gündüz 2.0 Paketi V2 (NPC Bilgi, Samimiyet & PC Arşivi)

Bu paket V1'in (`Gunduz_2_0_Paketi.zip`) üstüne güvenle kurulabilir; her MonoBehaviour kendi dosya adıyla ayrılmıştır.

## Paket İçeriği

| Dosya | Konum | Görevi |
| :--- | :--- | :--- |
| `NPCBilgiData.cs` | `Assets/Scripts/Features/` | Her NPC için ScriptableObject: dinamik samimiyet tavanı (örn. Feil 48. gün 60->250, Saek 40), 10 sıralı olay, 5 genel sohbet, sıkılma cümlesi ve tek seferlik seçimli diyaloglar. |
| `SamimiyetVeBilgiYoneticisi.cs` | `Assets/Scripts/Features/` | 150 günlük zor samimiyet dengesi (2 gün seri +1, normal dedikodu +1, güzel/iyi paket dedikodu +3, Joker +3, Özel +5), günlük 1 konuşma hakkı, Stardew sıralaması ve kayıt. |
| `OzelKitapSaticisi.cs` | `Assets/Scripts/Features/` | Özel kitap ve Joker kitap satan seyyar satıcı yöneticisi. |
| `PCMusteriArsiviUI.cs` | `Assets/Scripts/UI/` | PC'deki yeni Müşteri Arşivi uygulaması: solda samimiyete göre sıralı kilitli/açık `ScrollRect` listesi, sağda kaydırılabilir tam bilgi dosyası. |

## Unity'de Hızlı Kurulum

1. **Yöneticileri Ekle:** Sahnedeki `Gunduz20Yoneticileri` objesine `SamimiyetVeBilgiYoneticisi` ve `OzelKitapSaticisi` ekle.
2. **NPC Kartları Oluştur:** Project penceresinde sağ tık → **Create → Delilik → NPC Bilgi Dosyasi (V2)** ile her NPC (ve iki yeni aile) için dosya açıp `SamimiyetVeBilgiYoneticisi -> Tum Npcler` listesine sürükle.
3. **PC Panelini Bağla:** PC arayüzüne sol `ScrollRect` (liste) + sağ `ScrollRect` (detay metni) koyup `PCMusteriArsiviUI` alanlarına bağla.
