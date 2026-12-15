using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Dtos;
using VeterinerKlinikRandevuSistemi.Models;
using VeterinerKlinikRandevuSistemi.Services;

namespace VeterinerKlinikRandevuSistemi.Controllers.Api;

[ApiController]
[Authorize(Roles = Roller.Uye)]
[Route("api/hayvanlar/{hayvanId:int}/asilar")]
public class AsilarController(AppDbContext db, UserManager<ApplicationUser> users, IAsiService asi) : ControllerBase
{
    private string SahipId => users.GetUserId(User)!;

    [HttpGet]
    public async Task<ActionResult<AsiTakvimiDto>> Takvim(int hayvanId)
    {
        if (!await db.Hayvanlar.AnyAsync(h => h.Id == hayvanId && h.SahipId == SahipId))
            return NotFound();

        var gecmis = await asi.GecmisAsync(SahipId, hayvanId);
        var dozlar = await asi.BekleyenDozlarAsync(SahipId, hayvanId);
        return new AsiTakvimiDto(gecmis.Select(AsiDto.Kayittan).ToList(),
            dozlar.Select(d => new DozDto(d.AsiAdi, DateOnly.FromDateTime(d.SonrakiDozTarihi),
                d.KalanGun, d.Durum.ToString())).ToList());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AsiDto>> Detay(int hayvanId, int id)
    {
        var kayit = await db.AsiKayitlari.AsNoTracking().SingleOrDefaultAsync(a =>
            a.Id == id && a.HayvanId == hayvanId && a.Hayvan!.SahipId == SahipId);
        return kayit == null ? NotFound() : AsiDto.Kayittan(kayit);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<AsiDto>> Ekle(int hayvanId, AsiEkleDto istek)
    {
        var sonuc = await asi.EkleAsync(SahipId, hayvanId, istek.AsiAdi,
            istek.YapilmaTarihi!.Value.ToDateTime(TimeOnly.MinValue),
            istek.SonrakiDozTarihi?.ToDateTime(TimeOnly.MinValue));
        if (!sonuc.Basarili)
        {
            if (sonuc.Hatalar.Any(h => h.Alan == nameof(AsiKaydi.HayvanId))) return NotFound();
            foreach (var hata in sonuc.Hatalar)
                ModelState.AddModelError(hata.Alan, hata.Mesaj);
            return ValidationProblem(ModelState);
        }

        var dto = AsiDto.Kayittan(sonuc.Kayit!);
        return CreatedAtAction(nameof(Detay), new { hayvanId, id = dto.Id }, dto);
    }
}
