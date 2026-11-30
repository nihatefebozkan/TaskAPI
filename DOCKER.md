# TaskAPI'yi Docker ile çalıştırma

## Gerekenler
Docker Desktop (Windows'ta WSL 2 açık). Komutlar çözüm kökünde (`TaskAPI` klasörü, `docker-compose.yml`'nin olduğu yer) çalıştırılır.

## İlk kurulum
1. `.env.example` dosyasını `.env` adıyla kopyala, değerleri doldur:
   - `SA_PASSWORD`, `ADMIN_PASSWORD`: güçlü şifreler.
   - `JWT_SIGNING_KEY` ve `PEPPER_KEY`: PowerShell'de iki kez çalıştırıp çıkan değerleri yapıştır:
     `[Convert]::ToBase64String((1..48 | % { Get-Random -Max 256 }))`
2. Başlat:
   ```
   docker compose up -d --build
   ```
3. Tarayıcıda: http://localhost:8080 → `ADMIN_USERNAME` / `ADMIN_PASSWORD` ile giriş.

İlk açılışta SQL Server hazır olunca API migration'ları kendisi uygular ve ana admini oluşturur (1–2 dk sürebilir).

## Günlük komutlar
| İş | Komut |
|---|---|
| Kodu güncelledikten sonra yeniden derle | `docker compose up -d --build` |
| Logları izle | `docker compose logs -f api` |
| Durdur | `docker compose down` |
| Durdur + TÜM VERİYİ sil (veritabanı, ekler, depolar) | `docker compose down -v` |

## Veriler nerede?
- `sqldata` volume: veritabanı.
- `appdata` volume: profil resimleri, görev ekleri, kaynak kodu depoları (`/app/App_Data`).
`docker compose down` verileri silmez; yalnız `-v` siler.

## Notlar
- Docker'daki veritabanı geliştirme veritabanından (LocalDB) ayrıdır, boş başlar.
- `PEPPER_KEY`'i ilk kullanıcılar oluştuktan sonra değiştirme: şifreler bu anahtarla saklanıyor.
- Yerel ağdan başka bir bilgisayarla `http://IP:8080` üzerinden açacaksan `.env`'de `SECURE_COOKIE=false` yap
  (HTTPS olmadan tarayıcı güvenli çerezi kabul etmez ve oturum yenilenemez). İnternete açarken önüne HTTPS koy ve `true` bırak.
- Geliştirme (Visual Studio + `npm run dev`) eskisi gibi çalışır; bu değişiklikler yalnız ayarla devreye girer.
