# Müşteri Sistemi Bağlantıları (V2.1)

Bu paket 4 mevcut scripti yeni **V2 Samimiyet/Bilgi** ve **3 Tavırlı Dedikodu** sistemine doğrudan bağlar:

1. `Assets/Scripts/MusteriSohbetRadari.cs`
   - V2 `NPCBilgiData` kartı olan müşterilerde otomatik **Sıralı Olay** (çoklu satır = 1 hak), **Tek Seferlik Seçimli An**, **Genel Sohbet** ve **Kişiye Özel Sıkılma** akışını çalıştırır.
   - V2 kartı olmayan eski NPC'lerde eski `ozelDiyaloglar` sistemine sorunsuz düşer.
   - Dedikodu paylaşırken **3 Tavır** (Olduğu Gibi `+1` / Yumuşat `+3` / Kışkırt) ekranını açar.

2. `Assets/Scripts/BahceSohbetRadari.cs`
   - Bahçe sohbetinde dedikodu paylaşımına da **3 Tavır** ekranını bağlar.
   - V2 kartı olan müşterilerde bahçe tıklamalarının eski `+5` puanını basmasını engelleyip 150 günlük zor dengeyi korur.

3. `Assets/Scripts/DedikoduYoneticisi.cs`
   - Dedikodu öğrenme/paylaşma puanlarını `SamimiyetVeBilgiYoneticisi`'ne (`+1`, `+3`, `-3`) otomatik aktarır.

4. `Assets/Scripts/CounterController.cs`
   - Kasada **Joker Kitap** satıldığında `+3 Samimiyet`, **Kişiye Özel Kitap** satıldığında `+5 Samimiyet` verir (ve özel kitapta ödeme çarpanı kesintisi yapmaz).

## Son 1 Ufak Dokunuş: `CustomerController.cs` (Küs NPC Filtresi)
`CustomerController.cs` içinde `Awake()` metodunda `GeciciHikayeKonuguYoneticisi` bloğunun hemen altına şu 5 satırı ekle ki kışkırtıp küstürdüğün müşteri gerçekten birkaç gün dükkâna gelmesin:

```csharp
if (DedikoduYoneticisi.Instance != null && bugunUygunlar.Count > 1)
{
    List<NPCKimligi> kusOlmayanlar = bugunUygunlar.FindAll(k => k != null && !DedikoduYoneticisi.Instance.MusteriKusMu(k.musteriIsmi));
    if (kusOlmayanlar.Count > 0) bugunUygunlar = kusOlmayanlar;
}
```
