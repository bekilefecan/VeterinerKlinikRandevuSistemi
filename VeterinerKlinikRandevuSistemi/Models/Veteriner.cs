using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace VeterinerKlinikRandevuSistemi.Models;

[Index(nameof(KullaniciId), IsUnique = true)]
public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Veterinerin kullanıcı hesabını seçmelisiniz.")]
    public string KullaniciId { get; set; } = string.Empty;
    public ApplicationUser? Kullanici { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Bir klinik seçmelisiniz.")]
    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    public ICollection<Uzmanlik> Uzmanliklar { get; set; } = new List<Uzmanlik>();
    public ICollection<Musaitlik> Musaitlikler { get; set; } = new List<Musaitlik>();
    public ICollection<VeterinerHizmet> VeterinerHizmetler { get; set; } = new List<VeterinerHizmet>();
}
