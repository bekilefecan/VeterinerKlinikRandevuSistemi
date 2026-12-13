using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using VeterinerKlinikRandevuSistemi.Models;

namespace VeterinerKlinikRandevuSistemi.ViewModels;

public class MuayeneForm
{
    [BindNever, ValidateNever]
    public Randevu Randevu { get; set; } = null!;

    [Display(Name = "Muayene notu")]
    [Required(ErrorMessage = "Muayene notunu girin.")]
    [StringLength(Randevu.NotSiniri, ErrorMessage = "Muayene notu en fazla {1} karakter olabilir.")]
    public string MuayeneNotu { get; set; } = "";
}
