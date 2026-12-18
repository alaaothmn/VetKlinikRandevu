# VetKlinik: Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Ders** | Web Programlama, 2026-2027 Güz Dönemi Proje Ödevi |
| **Öğrenci No** | B231210563 |
| **Ad Soyad** | Alaa Othman |
| **Ders Grubu** | 1. Öğretim B Grubu |
| **GitHub** | https://github.com/alaaothmn/VetKlinikRandevu |

## Projeyi Tanıtma

VetKlinik, tek bir veteriner kliniği için geliştirilmiş bir randevu ve hasta takip sistemidir. Hayvan sahipleri üye olup evcil hayvanlarını ve aşı kayıtlarını yönetir, uygun veterinerden uygun saate randevu alır. Veterinerler ve yönetici randevuları onaylar ya da reddeder, tamamlanan randevulara muayene notu girer.

**Teknolojiler:** ASP.NET Core MVC (.NET 10), Entity Framework Core 10 (Code First + Migrations), SQLite, ASP.NET Core Identity, Bootstrap 5, jQuery + jQuery Validation, REST API (Bearer token), MCP sunucusu (`ModelContextProtocol.AspNetCore`).

### Roller

| Rol | Yetkiler |
|---|---|
| **Admin** | Klinik, hizmet, veteriner, evcil hayvan, aşı ve randevu yönetimi; randevu onay/red; raporlar |
| **Veteriner** | Kendi müsaitliğini yönetme; kendisine ait randevuları onaylama/reddetme/tamamlama; muayene notu; hayvanların aşı kayıtları |
| **Üye (hayvan sahibi)** | Kendi hayvanlarını ve aşılarını yönetme; randevu alma, görüntüleme, iptal etme |

Bir kullanıcı başkasının hayvanına, aşısına veya randevusuna adres çubuğunda `id` değiştirerek erişemez (erişim denemesi 404 döner).

### Öne çıkan iş kuralları

- Randevu çakışması **hizmet süresi dahil** hesaplanır (15 dakikalık slotlar). Yalnızca *Bekliyor* ve *Onaylandı* randevular saati kapatır.
- Randevu en fazla 60 gün sonrasına alınabilir, geçmişe alınamaz.
- Randevuda hizmet adı, süre ve ücret randevu anındaki değerleriyle saklanır.
- Fotoğraf yüklemede uzantı ve dosya imzası (magic bytes) kontrol edilir, en fazla 2 MB, dosya adı GUID olarak yeniden üretilir.
- Web, REST API ve MCP aynı **servis katmanını** (`RandevuService`, `AsiService`) kullanır; iş kuralları tek yerdedir.
- Doğrulama hem istemci (jQuery Validation) hem sunucu (DataAnnotations / `IValidatableObject`) tarafındadır.

## Kurulum ve Çalıştırma

Gereksinimler: .NET 10 SDK (Visual Studio 2026 veya `dotnet` CLI).

```bash
git clone https://github.com/alaaothmn/VetKlinikRandevu.git
cd VetKlinikRandevu/VetKlinik
dotnet run --launch-profile https
```

Uygulama açılışta SQLite veritabanını (`vetklinik.db`) migration ile kendisi oluşturur ve örnek verileri yükler. Adres: `https://localhost:7217`

Bağlantı dizesinde parola yoktur (SQLite yerel dosyasıdır). Depoda API anahtarı ya da imza anahtarı bulunmaz; Bearer token'lar ASP.NET Core Data Protection ile üretilir.

### Demo hesaplar

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | b231210563@sakarya.edu.tr | sau |
| Veteriner | veteriner@vetklinik.com | vet123 |
| Üye | uye@vetklinik.com | uye123 |

> Bu şifreler yalnızca yerel demo verisidir. Admin şifresi ödev gereği `sau`'dur.

## ER Diyagramı

