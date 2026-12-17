# Uçtan uca testler

Çalışan uygulamaya HTTP ile istek atan Python betikleridir (yalnızca standart kütüphane, `pip install` gerekmez). Kayıt, giriş, yetki, form kurcalama ve MCP çağrılarını gerçek uygulama üzerinde dener. Test verisini `@test.com` uzantılı hesaplar ve `TestKlinik*` kliniklerle oluşturur, bitince siler. Testleri ayrı bir SQLite dosyasında ve hazır sunum verileri kapalıyken çalıştırın.

## Çalıştırma

```bash
# 1) Uygulamayı 5199 portunda başlatın (ayrı terminalde)
cd VeterinerKlinikRandevuSistemi
dotnet run -- --urls http://localhost:5199 --DemoVeri:Etkin=false --ConnectionStrings:DefaultConnection "Data Source=patirota-test.db"

# 2) Repo kökünden, SQLite dosyasının yolunu vererek her betiği çalıştırın
python3 -I tests/randevu_sahiplik_test.py "$PWD/VeterinerKlinikRandevuSistemi/patirota-test.db"
```

Her betik `GEÇTİ` / `KALDI` satırları yazar, sonda `KALAN HATA: 0` görünmelidir.

| Betik | Ne sınar |
|---|---|
| `tema_test.py` | Rol bazlı menü (anonim / üye / admin) |
| `admin_test.py` | Admin paneli: sayılar, kullanıcı listesi, kilitleme, yetki |
| `randevu_sahiplik_test.py` | Randevu: başkasının hayvanı, form kurcalama, çakışma, eşzamanlı iki istek |
| `randevu_onay_iptal_test.py` | Randevu onay/ret, muayene notu, üye iptali, tarih ve saat değiştirme, silme, sahiplik, çakışma ve bağlı kayıtlar silinirken geçmişin korunması |
| `api_test.py` | REST API: 401/403/404/400/201 kodları, aşı geçmişine sahiplik, antiforgery, hekim listesi ve uygun saat uçları |
| `mcp_test.py` | MCP yetkilendirme (401), anahtar yaşam döngüsü, aşı araçları, kullanıcı ayrımı |
| `mcp_randevu_test.py` | MCP `uygun_saatler` ve `randevu_olustur` araçları |

## Notlar
- Betikler veritabanına doğrudan SQLite ile veri ekler/siler; yalnızca **yerel geliştirme** veritabanında çalıştırın.
- Hesaplar `@test.com` ile biten e-postalardır; bu uzantıyı gerçek hesaplar için kullanmayın.
- Betikler adres olarak `http://localhost:5199` kullanır.

## Hizmet raporu testi

`rapor_test.py` kendi sunucusunu ve geçici SQLite veritabanını oluşturur. Yerel veritabanı yolu veya açık bir sunucu gerekmez. Proje kökünde şu komutları çalıştırın.

```bash
dotnet build VeterinerKlinikRandevuSistemi
python -I tests/rapor_test.py
```

Test, admin yetkisini, tarih ve klinik filtrelerini, durum sayılarını, tarife değişikliğinden sonra ciroyu ve paneldeki toplamı denetler.
