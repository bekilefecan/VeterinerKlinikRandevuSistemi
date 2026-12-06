using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VeterinerKlinikRandevuSistemi.Models;

public class Hizmet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Hizmet adı en fazla 100 karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;

    [Display(Name = "Süre (dakika)")]
    [Range(1, int.MaxValue, ErrorMessage = "Hizmet süresi en az bir dakika olmalıdır.")]
    public int SureDakika { get; set; }

    [Display(Name = "Ücret (TL)")]
    [BindRequired]
    [Range(typeof(decimal), "0", "79228162514264337593543950335", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Ücret negatif olamaz.")]
    public decimal Ucret { get; set; }

    [Display(Name = "Klinik")]
    [Range(1, int.MaxValue, ErrorMessage = "Bir klinik seçmelisiniz.")]
    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }
}
