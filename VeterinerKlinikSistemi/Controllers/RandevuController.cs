using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Services;
using VeterinerKlinikSistemi.Veri;

namespace VeterinerKlinikSistemi.Controllers
{
    [Authorize]
    public class RandevuController : Controller
    {
        private readonly VeritabaniBaglami _baglam;
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;
        private readonly IKlinikServisi _klinikServisi;

        public RandevuController(
            VeritabaniBaglami baglam,
            UserManager<Kullanici> kullaniciYoneticisi,
            IKlinikServisi klinikServisi)
        {
            _baglam = baglam;
            _kullaniciYoneticisi = kullaniciYoneticisi;
            _klinikServisi = klinikServisi;
        }

        public async Task<IActionResult> Index()
        {
            var kullaniciId = _kullaniciYoneticisi.GetUserId(User);
            var randevular = await _baglam.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.Klinik)
                .Where(r => r.EvcilHayvan!.SahipId == kullaniciId)
                .OrderByDescending(r => r.RandevuTarihi)
                .ToListAsync();

            return View(randevular);
        }

        [HttpGet]
        public async Task<IActionResult> Al()
        {
            var kullaniciId = _kullaniciYoneticisi.GetUserId(User);
            var hayvanlar = await _baglam.EvcilHayvanlar
                .Where(e => e.SahipId == kullaniciId)
                .ToListAsync();

            if (!hayvanlar.Any())
            {
                TempData["Hata"] = "Randevu alabilmek için önce en az bir evcil hayvan eklemelisiniz.";
                return RedirectToAction("Ekle", "EvcilHayvan");
            }

            await DropdownlariDoldur(kullaniciId!);
            return View();
        }

        // Seçilen hizmete göre o hizmeti veren veterinerleri JSON döner
        [HttpGet]
        public async Task<IActionResult> VeterinerleriGetir(int hizmetId)
        {
            var veterinerler = await _klinikServisi.VeterinerleriGetirAsync(hizmetId: hizmetId);
            var sonuc = veterinerler.Select(v => new
            {
                id = v.Id,
                ad = $"{v.AdSoyad} ({v.UzmanlikAlani} - {v.KlinikAdi})"
            });

            return Json(sonuc);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Al(Randevu randevu)
        {
            var kullaniciId = _kullaniciYoneticisi.GetUserId(User)!;

            if (ModelState.IsValid)
            {
                var sonuc = await _klinikServisi.RandevuOlusturAsync(
                    kullaniciId,
                    randevu.EvcilHayvanId,
                    randevu.HizmetId,
                    randevu.VeterinerId,
                    randevu.RandevuTarihi);

                if (sonuc.Basarili)
                {
                    TempData["Basari"] = sonuc.Mesaj;
                    return RedirectToAction(nameof(Index));
                }

                ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            }

            await DropdownlariDoldur(kullaniciId, randevu.EvcilHayvanId, randevu.HizmetId, randevu.VeterinerId);
            return View(randevu);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> IptalEt(int id)
        {
            var kullaniciId = _kullaniciYoneticisi.GetUserId(User);
            var randevu = await _baglam.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == id && r.EvcilHayvan!.SahipId == kullaniciId);

            if (randevu == null) return NotFound();

            if (randevu.Durum != RandevuDurumu.Bekliyor)
            {
                TempData["Hata"] = "Sadece 'Bekliyor' durumundaki randevular iptal edilebilir.";
                return RedirectToAction(nameof(Index));
            }

            _baglam.Randevular.Remove(randevu);
            await _baglam.SaveChangesAsync();
            TempData["Basari"] = "Randevunuz iptal edildi.";
            return RedirectToAction(nameof(Index));
        }

        private async Task DropdownlariDoldur(string kullaniciId, int? secilenHayvan = null, int? secilenHizmet = null, int? secilenVet = null)
        {
            var hayvanlar = await _baglam.EvcilHayvanlar
                .Where(e => e.SahipId == kullaniciId)
                .ToListAsync();

            var hizmetler = await _baglam.Hizmetler
                .Include(h => h.Klinik)
                .Select(h => new
                {
                    h.Id,
                    Ad = $"{h.Ad} - {h.SureDakika} dk / {h.Ucret:N2} ₺ ({h.Klinik!.Ad})"
                })
                .ToListAsync();

            ViewBag.EvcilHayvanlar = new SelectList(hayvanlar, "Id", "Ad", secilenHayvan);
            ViewBag.Hizmetler = new SelectList(hizmetler, "Id", "Ad", secilenHizmet);

            if (secilenHizmet.HasValue)
            {
                var veterinerler = await _baglam.Veterinerler
                    .Where(v => v.Hizmetler.Any(h => h.Id == secilenHizmet.Value))
                    .ToListAsync();
                ViewBag.Veterinerler = new SelectList(veterinerler, "Id", "AdSoyad", secilenVet);
            }
            else
            {
                ViewBag.Veterinerler = new SelectList(Enumerable.Empty<SelectListItem>());
            }
        }
    }
}