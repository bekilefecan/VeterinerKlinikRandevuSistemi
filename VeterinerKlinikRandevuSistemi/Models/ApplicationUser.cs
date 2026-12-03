using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinikRandevuSistemi.Models
{
    // Sisteme giriş yapan her kullanıcı (Admin, Veteriner, Üye).
    // IdentityUser'dan gelen alanlara (Email, PasswordHash vb.) ad-soyad ekliyoruz.
    public class ApplicationUser : IdentityUser
    {
        [Required(ErrorMessage = "Ad zorunludur.")]
        [StringLength(50)]
        [Display(Name = "Ad")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Soyad zorunludur.")]
        [StringLength(50)]
        [Display(Name = "Soyad")]
        public string Soyad { get; set; } = string.Empty;

        // Bir üyenin birden fazla evcil hayvanı olabilir (1 - N).
        public ICollection<Hayvan> Hayvanlar { get; set; } = new List<Hayvan>();
    }
}
