using VeterinerKlinikSistemi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Veri;

namespace VeterinerKlinikSistemi.Controllers
{
    [Authorize(Roles = "Admin")]
    public class HizmetController : Controller
    {
        private readonly VeritabaniBaglami _baglam;

        public HizmetController(VeritabaniBaglami baglam)
        {
            _baglam = baglam;
        }

        public async Task<IActionResult> Index()
        {
            var hizmetler = await _baglam.Hizmetler
                .Include(h => h.Klinik)
                .ToListAsync();
            return View(hizmetler);
        }

        [HttpGet]
        public IActionResult Ekle()
        {
            ViewBag.Klinikler = new SelectList(_baglam.Klinikler.ToList(), "Id", "Ad");
            return View(new Hizmet { SureDakika = 30 });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle([Bind("KlinikId,Ad,Aciklama,SureDakika,Ucret")] Hizmet hizmet)
        {
            FormDogrulama.Ucret(ModelState, hizmet.Ucret);
            if (!await _baglam.Klinikler.AnyAsync(k => k.Id == hizmet.KlinikId))
                ModelState.AddModelError(nameof(hizmet.KlinikId), "Geçerli bir klinik seçin.");
            if (!ModelState.IsValid)
            {
                ViewBag.Klinikler = new SelectList(_baglam.Klinikler.ToList(), "Id", "Ad", hizmet.KlinikId);
                return View(hizmet);
            }

            _baglam.Hizmetler.Add(hizmet);
            await _baglam.SaveChangesAsync();
            TempData["Basari"] = "Hizmet başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var hizmet = await _baglam.Hizmetler.FindAsync(id);
            if (hizmet == null) return NotFound();

            ViewBag.Klinikler = new SelectList(_baglam.Klinikler.ToList(), "Id", "Ad", hizmet.KlinikId);
            return View(hizmet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle([Bind("Id,KlinikId,Ad,Aciklama,SureDakika,Ucret")] Hizmet hizmet)
        {
            await using var islem = await _baglam.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var eski = await _baglam.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmet.Id);
            if (eski == null) return NotFound();
            if (eski.KlinikId != hizmet.KlinikId &&
                (await _baglam.Veterinerler.AnyAsync(v => v.Hizmetler.Any(h => h.Id == hizmet.Id)) ||
                 await _baglam.Randevular.AnyAsync(r => r.HizmetId == hizmet.Id)))
                ModelState.AddModelError("KlinikId", "Hekime atanmış veya randevuda kullanılmış hizmetin kliniği değiştirilemez.");
            FormDogrulama.Ucret(ModelState, hizmet.Ucret);
            if (!await _baglam.Klinikler.AnyAsync(k => k.Id == hizmet.KlinikId))
                ModelState.AddModelError(nameof(hizmet.KlinikId), "Geçerli bir klinik seçin.");
            if (!ModelState.IsValid)
            {
                ViewBag.Klinikler = new SelectList(_baglam.Klinikler.ToList(), "Id", "Ad", hizmet.KlinikId);
                return View(hizmet);
            }

            _baglam.Hizmetler.Update(hizmet);
            await _baglam.SaveChangesAsync();
            await islem.CommitAsync();
            TempData["Basari"] = "Hizmet bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            await using var islem = await _baglam.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var hizmet = await _baglam.Hizmetler.FindAsync(id);
            if (hizmet == null) return NotFound();

            if (await _baglam.Randevular.AnyAsync(r => r.HizmetId == id) ||
                await _baglam.Veterinerler.AnyAsync(v => v.Hizmetler.Any(h => h.Id == id)))
            {
                TempData["Hata"] = "Randevuda kullanılan veya bir hekime atanmış hizmet silinemez.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                _baglam.Hizmetler.Remove(hizmet);
                await _baglam.SaveChangesAsync();
                await islem.CommitAsync();
            }
            catch (DbUpdateException)
            {
                TempData["Hata"] = "Kayıt silinemedi. Bağlı kayıtları kontrol edip tekrar deneyin.";
                return RedirectToAction(nameof(Index));
            }
            TempData["Basari"] = "Hizmet silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}