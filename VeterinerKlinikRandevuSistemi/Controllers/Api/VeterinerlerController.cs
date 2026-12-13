using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Dtos;
using VeterinerKlinikRandevuSistemi.Services;

namespace VeterinerKlinikRandevuSistemi.Controllers.Api;

[ApiController]
[Authorize]
[Route("api/veterinerler")]
public class VeterinerlerController(AppDbContext db, IRandevuService randevu, TimeProvider saat) : ControllerBase
{
    [HttpGet]
    public Task<List<VeterinerDto>> Liste([Range(1, int.MaxValue)] int? klinikId)
    {
        var hekimler = db.Veterinerler.AsNoTracking();
        if (klinikId.HasValue)
            hekimler = hekimler.Where(v => v.KlinikId == klinikId);

        return hekimler.AsSplitQuery()
            .OrderBy(v => v.Kullanici!.Ad).ThenBy(v => v.Kullanici!.Soyad).ThenBy(v => v.Id)
            .Select(v => new VeterinerDto(v.Id, v.Kullanici!.Ad + " " + v.Kullanici.Soyad,
                v.KlinikId, v.Klinik!.Ad,
                v.Uzmanliklar.OrderBy(u => u.Ad).Select(u => u.Ad).ToList(),
                v.VeterinerHizmetler.Where(vh => vh.Hizmet!.KlinikId == v.KlinikId)
                    .OrderBy(vh => vh.Hizmet!.Ad)
                    .Select(vh => new HekimHizmetiDto(vh.HizmetId, vh.Hizmet!.Ad,
                        vh.Hizmet.SureDakika, vh.Hizmet.Ucret)).ToList()))
            .ToListAsync();
    }

    [HttpGet("uygun")]
    public async Task<ActionResult<List<UygunVeterinerDto>>> Uygun(
        [BindRequired, Range(1, int.MaxValue)] int hizmetId, [Required] DateOnly? tarih)
    {
        if (tarih < DateOnly.FromDateTime(saat.GetLocalNow().DateTime))
            return Problem(statusCode: 400, title: "Geçmiş bir tarih seçilemez.");
        if (!await db.Hizmetler.AnyAsync(h => h.Id == hizmetId))
            return NotFound();

        var araliklar = await randevu.UygunSaatlerAsync(hizmetId, tarih!.Value);
        var saatler = araliklar.ToLookup(a => a.VeterinerId);
        var ids = saatler.Select(g => g.Key).ToArray();
        var hekimler = await db.Veterinerler.Where(v => ids.Contains(v.Id))
            .OrderBy(v => v.Kullanici!.Ad).ThenBy(v => v.Kullanici!.Soyad).ThenBy(v => v.Id)
            .Select(v => new { v.Id, AdSoyad = v.Kullanici!.Ad + " " + v.Kullanici.Soyad })
            .ToListAsync();

        return hekimler.Select(v => new UygunVeterinerDto(v.Id, v.AdSoyad,
            saatler[v.Id].Select(a => new BaslangicAraligiDto(
                TimeOnly.FromDateTime(a.IlkBaslangic), TimeOnly.FromDateTime(a.SonBaslangic))).ToList())).ToList();
    }
}
