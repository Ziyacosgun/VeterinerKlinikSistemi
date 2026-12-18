using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Veri;

namespace VeterinerKlinikSistemi.Controllers
{
    [Authorize(Roles = "Veteriner")]
    public class VeterinerPaneliController : Controller
    {
        private readonly VeritabaniBaglami _baglam;
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;

        public VeterinerPaneliController(VeritabaniBaglami baglam, UserManager<Kullanici> kullaniciYoneticisi)
        {
            _baglam = baglam;
            _kullaniciYoneticisi = kullaniciYoneticisi;
        }

        private async Task<Veteriner?> GirisYapanVeterineriGetirAsync()
        {
            var kullaniciId = _kullaniciYoneticisi.GetUserId(User);
            if (string.IsNullOrEmpty(kullaniciId)) return null;
            return await _baglam.Veterinerler
                .Include(v => v.Klinik)
                .FirstOrDefaultAsync(v => v.KullaniciId == kullaniciId);
        }

        public async Task<IActionResult> Index()
        {
            var veteriner = await GirisYapanVeterineriGetirAsync();
            if (veteriner == null)
            {
                ViewBag.ProfilEksik = true;
                return View(new List<Randevu>());
            }

            ViewBag.VeterinerBilgi = $"{veteriner.AdSoyad} ({veteriner.Klinik?.Ad})";

            var randevular = await _baglam.Randevular
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(e => e!.Sahip)
                .Include(r => r.Hizmet)
                .Where(r => r.VeterinerId == veteriner.Id)
                .OrderBy(r => r.Durum)
                .ThenBy(r => r.RandevuTarihi)
                .ToListAsync();

            return View(randevular);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Onayla(int id)
        {
            var veteriner = await GirisYapanVeterineriGetirAsync();
            if (veteriner == null) return Forbid();

            var randevu = await _baglam.Randevular
                .FirstOrDefaultAsync(r => r.Id == id && r.VeterinerId == veteriner.Id);

            if (randevu == null) return NotFound();
            if (randevu.Durum != RandevuDurumu.Bekliyor)
                return BadRequest("Randevu durumu bu işlem için uygun değil.");

            randevu.Durum = RandevuDurumu.Onaylandi;
            await _baglam.SaveChangesAsync();

            TempData["Basari"] = "Randevu onaylandı.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reddet(int id)
        {
            var veteriner = await GirisYapanVeterineriGetirAsync();
            if (veteriner == null) return Forbid();

            var randevu = await _baglam.Randevular
                .FirstOrDefaultAsync(r => r.Id == id && r.VeterinerId == veteriner.Id);

            if (randevu == null) return NotFound();
            if (randevu.Durum != RandevuDurumu.Bekliyor)
                return BadRequest("Randevu durumu bu işlem için uygun değil.");

            randevu.Durum = RandevuDurumu.Reddedildi;
            await _baglam.SaveChangesAsync();

            TempData["Basari"] = "Randevu reddedildi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Muayene(int id)
        {
            var veteriner = await GirisYapanVeterineriGetirAsync();
            if (veteriner == null) return Forbid();

            var randevu = await _baglam.Randevular
                .Include(r => r.Hizmet)
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(e => e!.Sahip)
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(e => e!.AsiKayitlari.OrderByDescending(a => a.YapildigiTarih))
                .FirstOrDefaultAsync(r => r.Id == id && r.VeterinerId == veteriner.Id);

            if (randevu == null) return NotFound();
            if (randevu.Durum != RandevuDurumu.Onaylandi &&
                randevu.Durum != RandevuDurumu.Tamamlandi)
                return BadRequest("Randevu durumu bu işlem için uygun değil.");

            return View(randevu);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MuayeneTamamla(int id, string? muayeneNotu)
        {
            var veteriner = await GirisYapanVeterineriGetirAsync();
            if (veteriner == null) return Forbid();

            var randevu = await _baglam.Randevular
                .FirstOrDefaultAsync(r => r.Id == id && r.VeterinerId == veteriner.Id);

            if (randevu == null) return NotFound();
            if (randevu.Durum != RandevuDurumu.Onaylandi &&
                randevu.Durum != RandevuDurumu.Tamamlandi)
                return BadRequest("Randevu durumu bu işlem için uygun değil.");

            // Tarayıcı satır sonlarını CRLF olarak gönderebilir.
            muayeneNotu = muayeneNotu?.ReplaceLineEndings("\n");
            if (!ModelState.IsValid || !FormDogrulama.NotGecerli(muayeneNotu))
            {
                TempData["Hata"] = "Muayene notu en fazla 1000 karakter olabilir. Kayıt değişmedi.";
                return RedirectToAction(nameof(Muayene), new { id });
            }
            randevu.MuayeneNotu = muayeneNotu;
            randevu.Durum = RandevuDurumu.Tamamlandi;
            await _baglam.SaveChangesAsync();

            TempData["Basari"] = "Muayene notu kaydedildi ve randevu tamamlandı.";
            return RedirectToAction(nameof(Index));
        }

        // Tüm aşı işlemlerinde randevuyu oturumdaki hekime göre doğrula.
        private async Task<Randevu?> AsiRandevusuAsync(int randevuId)
        {
            var vet = await GirisYapanVeterineriGetirAsync();
            if (vet == null) return null;

            return await _baglam.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == randevuId &&
                    r.VeterinerId == vet.Id &&
                    (r.Durum == RandevuDurumu.Onaylandi ||
                     r.Durum == RandevuDurumu.Tamamlandi));
        }

        private Task<AsiKaydi?> RandevununAsisiAsync(Randevu randevu, int asiId)
        {
            return _baglam.AsiKayitlari.FirstOrDefaultAsync(a =>
                a.Id == asiId && a.RandevuId == randevu.Id &&
                a.EvcilHayvanId == randevu.EvcilHayvanId);
        }

        [HttpGet]
        public async Task<IActionResult> AsiEkle(int randevuId)
        {
            var randevu = await AsiRandevusuAsync(randevuId);
            if (randevu == null) return NotFound();
            ViewBag.HayvanAdi = randevu.EvcilHayvan?.Ad;
            return View("AsiForm", new AsiFormViewModel
            {
                RandevuId = randevu.Id,
                YapildigiTarih = DateTime.Today
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsiEkle(AsiFormViewModel form)
        {
            var randevu = await AsiRandevusuAsync(form.RandevuId);
            if (randevu == null) return NotFound();
            if (form.AsiId.HasValue) return BadRequest();
            if (!ModelState.IsValid)
            {
                ViewBag.HayvanAdi = randevu.EvcilHayvan?.Ad;
                return View("AsiForm", form);
            }

            var asi = new AsiKaydi
            {
                EvcilHayvanId = randevu.EvcilHayvanId,
                RandevuId = randevu.Id
            };
            AlanlariAktar(asi, form);
            _baglam.AsiKayitlari.Add(asi);
            await _baglam.SaveChangesAsync();
            TempData["Basari"] = "Aşı kaydı eklendi.";
            return RedirectToAction(nameof(Muayene), new { id = randevu.Id });
        }

        [HttpGet]
        public async Task<IActionResult> AsiDuzenle(int randevuId, int asiId)
        {
            var randevu = await AsiRandevusuAsync(randevuId);
            if (randevu == null) return NotFound();
            var asi = await RandevununAsisiAsync(randevu, asiId);
            if (asi == null) return NotFound();

            ViewBag.HayvanAdi = randevu.EvcilHayvan?.Ad;
            return View("AsiForm", new AsiFormViewModel
            {
                RandevuId = randevu.Id,
                AsiId = asi.Id,
                AsiAdi = asi.AsiAdi,
                YapildigiTarih = asi.YapildigiTarih,
                SonrakiDozTarihi = asi.SonrakiDozTarihi
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsiDuzenle(AsiFormViewModel form)
        {
            var randevu = await AsiRandevusuAsync(form.RandevuId);
            if (randevu == null || form.AsiId == null) return NotFound();
            var asi = await RandevununAsisiAsync(randevu, form.AsiId.Value);
            if (asi == null) return NotFound();
            if (!ModelState.IsValid)
            {
                ViewBag.HayvanAdi = randevu.EvcilHayvan?.Ad;
                return View("AsiForm", form);
            }

            AlanlariAktar(asi, form);
            await _baglam.SaveChangesAsync();
            TempData["Basari"] = "Aşı kaydı güncellendi.";
            return RedirectToAction(nameof(Muayene), new { id = randevu.Id });
        }

        private static void AlanlariAktar(AsiKaydi asi, AsiFormViewModel form)
        {
            asi.AsiAdi = form.AsiAdi.Trim();
            asi.YapildigiTarih = form.YapildigiTarih!.Value.Date;
            asi.SonrakiDozTarihi = form.SonrakiDozTarihi?.Date;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsiSil(int randevuId, int asiId)
        {
            var randevu = await AsiRandevusuAsync(randevuId);
            if (randevu == null) return NotFound();
            var asi = await RandevununAsisiAsync(randevu, asiId);
            if (asi == null) return NotFound();

            _baglam.AsiKayitlari.Remove(asi);
            await _baglam.SaveChangesAsync();
            TempData["Basari"] = "Aşı kaydı silindi.";
            return RedirectToAction(nameof(Muayene), new { id = randevu.Id });
        }
    }
}
