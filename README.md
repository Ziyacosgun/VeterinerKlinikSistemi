# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| Öğrenci numarası | Adı soyadı | Ders grubu | GitHub deposu |
|---|---|---|---|
| B241200031 | Ziya Coşğun | 1. Öğretim A Grubu | [Ziyacosgun/VeterinerKlinikSistemi](https://github.com/Ziyacosgun/VeterinerKlinikSistemi) |

**Sakarya Üniversitesi · Web Programlama · 2026–2027 Güz Dönemi**

[Uygulama ekranları](#uygulama-ekranları) · [Kurulum](#kurulum) · [Veritabanı modeli](#veritabanı-modeli) · [REST API](#rest-api) · [MCP araçları](#mcp-araçları) · [Test senaryoları](#test-senaryoları)

## İşleyiş

Hayvan sahibi tek hesapla birden fazla evcil hayvanı kaydedebilir. Her hayvan için ayrı randevu alabilir, tamamlanan muayenelerin notlarını ve sonraki aşı tarihlerini görebilir. Veteriner, kendisine gelen talepleri değerlendirir. Yönetici, kliniklerin hizmetlerini ve çalışma takvimlerini tanımlar.

| Rol | Yapılabilen işlemler |
|---|---|
| Admin | Klinik, hizmet, hekim ve müsaitlik kayıtlarını yönetir. Hizmet bazında randevu sayılarını ve ciroyu inceler. |
| Veteriner | Kendisine atanan randevuları onaylar veya reddeder. Muayene notu girer ve ilgili randevuya bağlı aşıları yönetir. |
| Üye | Kendi hayvanlarını kaydeder, günceller ve kayıt geçmişlerini inceler. Bekleyen randevularını düzenleyebilir veya iptal edebilir. |

### Bir randevunun yaşam döngüsü

1. Üye hayvanını, hizmeti, hekimi ve başlangıç saatini seçer. Sistem hizmetin süresini ve ücretini randevuya kaydeder.
2. Hizmetin tamamı hem klinik çalışma saatlerine hem de hekimin müsaitlik aralığına sığmalıdır. Örneğin 10.00–10.30 doluyken 10.15'te başlayan talep reddedilir. Diğer koşullar uygunsa 10.30'da yeni randevu başlayabilir.
3. Yeni kayıt **Bekliyor** durumundadır. Veteriner talebi reddederse saat yeniden açılır. Onaylarsa üyenin düzenleme ve iptal seçenekleri kapanır.
4. Veteriner muayeneyi tamamladığında üye notları görebilir. Ciro hesabına yalnızca tamamlanan randevuların kayıtlı ücretleri katılır.

### Uygulama ekranları

**01 · Ana sayfa**  
Kullanıcı, oturum açmadan klinikleri ve sistemdeki hekim ve hizmet sayılarını görebilir.

![Ana sayfa](docs/ekran-goruntuleri/01-ana-sayfa.png)

<details>
<summary>02–03 · Kayıt ve oturum açma</summary>

**02 · Üye kaydı**  
Ad soyad, e-posta ve parola bilgileriyle hayvan sahibi hesabı açılır.

![Üye kaydı](docs/ekran-goruntuleri/02-kayit.png)

**03 · Oturum açma**  
Üye, veteriner ve yönetici aynı giriş ekranını kullanır. Hesabın rolü erişilebilen menüleri belirler.

![Oturum açma](docs/ekran-goruntuleri/03-giris.png)

</details>

<details>
<summary>04–07 · Yönetici paneli</summary>

**04 · Klinik yönetimi**  
Yönetici kliniklerin adreslerini ve çalışma saatlerini düzenler.

![Klinik yönetimi](docs/ekran-goruntuleri/04-klinikler.png)

**05 · Hizmet yönetimi**  
Hizmetin bağlı olduğu klinik, süre ve ücret aynı tabloda gösterilir.

![Hizmet yönetimi](docs/ekran-goruntuleri/05-hizmetler.png)

**06 · Veteriner yönetimi**  
Hekimin uzmanlığı, kliniği ve verebildiği hizmetler birlikte listelenir.

![Veteriner yönetimi](docs/ekran-goruntuleri/06-veterinerler.png)

**07 · Haftalık müsaitlik**  
Her hekim için gün ve saat aralığı ayrı tanımlanır.

![Haftalık müsaitlik](docs/ekran-goruntuleri/07-musaitlik.png)

</details>

<details>
<summary>08–10 · Üye işlemleri</summary>

**08 · Evcil hayvanlar**  
Üye, Pamuk ve Karabaş için ayrı kayıtlar tutar. Aşılar düğmesi seçilen hayvanın geçmişini açar.

![Evcil hayvanlar](docs/ekran-goruntuleri/08-evcil-hayvanlar.png)

**09 · Yeni randevu**  
Hizmet seçimi, listelenen veterinerleri belirler. Üye hayvanı, hekimi ve saati seçerek talep oluşturur.

![Yeni randevu](docs/ekran-goruntuleri/09-randevu-olusturma.png)

**10 · Randevu takibi**  
Üye randevu durumunu ve muayene notunu görür. Düzenleme ve iptal seçenekleri bekleyen kayıtta yer alır.

![Randevu takibi](docs/ekran-goruntuleri/10-randevularim.png)

</details>

<details>
<summary>11–13 · Veteriner paneli, muayene ve aşı geçmişi</summary>

**11 · Veteriner paneli**  
Hekim kendi randevularını durumlarına göre izler ve ilgili muayeneyi açar.

![Veteriner paneli](docs/ekran-goruntuleri/11-veteriner-paneli.png)

**12 · Muayene ve aşı işlemleri**  
Randevu bilgileri, tedavi notu ve hastanın aşı geçmişi aynı ekranda yer alır.

![Muayene ve aşı işlemleri](docs/ekran-goruntuleri/12-muayene.png)

**13 · Aşı geçmişi**  
Pamuk’un kuduz aşısı 15 Aralık 2026 tarihinde yapılmış, sonraki doz 15 Ocak 2027 için planlanmıştır.

![Aşı geçmişi](docs/ekran-goruntuleri/13-asi-gecmisi.png)

</details>

### Teknolojiler ve kod yapısı

Uygulama ASP.NET Core MVC ve C# ile .NET 10 üzerinde çalışır. SQL Server veritabanı EF Core Code First ve migration dosyalarıyla oluşturulur. ASP.NET Core Identity kullanıcı ve rol yönetimini sağlar. Arayüzde Razor, Bootstrap 5, JavaScript ve jQuery kullanılır.

| Bileşen | Görevi |
|---|---|
| [KlinikServisi](VeterinerKlinikSistemi/Services/KlinikServisi.cs) | Randevu, müsaitlik, aşı takvimi ve raporlama kurallarını uygular. MVC, REST ve MCP ortak işlemlerde bu servisi çağırır. |
| [KlinikApiController](VeterinerKlinikSistemi/Controllers/Api/KlinikApiController.cs) | İstekleri doğrular, yetkiyi kontrol eder ve DTO ile HTTP yanıtı üretir. |
| [VeterinerMcpAraclari](VeterinerKlinikSistemi/Mcp/VeterinerMcpAraclari.cs) | Dört MCP aracının parametrelerini ve servis çağrılarını tanımlar. |
| [VeritabaniBaglami](VeterinerKlinikSistemi/Veri/VeritabaniBaglami.cs) | Uygulama tablolarını, ilişkileri ve silme davranışlarını tanımlar. |

## Kurulum

.NET 10 SDK, SQL Server ve Visual Studio'da ASP.NET ve web geliştirme iş yükü gerekir. MCP Inspector ile deneme yapmak için Node.js ve npm de kurulu olmalıdır.

1. Depoyu indirip çözümü Visual Studio'da açın.

```powershell
git clone https://github.com/Ziyacosgun/VeterinerKlinikSistemi.git
cd VeterinerKlinikSistemi
dotnet restore
dotnet build
```

2. `VeterinerKlinikSistemi.slnx` dosyasını açın. Varsayılan bağlantı yerel SQL Server örneğini (`.`), Windows kimlik doğrulamasını ve `VeterinerKlinikDB` veritabanını kullanır. SQL Server örneğiniz farklıysa proje üzerinde **Kullanıcı Gizli Dizilerini Yönet** seçeneğinden `ConnectionStrings:VarsayilanBaglanti` değerini kendi ortamınıza göre ayarlayın.
3. Visual Studio'da **Araçlar → NuGet Paket Yöneticisi → Paket Yöneticisi Konsolu** bölümünü açın. Varsayılan proje olarak `VeterinerKlinikSistemi` seçiliyken aşağıdaki komutu çalıştırın.

```powershell
Update-Database
```

4. **https** profilini seçip F5 ile başlatın. Varsayılan adres [https://localhost:7178](https://localhost:7178) olarak tanımlıdır.
5. İlk açılışta uygulama rolleri ve ders için tanımlanmış yönetici hesabını oluşturur. [Başlangıç verisi](VeterinerKlinikSistemi/Veri/BaslangicVerisi.cs) yalnızca yerel ders ortamı için hazırlanmıştır. Yönetici panelinden sırasıyla klinik, hizmet, veteriner ve çalışma aralığı oluşturun. Veterinere hizmet atayın. Üye hesabı açıp evcil hayvan ekleyin.

## Veritabanı modeli

Diyagramda uygulamanın temel tabloları ve ilgili Identity tabloları gösterilmiştir. Okunabilirlik için yardımcı Identity tabloları ve bazı alanlar dışarıda bırakılmıştır. PK birincil anahtarı, FK yabancı anahtarı gösterir.

```mermaid
erDiagram
    AspNetUsers ||--o{ AspNetUserRoles : uyelik
    AspNetRoles ||--o{ AspNetUserRoles : atama
    Klinikler ||--o{ Hizmetler : sunar
    Klinikler ||--o{ Veterinerler : calistirir
    Hizmetler ||--o{ HizmetVeteriner : kapsar
    Veterinerler ||--o{ HizmetVeteriner : verir
    Veterinerler ||--o{ VeterinerMusaitlikleri : planlar
    AspNetUsers |o--o{ Veterinerler : hesap
    AspNetUsers ||--o{ EvcilHayvanlar : sahip
    EvcilHayvanlar ||--o{ Randevular : alir
    Veterinerler ||--o{ Randevular : yurutur
    Hizmetler ||--o{ Randevular : secilir
    EvcilHayvanlar ||--o{ AsiKayitlari : gecmis
    Randevular |o--o{ AsiKayitlari : baglanti
    Klinikler {
        int Id PK
        string Ad
        time AcilisSaati
        time KapanisSaati
    }
    Hizmetler {
        int Id PK
        int KlinikId FK
        string Ad
        int SureDakika
        decimal Ucret
    }
    HizmetVeteriner {
        int HizmetlerId PK, FK
        int VeterinerlerId PK, FK
    }
    Veterinerler {
        int Id PK
        int KlinikId FK
        string KullaniciId FK
        string AdSoyad
        string UzmanlikAlani
    }
    VeterinerMusaitlikleri {
        int Id PK
        int VeterinerId FK
        int Gun
        time BaslangicSaati
        time BitisSaati
    }
    AspNetRoles {
        string Id PK
        string Name
    }
    AspNetUserRoles {
        string UserId PK, FK
        string RoleId PK, FK
    }
    AspNetUsers {
        string Id PK
        string AdSoyad
        string Email
    }
    EvcilHayvanlar {
        int Id PK
        string SahipId FK
        string Ad
        string Tur
        string Irk
        datetime DogumTarihi
        float Kilo
    }
    Randevular {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime RandevuTarihi
        int SureDakika
        decimal Ucret
        int Durum
        string MuayeneNotu
    }
    AsiKayitlari {
        int Id PK
        int EvcilHayvanId FK
        int RandevuId FK
        string AsiAdi
        datetime YapildigiTarih
        datetime SonrakiDozTarihi
    }
```

- **Hekim ve hizmet** arasında çoktan çoğa ilişki vardır. `HizmetVeteriner` tablosunda iki yabancı anahtar birlikte birincil anahtarı oluşturur.
- **Hayvan ve aşı** arasında bire çok ilişki vardır. Eski aşı kayıtlarını korumak için `RandevuId` boş kalabilir. Yeni kayıt, işlemin yapıldığı randevuya bağlanır.
- **Üyelik ve roller** için Identity, kullanıcıları `AspNetUserRoles` üzerinden `AspNetRoles` tablosuna bağlar. Veteriner profilinde `KullaniciId` boş olabilir. Yeni randevu için etkin bir veteriner hesabı gerekir.

## REST API

Temel adres `https://localhost:7178`. Korumalı uçlar uygulamadaki Identity oturumunu kullanır.

| Yöntem | Yol | Erişim ve işlev |
|---|---|---|
| GET | `/api/veterinerler` | Herkese açık. İsteğe bağlı `uzmanlik` ve `hizmetId` filtreleriyle hekimleri listeler. |
| GET | `/api/randevular/uygun-saatler?hizmetId=1&tarih=2026-12-21` | Herkese açık. İlgili hizmet için boş saatleri döndürür. |
| POST | `/api/randevular` | Üye kendi hayvanına randevu oluşturur. |
| GET | `/api/randevular/{id}` | Hayvan sahibi, atanmış veteriner veya admin randevuyu inceler. |
| GET | `/api/asilar/{hayvanId}` | Hayvan sahibi, admin veya o hayvanla onaylanmış ya da tamamlanmış randevusu olan hekim erişebilir. |
| GET | `/api/raporlar/hizmet-ciro` | Admin hizmet bazında randevu sayılarını ve ciroyu görür. |

### Örnek istek ve yanıt

Aşağıdaki örnekler yerel denemeden alınmıştır. Yeni kurulumda kimlikleri ve tarihleri mevcut kayıtlara ve gelecekteki müsait bir saate göre değiştirin.

```http
POST /api/randevular HTTP/1.1
Host: localhost:7178
Content-Type: application/json

{
  "evcilHayvanId": 2,
  "hizmetId": 1,
  "veterinerId": 1,
  "randevuTarihi": "2026-12-21T10:00:00"
}
```

Üye oturumuyla gönderilen istek sonucunda sunucu yeni kaydın adresini `Location` başlığında döndürdü. Oturum çerezi örnekten çıkarılmıştır.

```http
HTTP/1.1 201 Created
Location: https://localhost:7178/api/randevular/7
Content-Type: application/json

{
  "id": 7,
  "evcilHayvanAdi": "pamuk",
  "hizmetAdi": "kuduz aşısı",
  "veterinerAdi": "selçuk tuğra köroğlu",
  "klinikAdi": "CSGN",
  "randevuTarihi": "2026-12-21T10:00:00",
  "sureDakika": 30,
  "ucret": 1400,
  "durum": "Bekliyor"
}
```

Aynı hekim için çakışan bir istek `409 Conflict` döndürür. Geçersiz girdide `400`, oturum yoksa `401`, rol yetersizse `403`, bulunamayan veya kullanıcının erişim kapsamı dışındaki kayıtta `404` alınır.

### REST API sonuçları

**14 · Veteriner listesi**  
GET /api/veterinerler çağrısı iki hekimin uzmanlıklarını, kliniklerini ve hizmetlerini döndürür.

![Veteriner listesi](docs/ekran-goruntuleri/14-api-veterinerler.png)

**15 · Hizmet bazında ciro**  
Görüntünün alındığı anda tamamlanan iki kuduz aşısı 2.800 TL, bir genel muayene 500 TL ciro oluşturmuştur. Toplam 3.300 TL’dir.

![Hizmet bazında ciro](docs/ekran-goruntuleri/15-api-ciro.png)

## MCP araçları

Sunucu `https://localhost:7178/mcp` adresinde Streamable HTTP kullanır. Her anahtar, sunucu yapılandırmasında tek bir üye hesabıyla eşleştirilir. Kullanıcı kimliği araç parametrelerinden alınmaz.

### Yerel bağlantı

1. Üye kaydı oluşturun. SQL Server'da `VeterinerKlinikDB` veritabanındaki `AspNetUsers` tablosundan bu üyenin `Id` değerini bulun.
2. Projenin **Kullanıcı Gizli Dizilerini Yönet** ekranında aşağıdaki bölümü mevcut ayarlarla birleştirin. Örnek değerlerin yerine yerel üye kimliğini ve benzersiz, rastgele oluşturulmuş bir anahtarı yazın. Gerçek değerleri Git'e eklemeyin.

```json
{
  "McpAyarlari": {
    "Kullanicilar": [
      {
        "KullaniciId": "<uye-id>",
        "ApiKey": "<yerel-gizli-anahtar>"
      }
    ]
  }
}
```

3. Uygulamayı geliştirme ortamında yeniden başlatın. Windows PowerShell'de Inspector'ı çalıştırın.

```powershell
$env:NODE_USE_SYSTEM_CA="1"
npx.cmd @modelcontextprotocol/inspector
```

4. Inspector'da bağlantı türünü **Streamable HTTP** seçin. Sunucu adresini girin ve **Özel Başlıklar** bölümüne `X-Mcp-Api-Key` adıyla yerel anahtarı ekleyin. Bağlandıktan sonra **Araçlar** sekmesini açın.

| Araç | Örnek parametreler | Beklenen davranış |
|---|---|---|
| `veteriner_ve_hizmet_listesi` | `{"uzmanlik":"egzotik"}` | Uzmanlığı eşleşen hekimleri ve hizmetlerini listeler. Boş filtreyle tümü gelir. |
| `uygun_saatler` | `{"hizmetId":1,"tarih":"2026-12-21"}` | Hizmetin sığdığı boş saatleri döndürür. Tarih biçimi `yyyy-MM-dd` olmalıdır. |
| `asi_takvimi` | `{"hayvanAdi":"Pamuk"}` | Üyenin hayvanları içinde tam adla arar. Birden çok eşleşmede uyarı verir. |
| `randevu_olustur` | `{"evcilHayvanId":2,"hizmetId":1,"veterinerId":1,"randevuTarihi":"2026-12-21T14:00"}` | Müsaitse bekleyen randevu kaydeder. Saat doluysa çakışmayı açıklar. Biçim `yyyy-MM-ddTHH:mm` olmalıdır. |

### MCP Inspector ile araç çağrıları

Aşağıdaki kayıtlar 18 Aralık 2026 tarihli yerel denemeye aittir. Yeni bir randevu oluşturmak için önce uygun saatleri tekrar sorgulayın.

**16 · MCP bağlantısı**  
Inspector bağlantı kurduktan sonra sunucunun sunduğu dört aracı listeler.

![MCP bağlantısı](docs/ekran-goruntuleri/16-mcp-araclar.png)

**17 · Veteriner ve hizmet sorgusu**  
Uzmanlık alanı boş bırakıldığında iki hekimin bilgileri ve verdikleri hizmetler döner.

![Veteriner ve hizmet sorgusu](docs/ekran-goruntuleri/17-mcp-veterinerler.png)

**18 · Uygun saat sorgusu**  
21 Aralık 2026 için 1 numaralı hizmet sorgulandığında 16 uygun aralık dönmüştür. İlk aralık 09.00–09.30’dur.

![Uygun saat sorgusu](docs/ekran-goruntuleri/18-mcp-uygun-saatler.png)

**19 · Aşı takvimi sorgusu**  
Pamuk için geçmiş ve yaklaşan dozlar birlikte döner. Sorgu anında sonraki doza 28 gün kalmıştır.

![Aşı takvimi sorgusu](docs/ekran-goruntuleri/19-mcp-asi-takvimi.png)

**20 · Randevu oluşturma**  
Pamuk için 21 Aralık 2026 saat 14.00’te 30 dakikalık randevu oluşturulmuştur. Araç 10 numaralı kaydı Bekliyor durumunda döndürmüştür.

![Randevu oluşturma](docs/ekran-goruntuleri/20-mcp-randevu.png)

## Test senaryoları

| İşlem | Beklenen sonuç |
|---|---|
| Üye başka bir üyenin hayvan kimliğini sorgular. | Kayıt ve aşı bilgileri gösterilmez. |
| Üye bekleyen randevuyu düzenler. | Yeni saat doğrulanır, güncel ücret ve süre kaydedilir. |
| Hekim randevuyu reddeder. | Saat yeniden kullanılabilir. |
| Hekim muayeneyi tamamlar. | Üye notu görür, tamamlanan hizmetin ücreti ciroya eklenir. |
| Aynı hekime REST ve MCP üzerinden çakışan iki talep gönderilir. | İkinci kayıt engellenir. |
| MCP çağrısında yanlış API anahtarı kullanılır. | Sunucu yetkisiz isteği reddeder. |
