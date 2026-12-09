using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikRandevuSistemi.ViewModels;

public class MusaitlikForm
{
    [Required, EnumDataType(typeof(DayOfWeek))]
    public DayOfWeek? Gun { get; set; }
    [Required]
    public TimeOnly? BaslangicSaati { get; set; }
    [Required]
    public TimeOnly? BitisSaati { get; set; }
}
