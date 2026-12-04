using Microsoft.EntityFrameworkCore;

namespace VeterinerKlinikRandevuSistemi.Models;

[PrimaryKey(nameof(VeterinerId), nameof(HizmetId))]
public class VeterinerHizmet
{
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }
}
