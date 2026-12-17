# Halı Saha Otomasyonu

Nesne Tabanlı Programlama dönem projesi: bir halı saha işletmesinin rezervasyon, müşteri, saha, kantin/ekipman, ödeme ve
raporlama işlerini yöneten **C# Windows Forms** masaüstü uygulaması. Arayüzün tamamı **DevExpress WinForms** ile yapılmıştır.

## Özellikler

| Modül | Açıklama |
|---|---|
| Panel | KPI kartları, haftalık gelir/doluluk grafikleri, bugünün rezervasyonları (ChartControl, GridControl) |
| Rezervasyon takvimi | Saha bazlı gün/hafta/zaman çizelgesi; boş hücreye çift tık ile yeni rezervasyon, sürükle-bırak ile saat/saha değiştirme (SchedulerControl) |
| Rezervasyon listesi | Tarih ve durum filtresi, onay/iptal/tamamlama, silme, Excel çıktısı ve yazdırma |
| Müşteriler / Sahalar / Kantin | Tam CRUD, doğrulama (DXValidationProvider), düşük stok uyarısı, stok girişi |
| Ödemeler | Rezervasyona bağlı kısmi ödemeler, kalan tutar takibi |
| Raporlar | Gelir, saha doluluğu, en iyi müşteriler; Excel/PDF/yazdırma; XtraReport ile rezervasyon raporu |
| Akıllı asistan (yapay zeka) | İşletme verisi üzerinden soru-cevap ve müşteri mesajı taslağı; yerel **Ollama** ile çalışır |

İş kuralları: aynı sahada çakışan rezervasyon engellenir; fiyat saha türüne, saate (gündüz/yoğun), hafta sonuna ve müşteri
tipine göre otomatik hesaplanır (Strategy deseni); stok yetersizse ürün eklenemez.

## Teknolojiler

- .NET 10, C# 14, Windows Forms
- **DevExpress WinForms 26.1** (Ribbon, Accordion, Grid, Scheduler, Charts, LayoutControl, Reporting, validation, skin/tema)
- Entity Framework Core 10 + SQLite (Access kullanılmıyor)
- Microsoft.Extensions.DependencyInjection
- xUnit (birim testleri)

## Çalıştırma

Gereksinimler: Windows, .NET 10 SDK, DevExpress WinForms bileşenleri (yerel NuGet kaynağı olarak kurulu olmalı).

```powershell
dotnet build HaliSaha.slnx
dotnet run --project src/HaliSaha.App
dotnet test
```

İlk çalıştırmada `halisaha.db` otomatik oluşturulur ve örnek veri (sahalar, ürünler, müşteriler, rezervasyonlar) yüklenir.
Başka bir veritabanı yolu için: `HaliSaha.App.exe --db=C:\yol\ornek.db`.

### DevExpress deneme sürümü hakkında

Bu proje DevExpress bileşenlerini kullanır. Geliştirme makinesindeki DevExpress deneme lisansı sona erdiğinde uygulama çalışmaya
devam eder, ancak derleme sırasında `DX1000` uyarısı verilir ve çalışırken deneme/filigran uyarısı görüntülenebilir. Bu, projenin
işlevini etkilemez. Kaynak koduna lisans anahtarı veya lisans verisi eklenmemiştir.

### Yapay zeka (Ollama)

Yapay zeka özelliği ücretsiz ve anahtarsızdır; API anahtarı veya ücretli servis kullanılmaz.

1. [ollama.com](https://ollama.com) üzerinden Ollama'yı kurun.
2. Bir model indirin: `ollama pull llama3.2`
3. Uygulamada **Ayarlar** düğmesinden adres (varsayılan `http://localhost:11434`) ve model adını gerekirse değiştirin.

Ollama çalışmıyorsa uygulama diğer tüm modüllerle normal çalışır; yalnızca asistan ekranında anlaşılır bir uyarı gösterir.
Gizlilik için modele telefon ve e-posta gönderilmez, müşteri adları kısaltılarak iletilir (`AiBaglamOlusturucu`).
Ayarlar uygulama klasöründeki `ayarlar.json` dosyasında tutulur ve `.gitignore` ile repoya girmez.

## Mimari (katmanlı)

```
HaliSaha.App   (DevExpress arayüzü: formlar, görünümler, raporlar)
      │  kullanır
HaliSaha.Data  (EF Core DbContext, depo/UnitOfWork, tohum veri)
      │  uygular
HaliSaha.Core  (varlıklar, iş kuralları, fiyatlama, servisler, arayüzler, istisnalar)
HaliSaha.Tests (xUnit: fiyatlama, rezervasyon kuralları, raporlar)
```

`Core` hiçbir katmana bağımlı değildir; `Data` ve `App` ona bağlanır. Servisler arayüzler (`IUnitOfWorkFactory`, `IAiAsistan`,
`IFiyatKurali`) üzerinden çalışır, bağımlılıklar `Program.cs` içinde DI ile bağlanır.

## Nesne yönelimli tasarım haritası

| Kavram | Nerede |
|---|---|
| Soyut sınıf, kalıtım | `BaseEntity`; `Saha` → `AcikSaha` / `KapaliSaha`; `HaliSahaException` hiyerarşisi; `VarlikServisi<T>`; `KayitListesiView<T>`, `KayitFormTemeli` |
| Çok biçimlilik | `Saha.TurCarpani`, `IFiyatKurali` kuralları, `IGorunum` sayfaları |
| Kapsülleme | Doğrulamalı özellikler (`Musteri.Telefon`, `Urun.Stok`), hesaplanan `Rezervasyon.KalanTutar` |
| Arayüzler | `IRepository<T>`, `IUnitOfWork`, `IFiyatKurali`, `IAiAsistan` |
| Generic / koleksiyonlar | `IRepository<T>`, `EfRepository<T>`, `VarlikServisi<T>`, `List`/`Dictionary`/LINQ kullanımı |
| Tasarım desenleri | Strategy (fiyat kuralları), Repository + Unit of Work, Template Method, Factory |
| Hata yönetimi | Özel istisnalar (`RezervasyonCakismaException`, `StokYetersizException` …) ve arayüzde `try/catch` ile kullanıcı dostu mesaj |

## Veritabanı

SQLite + EF Core (Code First, `EnsureCreated`). Tablolar: `Musteriler`, `Sahalar` (TPH: Acik/Kapali), `Rezervasyonlar`,
`RezervasyonKalemleri`, `Urunler`, `Odemeler`.

```
Musteri 1──* Rezervasyon *──1 Saha
Rezervasyon 1──* RezervasyonKalemi *──1 Urun
Rezervasyon 1──* Odeme
```

Telefon, saha adı ve ürün adı üzerinde benzersiz indeks vardır; silme davranışları ilişki bütünlüğünü korur.

## Ekran görüntüsü modu

Rapor/sunum için tüm sayfaların görüntüsünü otomatik almak: 

```powershell
HaliSaha.App.exe --db=C:\gecici\ornek.db --ekran-goruntusu=C:\gecici\goruntuler
```

## Proje yapısı

```
src/HaliSaha.Core    varlıklar, servisler, fiyatlama, arayüzler
src/HaliSaha.Data    EF Core, depo, tohum veri
src/HaliSaha.App     DevExpress arayüzü (Altyapi, Formlar, Gorunumler, Raporlar)
tests/HaliSaha.Tests birim testleri
```
