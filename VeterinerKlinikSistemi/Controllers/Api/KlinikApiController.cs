using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Controllers.Api;

[ApiController]
[Route("api")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class KlinikApiController : ControllerBase
{
    private readonly IKlinikServisi _klinikServisi;

    public KlinikApiController(IKlinikServisi klinikServisi)
    {
        _klinikServisi = klinikServisi;
    }

    [HttpGet("veterinerler")]
    public async Task<ActionResult<List<VeterinerDto>>> VeterinerleriGetir(
        [FromQuery] string? uzmanlik, [FromQuery] int? hizmetId)
    {
        if (hizmetId is <= 0)
            return BadRequest(new { mesaj = "Hizmet ID pozitif olmalıdır." });
        return Ok(await _klinikServisi.VeterinerleriGetirAsync(uzmanlik, hizmetId));
    }

    [HttpGet("randevular/uygun-saatler")]
    public async Task<ActionResult<List<UygunSaatSlotDto>>> UygunSaatleriGetir(
        [FromQuery] int hizmetId, [FromQuery] DateTime? tarih)
    {
        if (hizmetId <= 0 || !tarih.HasValue)
            return BadRequest(new { mesaj = "Geçerli bir hizmetId ve tarih girin." });

        var sonuc = await _klinikServisi.UygunSaatleriGetirAsync(hizmetId, tarih.Value);
        if (!sonuc.Basarili) return HataCevabi(sonuc.Hata, sonuc.HataMesaji);
        return Ok(sonuc.UygunSlotlar);
    }

    [Authorize(Roles = "Uye")]
    [HttpPost("randevular")]
    [Consumes("application/json")]
    public async Task<ActionResult<RandevuDto>> RandevuOlustur([FromBody] RandevuOlusturApiDto istek)
    {
        var uye = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(uye)) return Unauthorized();

        var sonuc = await _klinikServisi.RandevuOlusturAsync(uye, istek.EvcilHayvanId,
            istek.HizmetId, istek.VeterinerId, istek.RandevuTarihi);
        if (!sonuc.Basarili) return HataCevabi(sonuc.Hata, sonuc.Mesaj);
        if (sonuc.Randevu == null) return Problem("Randevu bilgisi oluşturulamadı.");

        return CreatedAtAction(nameof(RandevuGetir), new { id = sonuc.Randevu.Id }, sonuc.Randevu);
    }

    [Authorize(Roles = "Admin,Veteriner,Uye")]
    [HttpGet("randevular/{id:int}")]
    public async Task<ActionResult<RandevuDto>> RandevuGetir(int id)
    {
        if (id <= 0) return BadRequest(new { mesaj = "Randevu ID pozitif olmalıdır." });
        var dto = await _klinikServisi.RandevuGetirAsync(id, User);
        if (dto == null) return NotFound(new { mesaj = "Randevu bulunamadı." });
        return Ok(dto);
    }

    [Authorize(Roles = "Admin,Veteriner,Uye")]
    [HttpGet("asilar/{hayvanId:int}")]
    public async Task<ActionResult<AsiTakvimiRaporDto>> AsiTakvimiGetir(int hayvanId)
    {
        if (hayvanId <= 0) return BadRequest(new { mesaj = "Hayvan ID pozitif olmalıdır." });
        var sonuc = await _klinikServisi.AsiTakvimiGetirByHayvanIdAsync(hayvanId, User);
        if (!sonuc.Basarili) return NotFound(new { mesaj = "Evcil hayvan bulunamadı." });
        return Ok(sonuc.Rapor);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("raporlar/hizmet-ciro")]
    public async Task<ActionResult<List<HizmetCiroRaporDto>>> HizmetCiroRaporu()
    {
        return Ok(await _klinikServisi.HizmetCiroRaporuGetirAsync());
    }

    private ActionResult HataCevabi(ServisHatasi hata, string? mesaj) => hata switch
    {
        ServisHatasi.Bulunamadi => NotFound(new { mesaj }),
        ServisHatasi.Cakisma => Conflict(new { mesaj }),
        ServisHatasi.OturumYok => Unauthorized(),
        _ => BadRequest(new { mesaj })
    };
}
