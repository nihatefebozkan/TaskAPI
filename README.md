# TaskAPI

Ekiplerin projelerini ve görevlerini birlikte yürüttüğü bir **proje ve görev yönetim sistemi**.
ASP.NET Core (.NET 10) ile yazılmış katmanlı bir Web API ve React ile yazılmış bir web arayüzünden oluşur.

Proje yöneticisi bir proje açar, üyeleri ekler ve görevleri kendi tanımladığı aşamalardan oluşan bir panoda yönetir. Üyeler görevlerini üstlenir, yorum yazar, dosya ekler ve alt görevleri işaretler. Projenin kaynak kodu GitHub deposuna bağlanır; biri push ettiğinde ekip haberdar olur. Değişiklikler bütün kullanıcılara anında yansır.

## İçindekiler

- [Özellikler](#özellikler)
- [Kullanılan teknolojiler](#kullanılan-teknolojiler)
- [Mimari](#mimari)
- [Kurulum](#kurulum)
- [Docker ile çalıştırma](#docker-ile-çalıştırma)
- [Yapılandırma](#yapılandırma)
- [API](#api)
- [Güvenlik](#güvenlik)
- [Yetkilendirme](#yetkilendirme)

## Özellikler

### Projeler
- Ortak ve kişisel projeler. Kişisel proje yalnızca sahibine görünür.
- Üye ekleme ve çıkarma, yöneticiliği başka bir üyeye devretme.
- Projeyi elle kapatma ve yeniden açma. Bitiş tarihi geçen proje kendiliğinden salt okunur olur.
- Proje özeti: aşamalara göre dağılım, kişi başı iş yükü, tamamlanma oranı ve son değişiklikler.

### Görev panosu
- Projeye özel aşamalar (sütunlar): ekleme, yeniden adlandırma, sıralama ve silme.
- Kartları sürükleyip bırakarak aşamalar arasında taşıma. Telefonda aşamalar üstteki şeritten seçilir.
- Başlık, açıklama, tarih, öncelik, atanan, aday üyeler ve etiketlerle görev oluşturma.
- Arama ve süzgeçler: atanan, durum, öncelik, etiket ve tarih aralığı.
- Silinen görevleri görme ve geri alma.
- Görev bağlantısını paylaşma (`?task=` adresi doğrudan görevi açar).

### Görev ayrıntıları
- Yorumlar: her üye yazar; kendi yorumunu düzenler, yönetici her yorumu silebilir.
- Dosya ekleri (en fazla 25 MB, her uzantı). Klasör eklenirse tek bir zip olarak yüklenir.
- Alt görevler ve ilerleme çubuğu. Açık alt görevi olan görev tamamlanırken onay istenir.
- Etkinlik geçmişi: kim oluşturdu, kim ne zaman değiştirdi.

### Kaynak kodu (GitHub)
- Yönetici projeyi bir GitHub deposuna bağlar (depo adresi, dal ve fine-grained erişim anahtarı). Anahtar veritabanında AES-GCM ile şifreli tutulur.
- Yeni commit'ler webhook ile anında, webhook yoksa birkaç dakikada bir yoklamayla alınır (ETag sayesinde değişmeyen depo kotayı harcamaz).
- Her commit'in yazarı, zamanı, satır ve dosya değişiklikleri kaydedilir.
- Kullanıcı projeyi açınca, henüz almadığı commit'ler varsa "Kaynak dosyalar değişti" uyarısı ve `git pull` komutu gösterilir; "Güncellemeyi aldım" deyince bir sonraki push'a kadar çıkmaz.
- Dosyalar klasör ağacı olarak gezilir, metin dosyaları uygulama içinde açılır; depo zip olarak indirilebilir.

### Diğer
- Gösterge paneli: bana atananlar ya da yönettiğim projeler görünümü; geciken ve yaklaşan görevler.
- Anlık bildirimler ve canlı pano (SignalR).
- Kullanıcı ve rol yönetimi, modül bazlı yetkiler ve proje içi ek yetkiler.
- Profil resmi ve şifre değiştirme.
- Türkçe ve İngilizce arayüz. Dil tercihi hesapla birlikte saklanır.
- Klavye kısayolları (`?` ile listelenir).
- Telefon, tablet ve masaüstüne uyumlu arayüz.

## Kullanılan teknolojiler

**Backend**
- .NET 10, ASP.NET Core Web API
- Entity Framework Core 10 + SQL Server
- JWT erişim belirteci ve HttpOnly çerezde yenileme belirteci (çoklu oturum)
- SignalR (bildirimler ve canlı pano)
- GitHub REST API (kaynak kodu, webhook)
- AutoMapper
- OpenAPI + Scalar (geliştirme ortamında API dokümantasyonu)

**Frontend** (`taskapi-web`)
- React 19, TypeScript, Vite
- Ant Design 6
- React Router, i18next
- dnd-kit (sürükle-bırak), react-diff-view (fark görüntüleyici)
- @microsoft/signalr

**Yayın**
- Docker Compose: SQL Server 2022, API ve nginx arkasında arayüz

## Mimari

```mermaid
flowchart TD
    Web["taskapi-web<br/>React arayüz"] -->|HTTP + SignalR| API
    API["TaskAPI.API<br/>Controller, SignalR hub, dosya depoları"] --> Service
    API --> DataAccess
    Service["TaskAPI.Service<br/>İş akışları"] --> Core
    Service --> Domain
    DataAccess["TaskAPI.DataAccess<br/>EF Core, repository, migration, Git deposu"] --> Core
    DataAccess --> Domain
    Core["TaskAPI.Core<br/>Kurallar, hata yönetimi, yardımcılar"] --> Domain
    Domain["TaskAPI.Domain<br/>Entity, DTO, enum, arayüzler"]
```

| Proje | Görevi |
|---|---|
| `TaskAPI.Domain` | Entity'ler, DTO'lar, enum'lar ve servis/repository arayüzleri. Başka projeye bağımlı değildir. |
| `TaskAPI.Core` | İş ve erişim kuralları (`Rules/Access`, `Rules/Business`), hata kodları, `ErrorHandler`, `MethodExecutor`, şifre hash'leme, JWT, AutoMapper profili. |
| `TaskAPI.DataAccess` | `AppDbContext`, repository'ler, migration'lar, JWT doğrulama ayarı, admin tohumlama ve GitHub istemcisi. |
| `TaskAPI.Service` | Kuralları ve repository'leri bir araya getiren servisler (görev, proje, kaynak, yorum, ek, bildirim…). |
| `TaskAPI.API` | Controller'lar, SignalR hub'ı, dosya depoları (ekler, profil resimleri), kaynak senkron arka plan servisi, `Program.cs`. |
| `taskapi-web` | React arayüzü. |

### Cevap formatı

Bütün API cevapları aynı kutuda döner:

```json
{
  "success": false,
  "result": null,
  "error": {
    "errorCode": "PROJECT_CLOSED",
    "statusCode": 409,
    "message": "This project is closed. Reopen it or extend the end date to make changes.",
    "correlationId": "0HN…",
    "timeStamp": "2026-11-30T10:00:00Z"
  }
}
```

Hata kodları `TaskAPI.Core/Exceptions/ErrorCodes.cs` içindedir; arayüz her kodu kullanıcının diline çevirir.

## Kurulum

### Gereksinimler
- .NET 10 SDK
- SQL Server (geliştirmede LocalDB yeterli; Visual Studio ile gelir)
- Node.js 20 veya üstü
- EF Core aracı: `dotnet tool install --global dotnet-ef`

### 1. Gizli ayarlar

Anahtarlar depoda tutulmaz. Geliştirmede **User Secrets** kullanılır:

```bash
cd TaskAPI.API
dotnet user-secrets init
dotnet user-secrets set "Jwt:SigningKey" "<base64, en az 32 bayt>"
dotnet user-secrets set "key" "<base64 pepper anahtarı>"
dotnet user-secrets set "Admin:Username" "admin"
dotnet user-secrets set "Admin:Password" "<güçlü bir şifre>"
```

Rastgele base64 anahtar üretmek için (PowerShell):

```powershell
[Convert]::ToBase64String((1..48 | % { Get-Random -Max 256 }))
```

> Pepper anahtarını kullanıcılar oluştuktan sonra değiştirme; kayıtlı şifreler bu anahtarla doğrulanır.

### 2. Veritabanı

```bash
dotnet ef database update --project TaskAPI.DataAccess --startup-project TaskAPI.API
```

### 3. API

```bash
dotnet run --project TaskAPI.API --launch-profile https
```

- API: `https://localhost:7219`
- API dokümantasyonu: `https://localhost:7219/scalar`
- İlk açılışta `Admin:Username` / `Admin:Password` ile ana admin oluşturulur.

### 4. Arayüz

```bash
cd taskapi-web
npm install
npm run dev
```

Arayüz `http://localhost:5173` adresinde açılır ve API adresini `.env.development` içindeki `VITE_API_BASE_URL` değerinden okur.

## Docker ile çalıştırma

```bash
cp .env.example .env     # değerleri doldur
docker compose up -d --build
```

Tarayıcıda `http://localhost:8080` açılır. API ilk açılışta migration'ları kendisi uygular ve admini oluşturur.

| İş | Komut |
|---|---|
| Kodu güncelledikten sonra yeniden derle | `docker compose up -d --build` |
| Logları izle | `docker compose logs -f api` |
| Durdur | `docker compose down` |
| Durdur ve **bütün veriyi sil** | `docker compose down -v` |

Ayrıntılar: [DOCKER.md](DOCKER.md)

## Yapılandırma

| Ayar | Açıklama | Varsayılan |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | SQL Server bağlantısı | LocalDB |
| `Jwt:SigningKey` | JWT imza anahtarı (base64, ≥ 32 bayt) | — (zorunlu) |
| `Jwt:AccessTokenLifeTimeSeconds` | Erişim belirteci süresi | 1800 |
| `Jwt:RefreshTokenLifeTimeSeconds` | Oturum (yenileme) süresi | 604800 |
| `key` | Şifre pepper anahtarı (base64) | — (zorunlu) |
| `Admin:Username`, `Admin:Password` | İlk açılışta oluşturulan ana admin | — (zorunlu) |
| `Database:MigrateOnStartup` | Açılışta migration uygula | `false` |
| `Hosting:BehindProxy` | Ters vekil (nginx) başlıklarını kullan | `false` |
| `Hosting:HttpsRedirection` | HTTPS yönlendirmesi | `true` |
| `Cors:Origins` | İzin verilen arayüz adresleri | `http://localhost:5173` |
| `Auth:SecureCookie` | Yenileme çerezi yalnız HTTPS'te | `true` |

Sunucuda oluşan dosyalar `TaskAPI.API/App_Data` altında durur (`attachments`, `avatars`, `repos`) ve depoya eklenmez.

## API

Bütün uçlar `api/[controller]/[işlem]` biçimindedir; ayrıntılı liste geliştirme ortamında `/scalar` adresindedir.

| Controller | Başlıca işlemler |
|---|---|
| `Auth` | Kayıt, giriş, oturum yenileme, çıkış, profil, şifre değiştirme, dil tercihi |
| `Project` | Oluşturma, güncelleme, listeleme, üyeler, aşamalar, kapatma/açma, yönetici devri, özet |
| `Task` | Oluşturma, güncelleme, taşıma, silme/geri alma, üstlenme/bırakma, admin listesi |
| `Comment`, `Label`, `SubTask`, `Attachment` | Görev yorumları, proje etiketleri, alt görevler, dosya ekleri |
| `Source` | GitHub deposu bağlama/kaldırma, durum, yeni commit'ler, "güncellemeyi aldım", dosya görüntüleme, zip indirme, webhook |
| `Dashboard` | Gösterge paneli özeti |
| `Notification` | Bildirimler, okundu işaretleme |
| `User`, `Role` | Kullanıcılar, profil resmi, roller, proje içi üye yetkileri |

SignalR hub'ı: `/hubs/notifications` (bildirimler ve pano güncellemeleri).

## Güvenlik

- **Şifreler:** HMAC-SHA256 ile sunucudaki gizli anahtar (pepper) eklenir, ardından rastgele salt ile 600.000 turluk PBKDF2-SHA256 uygulanır. Saklama biçimi sürümlüdür (`v1.600000.salt.hash`), karşılaştırma sabit sürelidir.
- **Giriş:** Kullanıcı yoksa da sahte doğrulama çalıştırılır; "kullanıcı yok" ve "şifre yanlış" aynı cevabı verir.
- **Oturumlar:** Kısa ömürlü JWT erişim belirteci bellekte tutulur. Yenileme belirteci HttpOnly çerezdedir ve her kullanımda yenilenir. Kullanıcı başına en fazla 10 oturum açık kalabilir; şifre değişince diğer oturumlar kapanır.
- **Dosyalar:** Ekler ve profil resimleri web kökünün dışında tutulur ve yalnız yetki kontrolünden geçen API uçlarıyla sunulur.
- **GitHub:** Erişim anahtarı ve webhook sırrı şifreli saklanır, istemciye anahtar hiç dönmez; webhook istekleri `X-Hub-Signature-256` imzasıyla doğrulanır.
- **Hatalar:** Beklenmedik hatalarda ayrıntı log'a yazılır, kullanıcıya genel bir mesaj ve izleme numarası (`correlationId`) döner.

## Yetkilendirme

- **Admin:** Tek sistem rolüdür; her şeyi yapar. Başkalarının kişisel projelerini göremez.
- **Roller:** Projeler, Görevler, Kullanıcılar ve Roller modülleri için `Yok / Görüntüleme / Katkı` seviyeleri tanımlanır. Bir kullanıcının birden fazla rolü olabilir; en yüksek seviye geçerlidir.
- **Proje yöneticisi:** Kendi projesinde üyeleri, aşamaları, etiketleri ve bütün görevleri yönetir.
- **Proje içi ek yetkiler:** Yönetici üyelere tamamlanmış görevi düzenleme, silinen görevleri geri alma, aday seçme ve üstlendiği görevi bırakma yetkilerini ayrıca verebilir.
