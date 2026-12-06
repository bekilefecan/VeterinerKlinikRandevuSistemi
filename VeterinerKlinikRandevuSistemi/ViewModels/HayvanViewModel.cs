using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikRandevuSistemi.ViewModels
{
    // Hayvan ekleme / düzenleme formu.
    // SahipId bilerek formda YOK: sahibi her zaman giriş yapmış kullanıcıdır,
    // kullanıcıdan gelen bir değere güvenilmez (overposting koruması).
    public class HayvanViewModel : IValidatableObject
    {
        public static readonly string[] Turler =
            { "Kedi", "Köpek", "Kuş", "Tavşan", "Hamster", "Balık", "Sürüngen", "Diğer" };

        public int Id { get; set; }

        [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Ad 2-50 karakter olmalıdır.")]
        [Display(Name = "Adı")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tür seçiniz.")]
        [Display(Name = "Türü")]
        public string Tur { get; set; } = string.Empty;

        [StringLength(50, ErrorMessage = "Irk en fazla 50 karakter olabilir.")]
        [Display(Name = "Irkı")]
        public string? Irk { get; set; }

        [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Doğum Tarihi")]
        public DateTime? DogumTarihi { get; set; }

        [Required(ErrorMessage = "Kilo zorunludur.")]
        [Range(0.01, 500, ErrorMessage = "Kilo 0.01 ile 500 arasında olmalıdır.")]
        [Display(Name = "Kilo (kg)")]
        public double? Kilo { get; set; }

        // İsteğe bağlı fotoğraf (jpg, png, webp - en fazla 2 MB)
        [Display(Name = "Fotoğraf")]
        public IFormFile? Fotograf { get; set; }

        // Düzenlerken mevcut fotoğrafı göstermek için
        public string? MevcutFotograf { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (!string.IsNullOrEmpty(Tur) && !Turler.Contains(Tur))
                yield return new ValidationResult("Geçersiz tür seçildi.", new[] { nameof(Tur) });

            if (DogumTarihi.HasValue && DogumTarihi.Value.Date > DateTime.Today)
                yield return new ValidationResult("Doğum tarihi gelecekte olamaz.", new[] { nameof(DogumTarihi) });

            if (DogumTarihi.HasValue && DogumTarihi.Value.Year < 1990)
                yield return new ValidationResult("Doğum tarihi 1990'dan önce olamaz.", new[] { nameof(DogumTarihi) });
        }
    }
}
