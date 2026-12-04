using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikRandevuSistemi.Models;

public class Musaitlik : IValidatableObject
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Bir veteriner seçmelisiniz.")]
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [EnumDataType(typeof(DayOfWeek), ErrorMessage = "Haftanın geçerli bir gününü seçmelisiniz.")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Başlangıç saati")]
    [DataType(DataType.Time)]
    public TimeOnly BaslangicSaati { get; set; }

    [Display(Name = "Bitiş saati")]
    [DataType(DataType.Time)]
    public TimeOnly BitisSaati { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (BitisSaati <= BaslangicSaati)
        {
            yield return new ValidationResult("Bitiş saati başlangıç saatinden sonra olmalıdır.",
                new[] { nameof(BitisSaati) });
        }
    }
}
