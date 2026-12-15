# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Ders** | Web Programlama (2026-2027 Güz) – Proje Ödevi |
| **Öğrenci 1** | B241210081 – Fatih Akbıyık – B Grubu |
| **Öğrenci 2** | B241210379 – Efe Can BEKİL – B grubu |
| **GitHub** | https://github.com/bekilefecan/VeterinerKlinikRandevuSistemi |

## Proje Hakkında

ASP.NET Core MVC ile geliştirilen bir veteriner kliniği randevu ve hasta takip sistemidir. Sistem; klinik hizmetlerini, veteriner hekimleri ve müsaitlik saatlerini, evcil hayvanların aşı ve muayene geçmişini ve hayvan sahiplerinin randevularını yönetir. Uygulama ayrıca bir yapay zekâ asistanının çağırabileceği **MCP (Model Context Protocol)** sunucusu içerir.

### Teknolojiler
ASP.NET Core MVC (.NET 10), C#, Entity Framework Core (Code First, Migration), LINQ, ASP.NET Core Identity, ModelContextProtocol.AspNetCore,SQLite, Bootstrap 5, HTML5, CSS3, JavaScript, jQuery.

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

| # | Commit | Kapsam | Durum |
|---|---|---|---|
| 1 | README iskeleti, .NET 10, paketler | `README.md`, `.csproj` | ✅ |
| 2 | Modeller ve veritabanı | `ApplicationUser`, `Hayvan`, `AsiKaydi`, `AppDbContext`, ilk migration | ✅ |
| 3 | Identity ve roller | Admin / Veteriner / Üye rolleri, admin seed | ✅ |
| 4 | Kayıt ve giriş | Kayıt, giriş, çıkış sayfaları | ✅ |
| 5 | Hayvan CRUD | Sahiplik kontrolü: üye yalnız kendi hayvanını görür | ✅ |
| 6 | Aşı kaydı CRUD | Aşı adı, tarih, sonraki doz; yaklaşan aşılar | ✅ |
| 7 | Tema | Bootstrap 5, `_Layout`, rol bazlı navbar | ✅ |
| 8 | Admin paneli | Dashboard, kullanıcı ve rol yönetimi | ✅ |
| 9 | MCP sunucusu | `asi_takvimi`, `uygun_saatler`, `randevu_olustur` araçları | ✅ |
| 10 | MCP yetkilendirme ve rapor | Kullanıcıya özel veri, ER diyagramı, MCP ekran görüntüsü | ✅ |

### Efe Can: klinik, veteriner, randevu, API

| # | Commit | Kapsam | Durum |
|---|---|---|---|
| 1 | Klinik ve hizmet modelleri | `Klinik` (çalışma saatleri), `Hizmet` (süre, ücret) | ✅ |
| 2 | Veteriner modelleri | `Veteriner`, `Uzmanlik`, `Musaitlik`, `VeterinerHizmet` | ✅ |
| 3 | Klinik CRUD | Controller, view'lar, validation | ✅ |
| 4 | Hizmet CRUD | Controller, view'lar, validation | ✅ |
| 5 | Veteriner CRUD | Uzmanlık, verebildiği hizmetler, müsaitlik saatleri | ✅ |
| 6 | `RandevuService` | Müsaitlik ve çakışma kontrolü (hizmet süresi dahil), uyarı mesajları | ✅ |
| 7 | Randevu alma sayfası | Hayvan, hizmet ve hekim seçimi; fiyat ve süre kaydı | ✅ |
| 8 | Onay mekanizması | Bekliyor → Onaylı / Reddedildi, muayene notu ve tamamlanma | ✅ |
| 9 | REST API | Hekim listesi, uygun hekimler, aşı geçmişi, DTO ve HTTP durum kodları | ✅ |
| 10 | Rapor API'si | Hizmet türüne göre randevu sayısı ve ciro (LINQ), API örnek istek/cevap | ✅ |

### Birlikte (her iki commit sayısına dahil)
- Her CRUD'da **client ve server taraflı validation**.
- Her sayfada **rol ve sahiplik yetkilendirmesi**.
- Son hafta: README raporu (ekran görüntüleri, ER diyagramı, API ve MCP bölümleri).