```mermaid
erDiagram
    ApplicationUser ||--o| Veteriner : "profili"
    ApplicationUser ||--o{ EvcilHayvan : "sahibi"
    EvcilHayvan ||--o{ AsiKaydi : "aşı geçmişi"
    EvcilHayvan ||--o{ Randevu : "randevuları"
    Veteriner ||--o{ Randevu : "randevuları"
    Hizmet ||--o{ Randevu : "hizmeti"
    Veteriner ||--o{ Musaitlik : "haftalık müsaitlik"
    Veteriner }o--o{ Hizmet : "verebildiği hizmetler"
    Veteriner }o--o{ UzmanlikAlani : "uzmanlık alanları"
    Randevu ||--o| MuayeneNotu : "muayene notu"

    ApplicationUser {
        string Id PK
        string Email
        string AdSoyad
    }
    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
        time AcilisSaati
        time KapanisSaati
    }
    Hizmet {
        int Id PK
        string Ad
        int SureDakika
        decimal Ucret
        bool Aktif
    }
    UzmanlikAlani {
        int Id PK
        string Ad
    }
    Veteriner {
        int Id PK
        string ApplicationUserId FK
        string Aciklama
        bool Aktif
    }
    Musaitlik {
        int Id PK
        int VeterinerId FK
        int Gun
        time BaslangicSaati
        time BitisSaati
    }
    EvcilHayvan {
        int Id PK
        string SahipId FK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
        string FotografYolu
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime BaslangicZamani
        datetime BitisZamani
        int SureDakika
        decimal Ucret
        int Durum
    }
    MuayeneNotu {
        int Id PK
        int RandevuId FK
        string Metin
    }
```

Randevu durumları: **Bekliyor → Onaylandı / Reddedildi → Tamamlandı**; üye veya yönetici *İptal* edebilir.

## Ekran Görüntüleri

### Genel
![Ana sayfa](docs/img/01-ana-sayfa.png)
![Giriş](docs/img/02-giris.png)
![Kayıt](docs/img/03-kayit.png)

### Admin
![Yönetim paneli](docs/img/04-yonetim-paneli.png)
![Klinik](docs/img/05-klinik.png)
![Hizmetler](docs/img/06-hizmetler.png)
![Veterinerler](docs/img/07-veterinerler.png)
![Randevular (admin)](docs/img/08-randevular-admin.png)
![Raporlar (REST API ile)](docs/img/21-raporlar.png)
![Raporlar: API isteği 200](docs/img/22-raporlar-api.png)

### Veteriner
![Müsaitlikler](docs/img/09-musaitlikler.png)
![Randevu onay](docs/img/10-randevu-onay.png)
![Muayene notu](docs/img/11-muayene-notu.png)

### Üye
![Hayvanlarım](docs/img/12-hayvanlarim.png)
![Hayvan detay ve aşılar](docs/img/13-hayvan-detay.png)
![Randevu al](docs/img/14-randevu-al.png)
![Randevularım](docs/img/15-randevularim.png)

## REST API

Taban adres: `https://localhost:7217`. Yanıtlar DTO döndürür; hatalar `ProblemDetails` biçimindedir. Durum kodları: **200** başarılı, **201** oluşturuldu, **400** geçersiz istek, **401** kimlik doğrulama yok, **403** yetkisiz, **404** bulunamadı, **409** çakışma.

Kimlik doğrulama: `POST /api/auth/login` ile alınan Bearer token, `Authorization: Bearer <token>` başlığında gönderilir (1 saat geçerli). Ek olarak `GET /api/raporlar/hizmet-ozeti` ucu, web arayüzündeki oturum çerezini de kabul eder; Raporlar sayfası bu şekilde API'yi çağırır.

| Yöntem | Uç | Açıklama | Rol |
|---|---|---|---|
| POST | `/api/auth/login` | Giriş, token döner | Herkes |
| GET | `/api/auth/ben` | Giriş yapan kullanıcı bilgisi | Giriş yapmış |
| GET | `/api/veterinerler?uzmanlik=&ad=&hizmetId=` | Veteriner listesi, LINQ ile filtreleme | Giriş yapmış |
| GET | `/api/veterinerler/{id}` | Veteriner detayı | Giriş yapmış |
| GET | `/api/uygun-saatler?hizmetId=&tarih=yyyy-MM-dd` | Seçilen hizmet ve tarih için uygun hekim/saatler | Giriş yapmış |
| GET | `/api/randevular?durum=` | Kullanıcının görebildiği randevular | Giriş yapmış |
| GET | `/api/randevular/{id}` | Randevu detayı | Giriş yapmış |
| POST | `/api/randevular` | Randevu oluşturur (201) | Üye |
| POST | `/api/randevular/{id}/onayla` | Onaylar | Admin, ilgili veteriner |
| POST | `/api/randevular/{id}/reddet` | Reddeder | Admin, ilgili veteriner |
| POST | `/api/randevular/{id}/iptal` | İptal eder | Sahip, Admin |
| POST | `/api/randevular/{id}/tamamla` | Tamamlar, muayene notu alır | Admin, ilgili veteriner |
| PUT | `/api/randevular/{id}/muayene-notu` | Muayene notunu günceller | Admin, ilgili veteriner |
| GET | `/api/hayvanlar/{id}/asi-takvimi` | Hayvanın aşı geçmişi ve yaklaşan aşıları | Sahip, Admin, Veteriner |
| GET | `/api/raporlar/hizmet-ozeti?baslangic=&bitis=` | Hizmete göre randevu sayısı ve ciro | Admin |

