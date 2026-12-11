# Madness — NPC Bilgi, Dinamik Samimiyet ve PC Müşteri Arşivi Paketi

Her MonoBehaviour ve ScriptableObject kendi adıyla birebir eşleşen ayrı `.cs` dosyasında hazırlanmıştır (Unity dosya adı hatası çıkarmaz).

## Paket İçeriği (`Assets/Scripts/NPCBilgi/`)

1. **`NPCBilgiProfili.cs`** — `Create > Delilik > NPC Bilgi Profili` ile her NPC için bir kart oluşturursun.
   - `baslangicMaxSamimiyet`: Sıradan `25`, Saek `40`, Feil `60`, ana karakterler `100`.
   - `tavanGenislemeKurallari`: Örn. Feil için `tetiklenmeGunu = 48`, `yeniMaxSamimiyet = 250`.
   - `siraliOlaylar`: 10 sıralı olay (her bloktaki tüm satırlar sırayla oynar, tek 1 günlük hak sayılır ve PC'ye bilgi açar).
   - `secimliOlaylar`: Oyun boyunca 1 kez ve belli samimiyet puanında tetiklenen seçimli anlar (örn. Afor: *"Ne giyeyim?"*).
   - `genelSohbetler`: 5 genel sohbet (samimiyet yetmezse veya olaylar biterse devreye girer).
   - `sikilmaCumlesi`: O gün 1 konuşma hakkı dolduysa gösterilir.
2. **`SamimiyetYoneticisi.cs`** — 150 günlük zor samimiyet dengesi:
   - Üst üste 2 gün konuşma: `+1`
   - Normal dedikodu: `+1` | Güzel / iyi paketlenmiş dedikodu: `+3` | Kışkırtıcı dedikodu: `-2`
   - Joker kitap: `+3` | Özel kitap: `+5` | İlerideki gizem/envanter eşyası: `GizemVeyaEsyaPuaniEkle(+5/+10)`
   - 7 gün üst üste konuşulmazsa günde `-1` soğuma.
3. **`NPCBilgiYoneticisi.cs`** — Günlük 1 hak kuralını, sıralı olayları, tek seferlik seçimli olayları, çapraz NPC bilgi açmayı (Uzaylı Ailesi gizemi dahil) ve Gerçek Kimlik çözümünü yönetir.
4. **`OzelKitapSaticisi.cs`** — Oyuncunun Egca ile Özel Kitap ve Joker Kitap alabileceği satıcı altyapısı.
5. **`PCMusteriArsiviUI.cs` & `PCMusteriSatirUI.cs`** — Stardew Valley sosyal sekmesi mantığında PC uygulaması:
   - Sol `ScrollRect`: Oyundaki tüm NPC'ler başta kilitli (`???`) listelenir; en yüksek samimiyetli NPC otomatik en üste çıkar.
   - Sağ `ScrollRect`: Seçili NPC'nin mesleği, lakabı, akrabaları, kitap alışkanlıkları, olayları, sırları ve Gerçek Kimliği kaydırılabilir panelde görünür.

## Unity'de 3 Dakikalık Kurulum

1. Zip'i proje köküne aç (`Assets/Scripts/NPCBilgi/` klasörü oluşur).
2. Sahnedeki yönetici objesine **`SamimiyetYoneticisi`**, **`NPCBilgiYoneticisi`** ve **`OzelKitapSaticisi`** bileşenlerini ekle.
3. Her NPC için `Create > Delilik > NPC Bilgi Profili` oluşturup `NPCBilgiYoneticisi -> Tum Profiller` listesine sürükle.
4. PC arayüzünde sol tarafa bir `ScrollRect` (içine `PCMusteriSatirUI` prefabı), sağ tarafa kaydırılabilir bir `ScrollRect` (içine `TMP_Text` + `ContentSizeFitter`) koyup **`PCMusteriArsiviUI`** alanlarına bağla.
