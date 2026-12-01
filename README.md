# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Ders** | Web Programlama (2026-2027 Güz) – Proje Ödevi |
| **Öğrenci 1** | B241210081 – Fatih Akbıyık – B Grubu |
| **Öğrenci 2** | _(numara)_ – _(ad soyad)_ – _(ders grubu)_ |
| **GitHub** | https://github.com/bekilefecan/VeterinerKlinikRandevuSistemi |

## Proje Hakkında

ASP.NET Core MVC ile geliştirilen bir veteriner kliniği randevu ve hasta takip sistemidir. Sistem; klinik hizmetlerini, veteriner hekimleri ve müsaitlik saatlerini, evcil hayvanların aşı ve muayene geçmişini ve hayvan sahiplerinin randevularını yönetir. Uygulama ayrıca bir yapay zekâ asistanının çağırabileceği **MCP (Model Context Protocol)** sunucusu içerir.

### Teknolojiler
ASP.NET Core MVC (.NET 10), C#, Entity Framework Core (Code First, Migration), LINQ, ASP.NET Core Identity, ModelContextProtocol.AspNetCore, SQL Server / PostgreSQL / SQLite (karar verilecek), Bootstrap 5, HTML5, CSS3, JavaScript, jQuery.

### Roller
- **Admin:** her şeyi yönetir, randevuları onaylar/reddeder.
- **Veteriner:** kendi randevularını onaylar/reddeder, muayene notu girer.
- **Üye (hayvan sahibi):** hayvanlarını ve aşılarını yönetir, randevu alır. Başka bir üyenin verisini göremez.

### Mimari kuralı
İş kuralları **tek bir `Services` katmanında** yazılır. MVC controller'ları, REST API ve MCP araçları aynı servisleri çağırır. Kural, çakışma kontrolü gibi mantığı başka yerde tekrar yazmamaktır.

---

## İş Bölümü

Toplam 20 commit: her kişi **10 commit**, hepsi **10 farklı günde** (günde en fazla 1 commit sayılır).

### Fatih: kimlik, hayvan, admin, MCP

| # | Commit | Kapsam |
|---|---|---|
| 1 | README iskeleti, .NET 10, paketler | `README.md`, `.csproj` |
| 2 | Modeller ve veritabanı | `ApplicationUser`, `Hayvan`, `AsiKaydi`, `AppDbContext`, ilk migration |
| 3 | Identity ve roller | Admin / Veteriner / Üye rolleri, admin seed |
| 4 | Kayıt ve giriş | Kayıt, giriş, çıkış sayfaları |
| 5 | Hayvan CRUD | Sahiplik kontrolü: üye yalnız kendi hayvanını görür |
| 6 | Aşı kaydı CRUD | Aşı adı, tarih, sonraki doz; yaklaşan aşılar |
| 7 | Tema | Bootstrap 5, `_Layout`, rol bazlı navbar |
| 8 | Admin paneli | Dashboard, kullanıcı ve rol yönetimi |
| 9 | MCP sunucusu | `asi_takvimi`, `uygun_saatler`, `randevu_olustur` araçları |
| 10 | MCP yetkilendirme ve rapor | Kullanıcıya özel veri, ER diyagramı, MCP ekran görüntüsü |

### Arkadaşımız: klinik, veteriner, randevu, API

| # | Commit | Kapsam |
|---|---|---|
| 1 | Klinik ve hizmet modelleri | `Klinik` (çalışma saatleri), `Hizmet` (süre, ücret) |
| 2 | Veteriner modelleri | `Veteriner`, `Uzmanlik`, `Musaitlik`, `VeterinerHizmet` |
| 3 | Klinik CRUD | Controller, view'lar, validation |
| 4 | Hizmet CRUD | Controller, view'lar, validation |
| 5 | Veteriner CRUD | Uzmanlık, verebildiği hizmetler, müsaitlik saatleri |
| 6 | `RandevuService` | Müsaitlik ve çakışma kontrolü (hizmet süresi dahil), uyarı mesajları |
| 7 | Randevu alma sayfası | Hayvan, hizmet ve hekim seçimi; fiyat ve süre kaydı |
| 8 | Onay mekanizması | Bekliyor → Onaylı / Reddedildi; veteriner onayı; muayene notu |
| 9 | REST API | Hekim listesi, uygun hekimler, aşı geçmişi; DTO ve HTTP 200/201/400/404 |
| 10 | Rapor API'si | Hizmet türüne göre randevu sayısı ve ciro (LINQ), API örnek istek/cevap |

### Birlikte (her iki commit sayısına dahil)
- Her CRUD'da **client ve server taraflı validation**.
- Her sayfada **rol ve sahiplik yetkilendirmesi**.
- Son hafta: README raporu (ekran görüntüleri, ER diyagramı, API ve MCP bölümleri).

### Bağımlılıklar (sıra önemli)
1. Fatih #1–#3 önce main'e girer (Identity ve `AppDbContext`).
2. Arkadaşımızın #1–#2'si bununla paralel yapılabilir.
3. `Randevu` modeli `Hayvan`'a bağlı, bu yüzden Fatih #2'den sonra eklenir.
4. MCP (Fatih #9) en sona yakın, `RandevuService`'e (arkadaşımız #6) ihtiyaç duyar.

---

## Çalışma Kuralları (çakışmayı önlemek için)

1. **`master`'a doğrudan push yok.** Herkes `feature/<konu>` branch'inde çalışır, Pull Request açar, diğeri inceleyip birleştirir.
2. Çalışmaya başlamadan önce: `git pull`.
3. **Ortak dosyalar:** `AppDbContext.cs`, `Program.cs`, `_Layout.cshtml`. Buralara yalnızca küçük, ayrı satırlar eklenir.
4. **Migration:** Aynı anda iki kişi migration oluşturmaz. Önce diğerine haber verilir, sonra çekilip eklenir.
5. Commit mesajları kısa ve anlamlı olur (ör. `Hayvan CRUD eklendi`).
6. **Bağlantı dizesi parolası ve API anahtarı commit'lenmez.** `user-secrets` veya `appsettings.Development.json` (git'e girmeyen) kullanılır.
7. Teslim tarihinden sonra repoda değişiklik yapılmaz.

## Yapılacaklar (genel kontrol listesi)
- [ ] Tüm varlıklar için tam CRUD (Hizmet, Veteriner, Evcil Hayvan, Aşı Kaydı, Randevu, Klinik)
- [ ] Client + server validation
- [ ] Admin paneli
- [ ] Kayıt / giriş
- [ ] 3 rol ve doğru authorization (id değiştirerek başkasının verisine erişilememeli)
- [ ] Admin: `B241210081@sakarya.edu.tr` / şifre `sau`
- [ ] REST API (LINQ, DTO, doğru HTTP kodları)
- [ ] MCP sunucusu, en az 3 araç (en az biri veri yazan)
- [ ] README raporu: tanıtım, ER diyagramı, ekran görüntüleri, API uçları ve örnek istek/cevap, MCP araçları ve istemci ekran görüntüsü
- [ ] SABİS'e 3 satırlık `.txt` yüklemesi (numara, ad soyad, GitHub adresi), her öğrenci kendi dosyasını yükler
