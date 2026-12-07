using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikRandevuSistemi.ViewModels
{
    // Aşı kaydı ekleme / düzenleme formu.
    // HayvanId adresten (route) gelir ve controller'da sahiplik kontrolünden geçer.
    public class AsiViewModel : IValidatableObject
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

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (YapilmaTarihi.HasValue && YapilmaTarihi.Value.Date > DateTime.Today)
                yield return new ValidationResult("Yapıldığı tarih gelecekte olamaz.",
                    new[] { nameof(YapilmaTarihi) });

            if (YapilmaTarihi.HasValue && SonrakiDozTarihi.HasValue &&
                SonrakiDozTarihi.Value.Date <= YapilmaTarihi.Value.Date)
                yield return new ValidationResult("Sonraki doz tarihi, yapıldığı tarihten sonra olmalıdır.",
                    new[] { nameof(SonrakiDozTarihi) });
        }
    }
}
