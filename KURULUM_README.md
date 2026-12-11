# Madness (Delilik) — Pazartesi PC Kurulum & Harita Hazırlık Rehberi

Bu rehber, telefondan hazırlanan **v1 (Kod Düzeltme)**, **v2 (Yeni Sistemler)** ve **v2.1 (Kasa & Müşteri Tam Yaması)** paketlerinin Unity Editör (PC) tarafındaki son bağlantı adımlarını ve 6x harita / modlanabilir boş bina hazırlık kurallarını içerir.

---

## 1. Repoda Yüklü Olması Gereken Paketler (Kontrol Listesi)
- [x] `Madness_Kod_Duzeltme_Paketi.zip` → `Assets/` (18 C# düzeltmesi + `ModRuntime -> ModExpandedLoader` köprüsü)
- [x] `Madness_Sistem_Paketi_v2.zip` → `Assets/` (Envanter 6x4, Heykel Kaideleri, Kitap Takibi, Dinamik Mod Türleri, Kara Kitap Bildirimi, Sistem Köprüsü, SaveSlot v3)
- [ ] `Madness_Kasa_Musteri_Yamasi_v2_1.zip` → `Assets/` (`CounterController.cs` + `CustomerController.cs` tam uyumlu sürümler + Afor `ServeNextCustomer`)
- [ ] `Assets/Scripts/BlackBookDealerNpc.cs` → `.meta` dosyasıyla birlikte `BlackBookDealerNPC.cs` adına çekildi mi?
- [ ] Drive'da kalmış olan eski `MahalleBinaSistemi.cs` repoda **yok** (sadece bölünmüş `MahalleBinaYoneticisi.cs` ve `MahalleBinaNoktasi.cs` var).

---

## 2. Pazartesi Unity Editör Kurulumu (Yaklaşık 15–20 Dakika)

### Adım A — Sahne Yöneticilerini Ekle (2 dk)
`SampleScene.unity` içinde boş bir GameObject oluştur (örnek ad: `YeniSistemYoneticileri`) ve şu **4 bileşeni** ekle:
1. `EnvanterYoneticisi`
2. `HeykelYoneticisi`
3. `MusteriKitapGecmisiYoneticisi`
4. `KaraKitapBildirimYoneticisi`

> **Not:** `SistemKoprusuYoneticisi` kendini `[RuntimeInitializeOnLoadMethod]` ile otomatik kurar, sahneye elle koymana gerek yok.

### Adım B — 6x4 (24 Slot) Envanter Paneli (4 dk)
1. Canvas altında yeni bir panel oluştur (`EnvanterPanel`), kapatma butonu ekle.
2. İçine `SlotAlani` objesi koy ve **`GridLayoutGroup`** bileşeni ekle (kod otomatik `FixedColumnCount = 6` yapacak, 24 slotu 6x4 dizecek).
3. Basit bir `EnvanterSlot.prefab` oluştur:
   - Kök obje: `Image` (slot çerçevesi) + `Button`
   - Çocuk 1: `Image` (eşya ikonu — kod `imgler[1]` olarak bunu kullanır)
   - Çocuk 2: `TextMeshProUGUI` (stack adedi — maks 25)
4. Panel yöneticisine `EnvanterPanelUI` ekle ve alanları bağla (`root`, `closeButton`, `gridLayout`, `slotPrefab`, opsiyonel detay yazıları + `kullanButonu`).

### Adım C — Heykel Kaideleri & İlk Heykeller (5 dk)
1. Dükkanda raf koyar gibi 3–5 noktaya boş obje koy ve **`HeykelKaidesi`** ekle:
   - Her birine benzersiz `kaideId` ver: `kaide_01`, `kaide_02`, `kaide_03`...
   - `acilisFiyati` ayarla (ör. 450, 750, 1200).
   - İçine görsel kök objesini (`kaideGorselKoku`) ve heykelin çizileceği `SpriteRenderer`'ı (`heykelRenderer`) bağla.
2. `Assets/Resources/Heykeller/` klasöründe sağ tık → **`Delilik > Heykel Verisi`** ile ilk heykelleri oluştur (`bonusTipi`: SatisFiyatiYuzde, MusteriSabriYuzde, StokIndirimiYuzde, HirsizYavaslatmaYuzde, GeceHasarYuzde, SamimiyetBonus).
3. Her heykelin karşılığı olarak `Assets/Resources/Esyalar/` içine **`Delilik > Envanter Esyasi`** oluştur (`kategori = Heykel`, `bagliHeykelId` = heykelin `heykelId` değeri, `esyaId` aynı olsun).

### Adım D — Kasada "Başka Kitap Öner" Paneli (3 dk)
1. Canvas altında `AlternatifOneriPanel` oluştur (başlangıçta pasif).
2. İçine: başlık `TMP_Text`, dikey `ScrollRect` (`Content` üzerinde `VerticalLayoutGroup`), `Vazgec` butonu ve tek satırlık `Button + TMP_Text` prefabı (`kitapSatirPrefab`) koy.
3. `AlternatifOneriPanelUI` bileşenini ekleyip alanları bağla.
4. `CounterController` artık müşteri eli boş gelince otomatik bu paneli açacak (panel sahnede yoksa eski davranışla müşteriyi nazikçe uğurlar, oyun bozulmaz).

### Adım E — Tür Bazlı Stok Siparişi & Lokalizasyon (4 dk)
1. Mevcut stok yenileme / market paneline tür bazlı sipariş butonları koy ve `OnClick` olayını `RestockSystem.TryTurBazliSiparis(string turId, int adet)` ile bağla (ör. `"Bilim"`, `"Felsefe"`, `"Roman"`).
2. `LocalizationManager` sahne objesine `tr.csv` ve `en.csv` dosyalarını sürükle.
3. Boş `Cutscene1.mp4` (1.9 KB) dosyasını gerçek video ile değiştir.

---

## 3. Hafta Sonu 6x Harita & Modlanabilir Boş Bina Hazırlık Kuralları

Haritayı 6 katına çıkarırken sonradan başın ağrımasın diye uyulacak altın kurallar:
- **Sabit Bina ID İsimlendirmesi:** Her boş/girilmez ev veya dükkan slotuna şimdiden standart ID ver:
  - `ev_kuzey_01`, `ev_kuzey_02`, `dukkan_meydan_01`, `dukkan_meydan_02`, `arsa_dogu_01`...
- **Kapı Önü Etkileşim Noktası:** Her binanın kapı önüne 1 adet Trigger `Collider2D` + 1 adet dış tabela `SpriteRenderer` + 1 adet ışınlanma/giriş noktası (`Transform`) bırak. Mod yoksa kilitli/girilmez kalır, mod sahiplenince kapı otomatik açılır.
- **Kamera Sınırları:** Haritanın yeni sol-alt (`minBounds`) ve sağ-üst (`maxBounds`) koordinatlarını not al; `CameraFollow.SetBounds()` değerini güncelle.
- **NavMesh Sürekliliği:** 6x haritada yolların, kaldırımların ve kapı önlerinin kesintisiz tek NavMesh yüzeyi olmasına dikkat et.

---

## 4. Kayıt Sistemi Notu (SaveData v3)
Aşağıdaki sistemlerin **tamamı** artık 5 kayıt slotuna ayrı ayrı kaydedilir ve "Yeni Oyun"da sıfırlanır:
- Envanter (6x4 = 24 slot, maks 25 stack)
- Heykel Kaideleri (açık/kapalı durumu + yerleştirilen heykel)
- Müşteri Kitap Geçmişi (kim hangi `bookId`'yi aldı)
- Kara Kitap Bildirimleri (bildirilen gün, geliş günü, görünmeme süresi)
- Günlük Olaylar (aktif olay, trend türü + mod türleri, yarına planlanan olay)
- Gündüz 2.0 (Samimiyet/PC Arşivi, Afor İşe Alma & Kademe, Özel Satıcı Joker Stoğu)
