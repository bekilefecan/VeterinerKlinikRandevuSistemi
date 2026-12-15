using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikRandevuSistemi.Dtos;
using VeterinerKlinikRandevuSistemi.Models;
using VeterinerKlinikRandevuSistemi.Services;

namespace VeterinerKlinikRandevuSistemi.Controllers.Api;

[ApiController]
[Authorize(Roles = Roller.Admin)]
[Route("api/raporlar")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class RaporlarController(RaporService rapor) : ControllerBase
{
    [HttpGet("hizmetler")]
    public async Task<ActionResult<HizmetRaporuDto>> Hizmetler(DateOnly? baslangic,
        DateOnly? bitis, [Range(1, int.MaxValue)] int? klinikId, CancellationToken cancellationToken)
    {
        if (baslangic > bitis)
            return Problem(statusCode: 400, title: "Başlangıç tarihi bitiş tarihinden sonra olamaz.");

        return await rapor.HizmetRaporuAsync(baslangic, bitis, klinikId, cancellationToken);
    }
}
