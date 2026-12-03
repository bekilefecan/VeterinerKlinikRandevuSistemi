using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikRandevuSistemi.Models
{
    // Bir evcil hayvana yapılmış aşı kaydı.
    public class AsiKaydi
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Aşı Adı")]
        public string AsiAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Yapıldığı Tarih")]
        public DateTime YapilmaTarihi { get; set; }

        // Tek dozluk aşılarda boş kalabilir.
        [DataType(DataType.Date)]
        [Display(Name = "Sonraki Doz Tarihi")]
        public DateTime? SonrakiDozTarihi { get; set; }

        public int HayvanId { get; set; }
        public Hayvan? Hayvan { get; set; }
    }
}
