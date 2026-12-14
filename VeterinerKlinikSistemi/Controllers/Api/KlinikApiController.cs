using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Controllers.Api
{
    [ApiController]
    [Route("api")]
    public class KlinikApiController : ControllerBase
    {
        private readonly IKlinikServisi _klinikServisi;
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;

        public KlinikApiController(IKlinikServisi klinikServisi, UserManager<Kullanici> kullaniciYoneticisi)
        {
            _klinikServisi = klinikServisi;
            _kullaniciYoneticisi = kullaniciYoneticisi;
        }

        // GET: /api/veterinerler?uzmanlik=egzotik&hizmetId=1
        [HttpGet("veterinerler")]
        public async Task<ActionResult<List<VeterinerDto>>> VeterinerleriGetir([FromQuery] string? uzmanlik, [FromQuery] int? hizmetId)
        {
            var liste = await _klinikServisi.VeterinerleriGetirAsync(uzmanlik, hizmetId);
            return Ok(liste);
        }

        // GET: /api/randevular/uygun-saatler?hizmetId=1&tarih=2026-12-20
        [HttpGet("randevular/uygun-saatler")]
        public async Task<ActionResult<List<UygunSaatSlotDto>>> UygunSaatleriGetir([FromQuery] int hizmetId, [FromQuery] DateTime? tarih)
        {
            if (hizmetId <= 0 || !tarih.HasValue)
            {
                return BadRequest(new { mesaj = "hizmetId ve tarih parametreleri zorunludur." });
            }

            var sonuc = await _klinikServisi.UygunSaatleriGetirAsync(hizmetId, tarih.Value);
            if (!sonuc.Basarili)
            {
                return NotFound(new { mesaj = sonuc.HataMesaji });
            }

            return Ok(sonuc.UygunSlotlar);
        }

        // POST: /api/randevular
        [Authorize]
        [HttpPost("randevular")]
        public async Task<ActionResult<RandevuDto>> RandevuOlustur([FromBody] RandevuOlusturApiDto istek)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var kullaniciId = _kullaniciYoneticisi.GetUserId(User);
            if (string.IsNullOrEmpty(kullaniciId))
            {
                return Unauthorized();
            }

            var sonuc = await _klinikServisi.RandevuOlusturAsync(
                kullaniciId, istek.EvcilHayvanId, istek.HizmetId, istek.VeterinerId, istek.RandevuTarihi);

            if (!sonuc.Basarili)
            {
                return BadRequest(new { mesaj = sonuc.Mesaj });
            }

            return CreatedAtAction(nameof(AsiTakvimiGetir), new { hayvanId = istek.EvcilHayvanId }, sonuc.Randevu);
        }

        // GET: /api/asilar/5
        [Authorize]
        [HttpGet("asilar/{hayvanId:int}")]
        public async Task<ActionResult<AsiTakvimiRaporDto>> AsiTakvimiGetir(int hayvanId)
        {
            var kullaniciId = _kullaniciYoneticisi.GetUserId(User);
            bool yetkiliPersonel = User.IsInRole("Admin") || User.IsInRole("Veteriner");

            var sonuc = await _klinikServisi.AsiTakvimiGetirByHayvanIdAsync(
                hayvanId, yetkiliPersonel ? null : kullaniciId);

            if (!sonuc.Basarili)
            {
                return NotFound(new { mesaj = sonuc.HataMesaji });
            }

            return Ok(sonuc.Rapor);
        }

        // GET: /api/raporlar/hizmet-ciro
        [HttpGet("raporlar/hizmet-ciro")]
        public async Task<ActionResult<List<HizmetCiroRaporDto>>> HizmetCiroRaporu()
        {
            var rapor = await _klinikServisi.HizmetCiroRaporuGetirAsync();
            return Ok(rapor);
        }
    }
}