Örnek isteklerin tamamı `VetKlinik/VetKlinik.http` dosyasındadır (Visual Studio'da doğrudan çalıştırılabilir).

### Örnek: Giriş

```http
POST /api/auth/login
Content-Type: application/json

{ "email": "uye@vetklinik.com", "sifre": "uye123" }
```
```json
{ "tokenType": "Bearer", "accessToken": "<token>", "expiresIn": 3600, "refreshToken": "<token>" }
```

### Örnek: Hizmet raporu (LINQ ile gruplama, yalnızca Admin)

```http
GET /api/raporlar/hizmet-ozeti
Authorization: Bearer <admin token>
```
```json
{
  "toplamCiro": 1700.00,
  "hizmetler": [
    { "hizmetAdi": "Diş Temizliği", "toplamRandevu": 1, "tamamlananRandevu": 1, "ciro": 1200.00 },
    { "hizmetAdi": "Muayene", "toplamRandevu": 5, "tamamlananRandevu": 1, "ciro": 500.00 }
  ]
}
```
Ciro yalnızca *Tamamlandı* durumundaki randevuların ücretlerinden hesaplanır.

### Örnek: Hata yanıtları

- Token olmadan korumalı uç → **401**
- Üye token'ıyla `GET /api/raporlar/hizmet-ozeti` → **403**
- Başkasının randevusu veya hayvanı → **404**
- Dolu saate randevu → **409** (`ProblemDetails`, çakışma açıklaması)

## MCP Sunucusu

MCP ucu `https://localhost:7217/mcp` (Streamable HTTP) adresindedir ve Bearer token ile korunur; token'sız istek **401** döner. Araçlar yalnızca giriş yapan kullanıcının verisiyle çalışır ve REST API ile aynı servis katmanını kullanır.

| Araç | Açıklama | Tür |
|---|---|---|
| `hayvanlarim` | Kullanıcının kendi evcil hayvanlarını listeler | Okuma |
| `uygun_saatler(hizmetId, tarih)` | Seçilen hizmet ve tarih için uygun hekim ve saatler | Okuma |
| `asi_takvimi(hayvanAdi)` | Hayvanın aşı geçmişi ve yaklaşan aşıları | Okuma |
| `randevularim` | Kullanıcının randevuları | Okuma |
| `randevu_olustur(evcilHayvanId, hizmetId, veterinerId, tarih, saat)` | Randevu oluşturur | **Yazan** |

### MCP Inspector ile test

1. `npx @modelcontextprotocol/inspector` ile Inspector'ı başlatın.
2. Transport: `streamable-http`, URL: `https://localhost:7217/mcp`.
3. Ayarlar → Custom Headers: `Authorization: Bearer <token>` (token `POST /api/auth/login` ile alınır).
4. Bağlanın, **Tools** sekmesinden araçları çalıştırın.

![MCP bağlantı](docs/img/16-mcp-baglanti.png)
![MCP araç listesi](docs/img/17-mcp-araclar.png)
![MCP hayvanlarim](docs/img/18-mcp-hayvanlarim.png)
![MCP randevu_olustur](docs/img/19-mcp-randevu-olustur.png)
![MCP çakışma hatası](docs/img/20-mcp-cakisma.png)

## Notlar

- Yüklenen fotoğraflar (`wwwroot/uploads`) ve SQLite dosyası (`vetklinik.db`) depoya dahil değildir; ilk çalıştırmada veritabanı otomatik oluşur.
- Eş zamanlı randevu alımında çakışmayı önlemek için süreç içi kilit (`SemaphoreSlim`) kullanılır; tek sunucu örneği için yeterlidir.
