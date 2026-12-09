using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinerKlinikRandevuSistemi.ViewModels;

public class VeterinerForm
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Kullanıcı hesabı seçin.")]
    public string KullaniciId { get; set; } = "";

    [Range(1, int.MaxValue, ErrorMessage = "Klinik seçin.")]
    public int KlinikId { get; set; }

    public string? Uzmanliklar { get; set; }
    public int[] HizmetIdleri { get; set; } = [];
    public List<SelectListItem> Hesaplar { get; set; } = [];
    public List<SelectListItem> Klinikler { get; set; } = [];
    public List<SelectListItem> Hizmetler { get; set; } = [];
}