### Bağımlılıklar (sıra önemli)
1. Fatih #1–#3 önce main'e girer (Identity ve `AppDbContext`).
2. Efe Can #1–#2'si bununla paralel yapılabilir.
3. `Randevu` modeli `Hayvan`'a bağlı, bu yüzden Fatih #2'den sonra eklenir.
4. MCP (Fatih #9) en sona yakın, `RandevuService`'e (Efe Can #6) ihtiyaç duyar.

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
- [x] Randevu oluşturma, listeleme, tarih ve saat değiştirme, silme, iptal, onay/ret ve muayene notu
- [ ] Tüm formlarda istemci ve sunucu doğrulamasını gözden geçir.
- [x] Admin paneli
- [x] Kayıt / giriş
- [x] Üye kendi hayvanlarının randevularını, veteriner kendisine atanmış randevuları, admin tüm randevuları görebilir.
- [x] Admin: `B241210081@sakarya.edu.tr` / şifre `sau`
- [x] REST API (LINQ, DTO, doğru HTTP kodları)
- [x] MCP sunucusu, en az 3 araç (en az biri veri yazan)
- [ ] README raporu (ER diyagramı, MCP ve REST API bölümleri, ekran görüntüleri ve öğrenci bilgileri yazıldı; rapor API'sinin uçları ve örnek cevabı bekliyor): tanıtım, ER diyagramı, ekran görüntüleri, API uçları ve örnek istek/cevap, MCP araçları ve istemci ekran görüntüsü
- [x] **Güvenlik uyarısı (NU1902):** `Microsoft.AspNetCore.Identity.EntityFrameworkCore 10.0.15` için bildirilen açık ([GHSA-47j5-f64q-w7xc](https://github.com/advisories/GHSA-47j5-f64q-w7xc)) paketler 10.0.16'ya güncellenerek giderildi.
- [ ] SABİS'e 3 satırlık `.txt` yüklemesi (numara, ad soyad, GitHub adresi), her öğrenci kendi dosyasını yükler

---

# Rapor

## Veri Modeli (ER Diyagramı)

```mermaid
erDiagram
    ApplicationUser ||--o{ Hayvan : "sahibi (SahipId)"
    ApplicationUser ||--o| Veteriner : "hekim profili (KullaniciId)"
    Hayvan ||--o{ AsiKaydi : "aşıları"
    Hayvan ||--o{ Randevu : "randevuları"
    Klinik ||--o{ Hizmet : "sunar"
    Klinik ||--o{ Veteriner : "çalışır"
    Veteriner ||--o{ Musaitlik : "haftalık mesai"
    Veteriner }o--o{ Hizmet : "verebildiği (VeterinerHizmet)"
    Veteriner }o--o{ Uzmanlik : "uzmanlıkları"
    Veteriner ||--o{ Randevu : "randevuları"
    Hizmet ||--o{ Randevu : "hizmeti"

    ApplicationUser {
        string Id PK
        string Ad
        string Soyad
        string Email
    }
    Hayvan {
        int Id PK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        double Kilo
        string SahipId FK
    }
    AsiKaydi {
        int Id PK
        string AsiAdi
        date YapilmaTarihi
        date SonrakiDozTarihi
        int HayvanId FK
    }
    Klinik {
        int Id PK
        string Ad
        time AcilisSaati
        time KapanisSaati
    }
    Hizmet {
        int Id PK
        string Ad
        int SureDakika
        decimal Ucret
        int KlinikId FK
    }
    Veteriner {
        int Id PK
        string KullaniciId FK
        int KlinikId FK
    }
    Uzmanlik {
        int Id PK
        string Ad
    }
    Musaitlik {
        int Id PK
        int VeterinerId FK
        int Gun
        time BaslangicSaati
        time BitisSaati
    }
    Randevu {
        int Id PK
        int HayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime Baslangic
        datetime Bitis
        int SureDakika
        decimal Ucret
        int Durum
        string MuayeneNotu
    }
```

`Randevu` kaydı oluşturulduğu anda hizmetin süresini ve ücretini kopyalar; hizmet fiyatı sonradan değişse de eski randevunun ücreti değişmez.

## Randevu onayı ve muayene geçmişi

Admin veya randevunun atandığı veteriner, **Randevu yönetimi** ekranında bekleyen randevuyu onaylar ya da reddeder. Reddedilen saat yeniden uygun hale gelir.

Onaylı randevunun bitiş saati geçince ilgili veteriner **Muayene notu ekle** seçeneğini kullanır. **Kaydet ve tamamla** ile randevu **Tamamlandı** durumuna geçer. Hayvan sahibi notu **Randevularım** ekranında ve hayvanın detayındaki **Muayene geçmişi** bölümünde okuyabilir.

Üye, **Randevularım** sayfasından henüz başlamamış bekleyen veya onaylı randevusunun tarih ve saatini değiştirebilir. Seçilen saat, mevcut hekim ve kayıtlı hizmet süresiyle yeniden kontrol edilir. Tarih veya saat değişirse randevu yeniden onay bekler. Randevu numarası, hizmet ve kayıtlı ücret korunur.

Üye, henüz başlamamış bekleyen veya iptal edilmiş kendi randevusunu kalıcı olarak silebilir. Onaylı bir randevuyu silmek için önce iptal etmek gerekir. Tamamlanan muayeneler ve muayene notları geçmişte kalır.

## Yetkilendirme Özeti

- Roller: **Admin**, **Veteriner**, **Üye**. Kayıt olan herkes Üye olur.
- Üye yalnızca kendi hayvanını, aşısını ve randevusunu görür. Sorgular `SahipId == giriş yapan kullanıcı` ile süzülür; başkasının kaydı `404` döner (varlığı bile belli olmaz). `SahipId` hiçbir formdan alınmaz, oturumdan okunur. Randevuyu yalnızca sahibi iptal edebilir (başlamamış, bekleyen veya onaylı randevu; saat hemen serbest kalır).
- Veteriner yalnızca **kendisine atanmış** randevuları görür, onaylar, reddeder ve muayene notu girer; başkasının randevusu `404` döner. Admin tüm randevulara karar verebilir ama muayene notu giremez. Karar tek `UPDATE` ile verildiği için aynı anda gelen iki istekten yalnızca biri etkili olur.
- Randevu durumları: Bekliyor, Onaylı, Reddedildi, Tamamlandı, İptal edildi.
- Tüm `POST` işlemleri antiforgery token ister; `Authorize(Roles = ...)` ile rol kontrolü yapılır.

## REST API

Uygulamaya giriş yaptıktan sonra aşağıdaki GET adreslerini aynı tarayıcıda açabilirsiniz. Oturumsuz istekler `401`, rolü yetersiz olanlar `403` alır. Aşı işlemleri yalnızca üyenin kendi hayvanları için geçerlidir.

| Yöntem | Adres | Sonuç |
|---|---|---|
| GET | `/api/veterinerler` | Hekimler, uzmanlıkları ve sundukları hizmetler. Klinik filtresi için `?klinikId=1` eklenebilir. |
| GET | `/api/veterinerler/uygun?hizmetId=1&tarih=2026-12-15` | Seçilen gün için uygun hekimler ve hizmetin başlayabileceği saat aralıkları. İki sınır da dahildir. |
| GET | `/api/hayvanlar/1/asilar` | Aşı geçmişi ve her aşının son kaydına göre bekleyen dozlar. |
| GET | `/api/hayvanlar/1/asilar/3` | Tek aşı kaydı. |
| POST | `/api/hayvanlar/1/asilar` | Yeni aşı kaydı. Başarılı olursa `201 Created` ve kaydın adresini içeren `Location` başlığı döner. |
| GET | `/api/raporlar/hizmetler` | Hizmet adına göre randevu sayıları ve ciro. Yalnızca admin erişebilir. |

Örnek aramada tarih olarak bugünü veya ilerideki bir günü, hizmet için hekim listesinden aldığınız kimliği kullanın. Örneğin 45 dakikalık bir hizmet için 10.00–10.45 arası doluysa `GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-15` isteği şu yapıda bir `200 OK` yanıtı verebilir.

```json
[{
  "id": 1,
  "adSoyad": "Zeynep Kaya",
  "saatler": [
    { "ilkBaslangic": "09:00:00", "sonBaslangic": "09:15:00" },
    { "ilkBaslangic": "10:45:00", "sonBaslangic": "11:15:00" }
  ]
}]
```

Aşı eklemek için oturum çereziyle birlikte sayfadaki `__RequestVerificationToken` alanının değerini `RequestVerificationToken` başlığında gönderin. Örnek `application/json` gövdesi aşağıdadır.

```json
{"asiAdi":"Karma","yapilmaTarihi":"2026-12-10","sonrakiDozTarihi":"2027-01-10"}
```

Eksik veya geçersiz parametreler `400`, bulunamayan hizmetler ve üyeye ait olmayan hayvan veya aşı kayıtları `404` döndürür.

### Hizmet raporu

Admin olarak **Yönetim Paneli → Hizmet raporu** bölümünde tüm kliniklerin özetini görebilirsiniz. **JSON** bağlantısı aynı raporun durumlara göre dağılımını da gösterir.

`GET /api/raporlar/hizmetler?baslangic=2026-12-01&bitis=2026-12-31`

- `baslangic` ve `bitis` isteğe bağlıdır. Randevunun başladığı gün esas alınır ve iki sınır da dahildir. Tek klinik için `klinikId=1` filtresi eklenebilir.
- LINQ sorgusu aynı adlı hizmetleri klinikler arasında birleştirir. Randevu sayısına tüm durumlar dahildir. Ciro yalnızca tamamlanan randevuların, randevu alınırken kaydedilen ücretlerinin TL cinsinden toplamıdır. Sonradan yapılan tarife değişiklikleri bu tutarı etkilemez.
- Geçersiz tarih, ters tarih aralığı veya pozitif olmayan klinik numarası `400` döndürür. Eşleşme yoksa `200 OK` ile boş bir hizmet listesi ve sıfır toplamlar gelir.

Örneğin aralık ayındaki 8 randevunun 4'ü tamamlandıysa yanıt şöyle olabilir.

```json
{
  "hizmetler": [
    {
      "hizmetAdi": "Muayene", "randevuSayisi": 6,
      "bekliyor": 1, "onayli": 1, "reddedildi": 1, "iptal": 1,
      "tamamlandi": 2, "ciro": 226.25
    },
    {
      "hizmetAdi": "Aşı", "randevuSayisi": 2,
      "bekliyor": 0, "onayli": 0, "reddedildi": 0, "iptal": 0,
      "tamamlandi": 2, "ciro": 100.30
    }
  ],
  "toplamRandevu": 8,
  "toplamCiro": 326.55
}
```

## MCP Sunucusu

Uygulama `/mcp` adresinde **Streamable HTTP** MCP sunucusu sunar (`ModelContextProtocol.AspNetCore`). Bir yapay zekâ asistanı (Claude Desktop, VS Code, MCP Inspector) bu araçlarla kullanıcının hayvan, aşı ve randevu bilgilerine ulaşır.

### Yetkilendirme

| Konu | Çözüm |
|---|---|
| Uç koruması | `/mcp` yalnızca `McpAnahtari` şemasıyla ve **Üye** rolüyle erişilir. Anahtarsız, yanlış anahtarlı ve yalnızca tarayıcı çerezli istek `401` alır. |
| Anahtar | Üye, sitedeki **Asistan Erişimi** sayfasından (`/Hesap/McpAnahtari`) kişisel anahtar oluşturur. Anahtar yalnızca bir kez gösterilir. |
| Saklama | Veritabanında anahtarın kendisi değil **SHA-256 özeti** tutulur (Identity'nin `AspNetUserTokens` tablosu). Yeni anahtar eskisini geçersiz kılar; anahtar iptal edilebilir. |
| Kilitli hesap | Admin hesabı kilitlerse anahtar da çalışmaz. |
| Veri ayrımı | Araçlar kullanıcıyı anahtardan bulur; hiçbir araç `kullaniciId` parametresi almaz. Hayvan adı yalnızca kullanıcının **kendi** hayvanları arasında aranır; başkasının hayvanı "bulunamadı" olur. |
| İş kuralları | Araçlar MVC sayfalarıyla **aynı servisleri** çağırır (`IAsiService`, `IRandevuService`); kural tekrar yazılmaz. |

### Araçlar

| Araç | Tür | Açıklama |
|---|---|---|
| `hayvanlarim` | okuma | Kullanıcının hayvanlarını listeler |
| `asi_takvimi(hayvanAdi)` | okuma | Geçmiş aşılar ve yaklaşan / gecikmiş dozlar. Örnek soru: "Pamuk'un bir sonraki aşısı ne zaman?" |
| `asi_kaydi_ekle(hayvanAdi, asiAdi, yapilmaTarihi, sonrakiDozTarihi?)` | **yazma** | Aşı kaydı ekler (tarih gelecekte / doğumdan önce olamaz, sonraki doz sonra olmalı) |
| `uygun_saatler(hizmetAdi, tarih, klinikAdi?)` | okuma | Hizmet için o günün uygun saatlerini hekim hekim verir (mesai, klinik saatleri ve dolu randevular hesaba katılır) |
| `randevu_olustur(hayvanAdi, hizmetId, veterinerId, baslangic)` | **yazma** | Kullanıcının hayvanı için randevu açar (durum: Bekliyor). Çakışma / mesai kuralları web sitesiyle aynıdır |

Tarihler `yyyy-MM-dd`, saatler `yyyy-MM-dd HH:mm` biçimindedir. Hatalar `isError` ile ve Türkçe açıklamayla döner.

### Örnek çağrılar

`uygun_saatler` (`hizmetAdi: "muayene"`, `tarih: "2026-12-14"`):

```json
{"hizmetId":2,"hizmet":"Muayene","klinik":"TestKlinik","sureDakika":30,"ucretTl":250.0,"tarih":"2026-12-14",
 "uygunHekimSayisi":1,"hekimler":[{"veterinerId":2,"veteriner":"Dr. Zeynep Hekim",
 "uygunAraliklar":[{"ilkBaslangic":"2026-12-14 09:00","sonBaslangic":"2026-12-14 11:30"}]}]}
```

`randevu_olustur` (`hayvanAdi: "Pamuk"`, `hizmetId: 2`, `veterinerId: 2`, `baslangic: "2026-12-14 10:00"`):

```json
{"mesaj":"Pamuk için randevu oluşturuldu; hekim onayı bekleniyor.","randevuId":3,"hayvan":"Pamuk",
 "baslangic":"2026-12-14 10:00","bitis":"2026-12-14 10:30","sureDakika":30,"ucretTl":250.0,"durum":"Bekliyor"}
```

Aynı hekime `10:15` için ikinci çağrı (çakışma) hata döner:
`Randevu oluşturulamadı: Seçilen saat ve hizmet süresi hekimin başka bir randevusuyla çakışıyor.`

### Bağlanma (MCP Inspector)

1. Üye olarak giriş yapın, **Asistan Erişimi** sayfasından anahtar oluşturun.
2. `npx @modelcontextprotocol/inspector` komutunu çalıştırın.
3. *Transport Type*: Streamable HTTP, *URL*: `http://localhost:5000/mcp` (kendi portunuz), başlık: `Authorization: Bearer vk_...`
4. *Tools* sekmesinden araçları listeleyip çalıştırın.

### MCP İstemci Ekran Görüntüleri (MCP Inspector)

Anahtar, `Authorization: Bearer vk_...` başlığı olarak istemciye girilmiştir. Aşağıdaki çağrılar gerçek sunucuya karşı yapılmıştır.

**Bağlantı kuruldu (sunucu adı `VeterinerKlinikRandevuSistemi`, MCP 2025-11-25):**

![MCP Inspector bağlantı](docs/ekran-goruntuleri/17-mcp-inspector-baglanti.png)

**5 araç listelenir** (`asi_kaydi_ekle`, `asi_takvimi`, `hayvanlarim`, `randevu_olustur`, `uygun_saatler`):

![MCP araç listesi](docs/ekran-goruntuleri/18-mcp-arac-listesi.png)

**`asi_takvimi`: "Pamuk'un bir sonraki aşısı ne zaman?":**

![asi_takvimi](docs/ekran-goruntuleri/20-mcp-asi-takvimi.png)

**`uygun_saatler`: hizmet için o günün uygun saatleri:**

![uygun_saatler](docs/ekran-goruntuleri/21-mcp-uygun-saatler.png)

**`randevu_olustur` (veri yazan araç): randevu "Bekliyor" olarak açılır:**

![randevu_olustur](docs/ekran-goruntuleri/22-mcp-randevu-olustur.png)

**Çakışan saatte hata döner (kural web sitesiyle aynı serviste):**

![randevu çakışma hatası](docs/ekran-goruntuleri/23-mcp-randevu-cakisma-hatasi.png)

Diğer araç: `hayvanlarim` → [ekran görüntüsü](docs/ekran-goruntuleri/19-mcp-hayvanlarim.png).

## Uygulama Ekran Görüntüleri

Arayüz, kullanıcıya **PatiRota** adıyla gösterilir (Bootstrap 5 üzerine özel tema, Manrope yazı tipi). Ekran görüntüleri, örnek verilerle doldurulmuş ayrı bir demo veritabanından alınmıştır; görüntülerdeki MCP anahtarı bu geçici veritabanına aittir.

### Kayıt, giriş ve doğrulama

| | |
|---|---|
| ![Ana sayfa](docs/ekran-goruntuleri/01-ana-sayfa.png) | ![Giriş](docs/ekran-goruntuleri/02-giris.png) |
| Ana sayfa | Giriş |
| ![Kayıt doğrulama](docs/ekran-goruntuleri/03-kayit-dogrulama-hatalari.png) | ![Hayvan ekle doğrulama](docs/ekran-goruntuleri/05-hayvan-ekle-dogrulama.png) |
| Kayıt formunda client taraflı doğrulama | Hayvan ekleme formunda doğrulama |

### Üye: hayvan, aşı ve randevu

| | |
|---|---|
| ![Hayvanlarım](docs/ekran-goruntuleri/04-hayvanlarim.png) | ![Aşı takvimi](docs/ekran-goruntuleri/06-asi-takvimi.png) |
| Hayvanlarım | Aşı takvimi (gecikmiş / yaklaşan / planlı) |
| ![Randevu al](docs/ekran-goruntuleri/07-randevu-al-uygun-saatler.png) | ![Randevularım](docs/ekran-goruntuleri/08-randevularim.png) |
| Randevu alma: uygun saatler hekim hekim | Randevularım |
| ![Asistan erişimi](docs/ekran-goruntuleri/09-asistan-erisimi-anahtar.png) | |
| MCP anahtarı, yalnızca bir kez gösterilir | |

### Yetkilendirme

| | |
|---|---|
| ![Başkasının hayvanı 404](docs/ekran-goruntuleri/10-baskasinin-hayvani-404.png) | ![Erişim engellendi](docs/ekran-goruntuleri/11-yetkisiz-sayfa-erisim-engellendi.png) |
| Başka üyenin hayvanının id'si URL'ye yazılınca **404** | Üye, admin sayfasına girince erişim engeli |

### Admin paneli ve yönetim ekranları

| | |
|---|---|
| ![Admin paneli](docs/ekran-goruntuleri/12-admin-paneli.png) | ![Kullanıcılar](docs/ekran-goruntuleri/13-admin-kullanicilar.png) |
| Yönetim paneli | Kullanıcı ve rol yönetimi |
| ![Klinikler](docs/ekran-goruntuleri/14-klinikler.png) | ![Hizmetler](docs/ekran-goruntuleri/15-hizmetler.png) |
| Klinikler | Hizmetler |
| ![Veterinerler](docs/ekran-goruntuleri/16-veterinerler.png) | |
| Veterinerler | |

