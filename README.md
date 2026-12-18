# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Öğrenci No** | B231200029 |
| **Ad Soyad** | Yiğit Hasleblebici |
| **Ders Grubu** | 1. Öğretim A |
| **GitHub** | [https://github.com/yigith45/WebProje2026] |

Web Programlama dersi 2026-2027 Güz dönemi proje ödevi. ASP.NET Core MVC ile geliştirilmiş, bir veteriner kliniğinin hizmetlerini, hekimlerini, hayvan sahiplerini, evcil hayvanlarını, aşı kayıtlarını ve randevularını yöneten web uygulaması. Uygulama ayrıca REST API sunar ve işlevlerini bir yapay zekâ asistanının çağırabileceği bir **MCP sunucusu** olarak yayınlar.

## İçindekiler

1. [Projenin tanıtımı](#1-projenin-tanıtımı)
2. [Kullanılan teknolojiler](#2-kullanılan-teknolojiler)
3. [Kurulum ve çalıştırma](#3-kurulum-ve-çalıştırma)
4. [Roller ve yetkilendirme](#4-roller-ve-yetkilendirme)
5. [Veritabanı modeli (ER diyagramı)](#5-veritabanı-modeli-er-diyagramı)
6. [Ekran görüntüleri](#6-ekran-görüntüleri)
7. [REST API](#7-rest-api)
8. [MCP sunucusu](#8-mcp-sunucusu)
9. [Mimari ve proje yapısı](#9-mimari-ve-proje-yapısı)

---

## 1. Projenin tanıtımı

Uygulama tek bir veteriner kliniği üzerine kuruludur. Üç rol vardır: **Admin**, **Veteriner** ve **Üye** (hayvan sahibi).

**Admin**
- Klinik bilgilerini ve gün gün çalışma saatlerini yönetir.
- Hizmetleri (muayene, aşı, kısırlaştırma, diş temizliği, tıraş ve bakım) süre ve ücretiyle tanımlar.
- Veteriner hekim ekler; hekimin uzmanlık alanlarını, verebildiği hizmetleri ve haftalık müsaitlik saatlerini belirler.
- Tüm hayvanları ve randevuları görür, randevuları onaylar veya reddeder.

**Veteriner**
- Yalnızca kendi randevularını görür; bekleyen randevuları onaylar veya reddeder.
- Onaylanan randevuya muayene notu girer, randevu böylece "Tamamlandı" olur.
- Kendisiyle randevusu olan hayvanların aşı kayıtlarını görür ve ekleyebilir.

**Üye (hayvan sahibi)**
- Siteye kayıt olur, birden fazla evcil hayvan ekler (tür, ırk, doğum tarihi, kilo, isteğe bağlı fotoğraf).
- Her hayvan için aşı kaydı tutar (aşı adı, yapıldığı tarih, sonraki doz tarihi). Yaklaşan ve geciken aşılar rozetle gösterilir.
- Hayvanı, hizmeti ve uygun hekimi seçerek randevu alır. Randevu "Bekliyor" durumunda oluşur.
- Yalnızca kendi hayvanlarını ve randevularını görebilir.

**Randevu kuralları:** Randevu aşağıdaki koşulların hepsi sağlanıyorsa oluşturulur. Sağlanmıyorsa sistem nedenini açıklar. Hizmet süresi çakışma hesabına dahildir.
- Hekim seçilen hizmeti veriyor olmalı.
- Klinik o saat aralığında açık olmalı.
- Hekimin o gün için tanımlı müsaitlik aralığına denk gelmeli.
- Hekimin başka bir (reddedilmemiş) randevusuyla çakışmamalı.
- Aynı hayvanın aynı saatte başka randevusu olmamalı.
- Geçmiş bir zamana alınamaz.

Randevu oluşturulurken hizmetin süresi ve ücreti randevuya kopyalanır; hizmet fiyatı sonradan değişse de eski randevular etkilenmez.

## 2. Kullanılan teknolojiler

- ASP.NET Core MVC (.NET 10), C#
- SQL Server (LocalDB), Entity Framework Core (Code First, Migration), LINQ
- ASP.NET Core Identity (kayıt, giriş, roller)
- JWT Bearer kimlik doğrulaması (REST API ve MCP için)
- ModelContextProtocol.AspNetCore (resmî MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery, jQuery Validation

## 3. Kurulum ve çalıştırma

**Gereksinimler:** .NET 10 SDK, SQL Server LocalDB (Visual Studio ile birlikte gelir).

```powershell
git clone https://github.com/yigith45/WebProje2026.git
cd WebProje2026
dotnet restore
dotnet run --launch-profile https
```

- Veritabanı (`VetKlinikDb`) uygulama ilk açıldığında migration'lar uygulanarak **otomatik oluşturulur**. İstenirse elle de oluşturulabilir: `dotnet ef database update`
- Başlangıçta roller, admin kullanıcısı, örnek hizmetler, uzmanlıklar ve klinik çalışma saatleri eklenir.
- Admin hesabı: **[ÖĞRENCİ_NUMARASI]@sakarya.edu.tr** / şifre: **sau** (e-posta `appsettings.json` içindeki `Seed:AdminEmail` alanından okunur)
- Veteriner hesabı admin panelinden "Veterinerler > Yeni Veteriner" ile oluşturulur, üyeler "Üye Ol" sayfasından kayıt olur.

**JWT anahtarı (güvenlik):** İmzalama anahtarı depoda tutulmaz, [User Secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets) kullanılır:

```powershell
dotnet user-secrets set "Jwt:Key" "en-az-32-karakterlik-gizli-bir-anahtar"
```

Tanımlanmazsa uygulama her açılışta geçici bir anahtar üretir (yeniden başlatınca eski token'lar geçersiz olur). Bağlantı dizesinde parola yoktur (LocalDB, Windows kimlik doğrulaması).

## 4. Roller ve yetkilendirme

| Rol | Yetkiler |
|---|---|
| **Admin** | Tüm yönetim ekranları, tüm hayvan ve randevular, randevu onay/ret, raporlar |
| **Veteriner** | Kendi randevuları (onay/ret/muayene notu), randevusu olan hayvanların aşı kayıtları |
| **Üye** | Kendi hayvanları, aşıları ve randevuları; randevu alma |

**Başkasının verisine erişim engellenir.** Üye adres çubuğunda id değiştirerek başka bir üyenin hayvanına, aşısına veya randevusuna ulaşamaz. Erişim kuralları tek bir yerde, servis katmanındaki sorgularda uygulanır (`Services/EvcilHayvanService.cs`, `Services/RandevuService.cs`). Yetkisiz istekte **404** döner, böylece kaydın var olup olmadığı da sızdırılmaz. MVC sayfaları, REST API ve MCP aynı servisleri kullandığı için aynı kural üçünde de geçerlidir.

## 5. Veritabanı modeli (ER diyagramı)

```mermaid
erDiagram
    ApplicationUser ||--o{ EvcilHayvan : "sahibi"
    ApplicationUser ||--o| Veteriner : "giriş hesabı"
    Klinik ||--o{ KlinikCalismaSaati : "çalışma saatleri"
    Veteriner }o--o{ Hizmet : "verebildiği hizmetler"
    Veteriner }o--o{ Uzmanlik : "uzmanlıkları"
    Veteriner ||--o{ MusaitlikSaati : "müsaitlik"
    EvcilHayvan ||--o{ AsiKaydi : "aşıları"
    EvcilHayvan ||--o{ Randevu : "randevuları"
    Hizmet ||--o{ Randevu : "hizmet"
    Veteriner ||--o{ Randevu : "hekim"

    ApplicationUser {
        string Id PK
        string AdSoyad
        string Email
    }
    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
    }
    KlinikCalismaSaati {
        int Id PK
        int KlinikId FK
        int Gun
        time Acilis
        time Kapanis
    }
    Hizmet {
        int Id PK
        string Ad
        int SureDakika
        decimal Ucret
    }
    Uzmanlik {
        int Id PK
        string Ad
    }
    Veteriner {
        int Id PK
        string AdSoyad
        string KullaniciId FK
    }
    MusaitlikSaati {
        int Id PK
        int VeterinerId FK
        int Gun
        time Baslangic
        time Bitis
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
        date YapilmaTarihi
        date SonrakiDozTarihi
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int HizmetId FK
        int VeterinerId FK
        datetime Baslangic
        int SureDakika
        decimal Ucret
        int Durum
        string MuayeneNotu
    }
```

**Açıklamalar**
- `ApplicationUser`, ASP.NET Core Identity'nin kullanıcı tablosudur (`AspNetUsers`). Roller Identity'nin `AspNetRoles` ve `AspNetUserRoles` tablolarında tutulur.
- `Veteriner` ile `Hizmet` ve `Uzmanlik` arasındaki çoka-çok ilişkiler, EF Core'un otomatik oluşturduğu bağlantı tablolarıyla kurulur.
- `Randevu.Durum`: 0 = Bekliyor, 1 = Onaylandı, 2 = Reddedildi, 3 = Tamamlandı. Randevudaki `SureDakika` ve `Ucret`, randevu anındaki hizmet değerlerinin kopyasıdır.
- Randevusu olan hizmet veya veteriner silinemez (`Restrict`), hayvan silinince aşıları ve randevuları da silinir (`Cascade`).

## 6. Ekran görüntüleri

| Ekran | Görüntü |
|---|---|
| Ana sayfa | <img width="2559" height="1308" alt="anasayfa" src="https://github.com/user-attachments/assets/025f12a4-4411-4788-9521-75cf010863cc" /> |
| Üye ol / giriş | <img width="2559" height="1184" alt="UyeGirisi" src="https://github.com/user-attachments/assets/6d269d4f-50f3-44dc-839d-bd4401c8ce02" /> |
| Yönetim paneli | <img width="2559" height="489" alt="YonetimPaneli" src="https://github.com/user-attachments/assets/62f1a9eb-b595-484d-849b-98e31b4b4df5" /> |
| Hizmetler (CRUD) | <img width="2559" height="880" alt="Hizmetler" src="https://github.com/user-attachments/assets/ae195402-8284-48e5-aec1-34c191acdd5d" /> |
| Veterinerler ve müsaitlik saatleri | <img width="2559" height="629" alt="Veteriner" src="https://github.com/user-attachments/assets/d5d89cf4-cfab-480b-9fe2-dbf219b900e6" /><img width="2559" height="630" alt="vet2" src="https://github.com/user-attachments/assets/338c9210-7da8-42f6-ae20-721731a6e215" />
<img width="2559" height="624" alt="vet1" src="https://github.com/user-attachments/assets/ee3bb842-f6c5-4bd8-9071-136c24e863c9" /> |
| Klinik bilgileri ve çalışma saatleri | <img width="2559" height="1086" alt="Klinik" src="https://github.com/user-attachments/assets/5dc63453-ea5c-428b-b616-02b09d2afc63" /> |
| Evcil hayvan listesi | <img width="2559" height="1065" alt="Hayvan1" src="https://github.com/user-attachments/assets/cf79d33c-0f53-4180-8c83-6b8d47ca633c" /><img width="2559" height="918" alt="Hayvanlar" src="https://github.com/user-attachments/assets/65a50e5c-e1b5-49b7-b4fe-a8ffd49eb3fc" /> |
| Randevu alma (uygun saatler) | <img width="2559" height="644" alt="Randevu" src="https://github.com/user-attachments/assets/08797f39-2ac1-4d03-9024-c1a9d0479a6a" /> |
| Randevu listesi, onay/ret | <img width="2027" height="503" alt="image" src="https://github.com/user-attachments/assets/b6d14496-4c94-47b4-a298-9b1683b3a651" /> |
| Muayene notu girişi | <img width="2559" height="854" alt="image" src="https://github.com/user-attachments/assets/ff9af41b-04e7-483e-84c2-9dfd46ef2a0b" /> |

## 7. REST API

API, `/api/...` altında çalışır, **JWT** ile korunur ve entity yerine **DTO** döndürür. Veritabanı sorguları servis katmanında LINQ ile yapılır. Önce token alınır:

```http
POST /api/auth/token
Content-Type: application/json

{ "email": "b231200029@sakarya.edu.tr", "sifre": "sau" }
```

Dönen `token`, sonraki isteklerde `Authorization: Bearer <token>` başlığıyla gönderilir. Hatalı girişte 401 döner.

| Yöntem | Uç | Açıklama | Yetki | Durum kodları |
|---|---|---|---|---|
| POST | `/api/auth/token` | E-posta ve şifreyle JWT alır | Herkes | 200, 400, 401 |
| GET | `/api/veterinerler?uzmanlik=&hizmetId=` | Veterinerleri listeler (isteğe bağlı LINQ filtreleri) | Giriş yapmış | 200, 401 |
| GET | `/api/veterinerler/{id}` | Tek veteriner | Giriş yapmış | 200, 404 |
| GET | `/api/veterinerler/musait?hizmetId=&tarih=` | Seçilen gün ve hizmet için uygun hekimleri ve saatleri getirir | Giriş yapmış | 200, 400, 404 |
| GET | `/api/hayvanlar` | Kullanıcının erişebildiği hayvanlar | Giriş yapmış | 200 |
| GET | `/api/hayvanlar/{id}` | Tek hayvan | Sahibi / hekim / admin | 200, 404 |
| GET | `/api/hayvanlar/{id}/asilar` | Aşı geçmişi, yaklaşan ve geciken dozlar | Sahibi / hekim / admin | 200, 404 |
| GET | `/api/randevular` | Kullanıcının görebildiği randevular | Giriş yapmış | 200 |
| GET | `/api/randevular/{id}` | Tek randevu | İlgili kullanıcı | 200, 404 |
| POST | `/api/randevular` | "Bekliyor" durumunda randevu oluşturur | Üye, Admin | 201, 400 (neden açıklanır), 404 |
| POST | `/api/randevular/{id}/onayla` | Randevuyu onaylar | Veteriner, Admin | 200, 400, 404 |
| POST | `/api/randevular/{id}/reddet` | Randevuyu reddeder | Veteriner, Admin | 200, 400, 404 |
| DELETE | `/api/randevular/{id}` | Randevuyu siler / iptal eder | Üye, Admin | 204, 400, 404 |
| GET | `/api/raporlar/hizmet-ozeti?baslangic=&bitis=` | Hizmet türüne göre randevu sayısı ve ciro | Yalnızca Admin | 200, 400, 403 |

Rapor: randevu sayısına reddedilen randevular girmez; ciro yalnızca tamamlanan randevuların ücret toplamıdır.

### Örnek istek ve cevap

**İstek**

```http
GET /api/veterinerler HTTP/1.1
Host: localhost:7009
Authorization: Bearer eyJhbGciOiJIUzI1NiIs...
```

**Cevap: 200 OK**

```json
[
  {
    "id": 1,
    "adSoyad": "Kerem Aksoy",
    "uzmanliklar": [
      "Cerrahi",
      "Dermatoloji",
      "Egzotik Hayvan",
      "Küçük Hayvan"
    ],
    "hizmetler": [
      "Kısırlaştırma",
      "Muayene",
      "Tıraş ve Bakım"
    ]
  },
  {
    "id": 2,
    "adSoyad": "Selin Demirtaş",
    "uzmanliklar": [
      "Cerrahi",
      "Dermatoloji",
      "Egzotik Hayvan",
      "Küçük Hayvan"
    ],
    "hizmetler": [
      "Aşı",
      "Diş Temizliği"
    ]
  }
]
```

**İstek:** bir hayvanın aşı geçmişi ve yaklaşan aşıları

```http
GET /api/hayvanlar/1/asilar HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIs...
```

**Cevap: 200 OK** *(şekil örnektir, kendi çıktınla değiştir)*

```json
{
  "hayvanId": 1,
  "hayvanAdi": "Şans",
  "gecmis": [
    {
      "id": 2,
      "asiAdi": "Parazit",
      "yapilmaTarihi": "2026-12-18T00:00:00",
      "sonrakiDozTarihi": "2027-12-18T00:00:00"
    }
  ],
  "yaklasan": [
    {
      "id": 2,
      "asiAdi": "Parazit",
      "yapilmaTarihi": "2026-12-18T00:00:00",
      "sonrakiDozTarihi": "2027-12-18T00:00:00"
    }
  ],
  "geciken": []
}
```

**Hata örneği:** çakışan randevu, `POST /api/randevular` → **400 Bad Request**

```json
{
  "hata": "Kerem Aksoy bu saatte dolu (10:00-10:30 arasında başka bir randevusu var)."
}
```

Test için depodaki `VetKlinik.http` dosyası kullanılabilir (Visual Studio'da isteklerin üstünde "İsteği gönder" bağlantısı çıkar).

| Görüntü | Dosya |
|---|---|
| Token alma | !<img width="1938" height="1009" alt="image" src="https://github.com/user-attachments/assets/c948e857-48e0-4ad2-8375-c7aa2996b226" /> |
| Veteriner listesi | <img width="1942" height="1013" alt="image" src="https://github.com/user-attachments/assets/ecc66409-c9e4-4ddc-bb81-22368b7131ee" /> |
| Uygun hekimler | <img width="1944" height="1012" alt="image" src="https://github.com/user-attachments/assets/4c0f8e7e-aa7b-4703-84e4-9ce684b4469f" /> |
| Aşı geçmişi | !<img width="1943" height="1012" alt="image" src="https://github.com/user-attachments/assets/6fc01758-d99f-4c22-89e5-5665e29fcaa5" /> |
| Hizmet özeti (ciro) | <img width="1942" height="1012" alt="image" src="https://github.com/user-attachments/assets/78cd4a76-a430-4cb6-b323-ec3e2ac7ac2c" /> |

## 8. MCP sunucusu

Uygulama, bir yapay zekâ asistanının çağırabileceği bir **MCP sunucusu** içerir (Streamable HTTP, `https://localhost:7009/mcp`). Uç **JWT ile korunur**: geçerli bir `Authorization: Bearer <token>` başlığı olmadan 401 döner. Araçlar, token'daki kullanıcı adına çalışır ve yalnızca o kullanıcının erişebildiği veriyi döndürür. MCP araçları, MVC sayfaları ve REST API ile **aynı servis katmanını** kullanır; çakışma kontrolü ve yetki kuralları tek yerde yazılıdır.

| Araç | Parametreler | Ne yapar | Tür |
|---|---|---|---|
| `hizmetleri_listele` | - | Klinik hizmetlerini id, süre ve ücretle listeler | Okuma |
| `uygun_saatler` | `hizmetId`, `tarih` | O gün boş olan hekimleri ve başlangıç saatlerini listeler | Okuma |
| `asi_takvimi` | `hayvanAdi` | Hayvanın geçmiş, yaklaşan ve geciken aşılarını döner | Okuma (kullanıcıya özel) |
| `randevu_olustur` | `hayvanAdi`, `hizmetId`, `veterinerId`, `baslangic` | "Bekliyor" durumunda randevu oluşturur, çakışma varsa nedenini açıklar | **Yazma** |
| `randevularim` | - | Kullanıcının görebildiği randevuları listeler | Okuma (kullanıcıya özel) |

Örnek senaryo: hayvan sahibi bir yapay zekâ asistanına "Pamuk'un bir sonraki aşısı ne zaman?" diye sorduğunda asistan `asi_takvimi` aracını `hayvanAdi: "Pamuk"` ile çağırır ve cevabı doğrudan bu uygulamadan alır.

### Test: MCP Inspector

```powershell
$env:NODE_TLS_REJECT_UNAUTHORIZED = "0"   # yalnızca yerel geliştirme sertifikası için
npx @modelcontextprotocol/inspector
```

Inspector'da yeni bir sunucu eklenir: Transport `streamable-http`, URL `https://localhost:7009/mcp`. Sunucu ayarlarındaki **Custom Headers** bölümüne `Authorization` anahtarı ve `Bearer <token>` değeri girilir. Bağlanınca araçlar listelenir ve çağrılır.

| Görüntü | Dosya |
|---|---|
| Sunucu bağlantısı | <img width="2559" height="1311" alt="image" src="https://github.com/user-attachments/assets/41f91997-70be-46af-9c70-f38e32ac1805" /> |
| Araç listesi | <img width="2559" height="1187" alt="image" src="https://github.com/user-attachments/assets/d9c3c997-f21d-4452-b552-10f373c9d723" /> |
| `asi_takvimi` çağrısı | <img width="2559" height="1187" alt="image" src="https://github.com/user-attachments/assets/ece4115f-4728-4e3d-bac2-850472a7bebd" /> |
| `randevu_olustur` çağrısı (başarılı) | <img width="2559" height="1144" alt="image" src="https://github.com/user-attachments/assets/5fe2a1d3-3945-4c9d-a80a-2e18057a8535" /> |
| `randevu_olustur` çakışma açıklaması | <img width="2559" height="1186" alt="image" src="https://github.com/user-attachments/assets/177bf458-2224-451d-a298-c38de027b1a3" /> |

## 9. Mimari ve proje yapısı

```
Controllers/        MVC controller'ları (Hizmetler, Veterinerler, EvcilHayvanlar, Randevular, ...)
Controllers/Api/    REST API controller'ları (JWT ile korunur, DTO döner)
Services/           İş kuralları ve erişim yetkisi (EvcilHayvan, Randevu, Veteriner, Rapor, Jwt)
Mcp/                MCP araçları (servisleri çağırır)
Models/             Entity sınıfları, ViewModel'ler, DTO'lar
Data/               ApplicationDbContext, başlangıç verisi (SeedData), Migrations
Infrastructure/     Ondalık sayı bağlayıcısı, Türkçe hata mesajları
Views/              Razor görünümleri (Bootstrap 5 + özel tema)
```

**Katmanlar:** İstemciler (MVC sayfaları, REST API, MCP) aynı servis katmanını çağırır, servisler EF Core ile SQL Server'a erişir. İş kuralları (randevu çakışması, sahiplik kontrolü) yalnızca servislerde bulunur, controller'lar ve MCP araçları yalnızca bunları çağırır.

**Doğrulama:** Hem istemci tarafında (jQuery Validation) hem sunucu tarafında (Data Annotations ve servis kuralları) yapılır, mesajlar Türkçedir. Ondalık sayılar `3,84` ve `3.84` biçimlerinin ikisiyle de girilebilir.

**Güvenlik notları:** Parolalar Identity ile hash'lenir. JWT anahtarı User Secrets'ta tutulur. Dosya yüklemede uzantı ve boyut kontrol edilir, dosya adları sunucuda rastgele üretilir. Formlarda CSRF (anti-forgery) koruması vardır.
