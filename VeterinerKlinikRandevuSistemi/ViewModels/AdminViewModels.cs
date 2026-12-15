using VeterinerKlinikRandevuSistemi.Dtos;

namespace VeterinerKlinikRandevuSistemi.ViewModels
{
    // Yönetim paneli ana sayfası (dashboard) için özet sayılar
    public class AdminOzetViewModel
    {
        public int UyeSayisi { get; set; }
        public int VeterinerSayisi { get; set; }
        public int AdminSayisi { get; set; }
        public int KilitliHesapSayisi { get; set; }

        public int KlinikSayisi { get; set; }
        public int HizmetSayisi { get; set; }
        public int HayvanSayisi { get; set; }
        public int AsiKaydiSayisi { get; set; }
        public required HizmetRaporuDto HizmetRaporu { get; set; }

        // Türlere göre hayvan sayısı (en kalabalık tür en üstte)
        public List<TurSayisi> TurDagilimi { get; set; } = new();
    }

    public record TurSayisi(string Tur, int Sayi);

    // Kullanıcı listesindeki bir satır
    public class KullaniciSatiri
    {
        public string Id { get; set; } = string.Empty;
        public string AdSoyad { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Telefon { get; set; }
        public List<string> Roller { get; set; } = new();
        public int HayvanSayisi { get; set; }
        public DateTimeOffset? KilitBitisi { get; set; }
        public bool Kilitli { get; set; }
        public bool KendisiMi { get; set; } // Giriş yapan admin'in kendi satırı
    }

    public class KullaniciListesiViewModel
    {
        public string? Arama { get; set; }
        public string? Rol { get; set; }
        public List<KullaniciSatiri> Kullanicilar { get; set; } = new();
    }
}
