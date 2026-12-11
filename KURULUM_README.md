# Madness (Delilik) — Pazartesi PC Master Kurulum Rehberi (v1 + v2 + v2.1 + v3)

Bu rehber, tüm paketlerin (`v1`, `v2`, `v2.1` ve `v3`) Unity Editör'de tek seferde kurulması ve `512x512 -> 2000x2000` (`16x16` tile) kasaba haritasının bağlanması için tek referans belgesidir.

---

## 1. Harita Ölçek Kuralı (`16x16` Tile, `PPU = 16`, `Scale = 1,1,1`)
- **Başlangıç Haritası:** `512×512` px = `32×32` tile (`32×32` Unity birimi).
  - **Ana Yol:** `256×512` px (`16×32` tile).
  - **Kütüphane & Boş Binalar:** `256×256` px (`16×16` tile = `16×16` Unity birimi — mevcut 1.78 br müşteri ve 4 br Afor ile birebir uyumlu!).
- **Maksimum Harita:** `2000×2000` px = `125×125` tile (`125×125` Unity birimi; Unity'nin `2048` doku sınırının altında kalır!).
- **Import Ayarı:** Tüm harita & bina PNG'lerinde `Pixels Per Unit = 16`, `Filter Mode = Point (no filter)`, `Compression = None` (veya yüksek kalite), `Transform Scale = (1, 1, 1)`.

---

## 2. Sahnedeki Yöneticiler (`SampleScene.unity`)
Boş bir `YeniSistemYoneticileri` objesine şu **9 scripti** tek seferde ekle:
1. `EnvanterYoneticisi` (6×4 = 24 slot, maks 25 stack)
2. `HeykelYoneticisi`
3. `MusteriKitapGecmisiYoneticisi`
4. `KaraKitapBildirimYoneticisi`
5. `BinaGecisYoneticisi` *(Gece Tamamen Kütüphane kilidi + iç/dış kamera sınırları)*
6. `ModArsaYoneticisi` *(Modların kendi sprite'lı çoklu katlı evlerini kurar)*
7. `CaddeNpcYoneticisi` *(256×512 yolda başlangıçtan sona yürüyen özel NPC'ler)*
8. `KaptanGulgekTezgahi` *(Müzayede heykelleri + Kara Kitap satıcısı)*
9. `SokakGanimetVeHediyeYoneticisi` *(Sokak ganimeti + Samimiyet > 10 hediye)*
10. `HizliSeyahatYoneticisi` *(Ücretli Egça durakları)*

*(Not: `SistemKoprusuYoneticisi` kendini otomatik kurar, sahneye koymana gerek yok.)*

---

## 3. Hızlı Bağlantı Adımları
1. **Gece Tamamen Kütüphane:** `BinaGecisYoneticisi` içine `kutuphaneGeceDonusNoktasi` olarak kütüphane içindeki zemin kat giriş `Transform`'unu sürükle. Gece olunca oyuncu dışarıdaysa otomatik içeri alınır, dış kapılar kilitlenir ve cadde NPC'leri temizlenir.
2. **Kütüphane Kapıları:** Dışarıdaki `256×256` kütüphane binasının önüne `BinaKapisi` koy → hedef: kütüphane iç mekan cebi (`hedefBinaId = "kutuphane"`). İç mekanın çıkışına `BinaKapisi` koy → hedef: dış kapı önü (`hedefBinaId = "dis_dunya"`, `geceKilitliMi = true`). Arka bahçe kapısı için de aynı şekilde `hedefBinaId = "arka_bahce"`.
3. **Boş Mod Arsaları:** Haritadaki her girilmez ev/dükkan yerine `ModArsaNoktasi` + çocuk obje olarak `BinaKapisi` koy. `arsaId` değerlerini benzersiz ver (`arsa_01`, `arsa_02`, `dukkan_01`...). Mod yüklendiğinde kendi `disSpritePath` ve `katlar[]` görselleriyle otomatik açılır.
4. **Cadde NPC'leri:** `CaddeNpcYoneticisi` içine yolun iki ucundaki `caddeBaslangicA`, `caddeBitisB`, `kutuphaneDisKapiNoktasi`, basit bir `caddeNpcPrefab` (`NavMeshAgent` + `SpriteRenderer` + Trigger `Collider2D`) ve `CustomerData` havuzlarını sürükle. İsteğe bağlı durak noktalarına `RutinDurakNoktasi` ekle.
5. **Kaptan Gulgek Tezgâhı:** `KaptanGulgekTezgahi.heykelTeklifleri` listesine müzayededen getirdiği `heykelId`'leri ve taban fiyatlarını gir.
6. **Sokak Ganimeti & Hızlı Seyahat:** Sokak/arka bahçe köşelerine `SokakGanimetNoktasi` (`ganimetNoktaId` benzersiz, `olasiEsyaIdleri` dolu) ve harita bölgelerine `HizliSeyahatDuragi` (`durakId`, `seyahatUcretiEgca`) koy.
7. **UI Panelleri:** `EnvanterPanelUI` (6×4 `GridLayoutGroup`), `AlternatifOneriPanelUI` (dikey `ScrollRect`), Tür Bazlı Sipariş butonları (`RestockSystem.TryTurBazliSiparis`).

---

## 4. SaveSlot v4 Garantisi
Aşağıdakilerin tamamı 5 kayıt slotuna ayrı ayrı kaydedilir ve "Yeni Oyun"da sıfırlanır:
- Envanter (6×4, maks 25 stack), Heykel Kaideleri, Müşteri Kitap Geçmişi, Kara Kitap Bildirimleri, Günlük Olaylar, Gündüz 2.0 (Samimiyet/PC Arşivi, Afor, Joker Stoğu), Aktif Bina/Kat Konumu, Günlük Toplanan Sokak Ganimetleri, Günlük Hediye Verilen NPC'ler, Açılan Hızlı Seyahat Durakları.
