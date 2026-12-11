using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikRandevuSistemi.ViewModels
{
    // Aşı kaydı ekleme / düzenleme formu.
    // HayvanId adresten (route) gelir ve controller'da sahiplik kontrolünden geçer.
    // Tarih kuralları (gelecek tarih, doğumdan önce, sonraki doz sırası) AsiService.KurallariDenetle'de.
    public class AsiViewModel
    {
        public int Id { get; set; }

        // Sadece ekranda göstermek ve "geri dön" linki için
        public int HayvanId { get; set; }
        public string? HayvanAdi { get; set; }

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Aşı adı 2-100 karakter olmalıdır.")]
        [Display(Name = "Aşı Adı")]
        public string AsiAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Yapıldığı Tarih")]
        public DateTime? YapilmaTarihi { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Sonraki Doz Tarihi")]
        public DateTime? SonrakiDozTarihi { get; set; }
    }
}
