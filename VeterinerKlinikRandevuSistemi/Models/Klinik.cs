using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikRandevuSistemi.Models;

public class Klinik : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Klinik adı en fazla 100 karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;

    [Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired]
    [DataType(DataType.Time)]
    [Display(Name = "Açılış saati")]
    public TimeOnly AcilisSaati { get; set; }

    [Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired]
    [DataType(DataType.Time)]
    [Display(Name = "Kapanış saati")]
    public TimeOnly KapanisSaati { get; set; }

    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (KapanisSaati <= AcilisSaati)
        {
            yield return new ValidationResult("Kapanış saati açılış saatinden sonra olmalıdır.",
                new[] { nameof(KapanisSaati) });
        }
    }
}
