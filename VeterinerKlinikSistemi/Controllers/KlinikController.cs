using VeterinerKlinikSistemi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Veri;

namespace VeterinerKlinikSistemi.Controllers
{
    [Authorize(Roles = "Admin")]
    public class KlinikController : Controller
    {
        private readonly VeritabaniBaglami _baglam;

        public KlinikController(VeritabaniBaglami baglam)
        {
            _baglam = baglam;
        }

        public async Task<IActionResult> Index()
        {
            var klinikler = await _baglam.Klinikler.ToListAsync();
            return View(klinikler);
        }

        [HttpGet]
        public IActionResult Ekle()
        {
            return View(new Klinik());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle([Bind("Ad,Adres,Telefon,AcilisSaati,KapanisSaati")] Klinik klinik)
        {
            FormDogrulama.Saatler(ModelState, nameof(klinik.AcilisSaati), klinik.AcilisSaati,
                nameof(klinik.KapanisSaati), klinik.KapanisSaati);
            if (!ModelState.IsValid) return View(klinik);

            _baglam.Klinikler.Add(klinik);
            await _baglam.SaveChangesAsync();
            TempData["Basari"] = "Klinik başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var klinik = await _baglam.Klinikler.FindAsync(id);
            if (klinik == null) return NotFound();

            return View(klinik);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle([Bind("Id,Ad,Adres,Telefon,AcilisSaati,KapanisSaati")] Klinik klinik)
        {
            FormDogrulama.Saatler(ModelState, nameof(klinik.AcilisSaati), klinik.AcilisSaati,
                nameof(klinik.KapanisSaati), klinik.KapanisSaati);
            if (!ModelState.IsValid) return View(klinik);

            await using var islem = await _baglam.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var eski = await _baglam.Klinikler.AsNoTracking().FirstOrDefaultAsync(k => k.Id == klinik.Id);
            if (eski == null) return NotFound();
            if (eski.AcilisSaati != klinik.AcilisSaati || eski.KapanisSaati != klinik.KapanisSaati)
            {
                var uyumsuz = await _baglam.VeterinerMusaitlikleri
                    .Where(m => m.Veteriner!.KlinikId == klinik.Id &&
                        (m.BaslangicSaati < klinik.AcilisSaati || m.BitisSaati > klinik.KapanisSaati))
                    .Select(m => m.Veteriner!.AdSoyad).FirstOrDefaultAsync();
                if (uyumsuz != null)
                    ModelState.AddModelError("", $"Yeni saatler {uyumsuz} adlı hekimin müsaitliğiyle uyuşmuyor. Önce müsaitliği kontrol edin.");

                var aktif = await _baglam.AktifRandevular().Where(r => r.Veteriner!.KlinikId == klinik.Id)
                    .Select(r => new { r.RandevuTarihi, r.SureDakika }).ToListAsync();
                if (aktif.Any(r => !KlinikKurallari.Kapsiyor(klinik.AcilisSaati, klinik.KapanisSaati,
                    r.RandevuTarihi, r.SureDakika)))
                    ModelState.AddModelError("", "Yeni saatler aktif bir randevunun tamamını kapsamıyor.");
                if (!ModelState.IsValid) return View(klinik);
            }
            _baglam.Klinikler.Update(klinik);
            await _baglam.SaveChangesAsync();
            await islem.CommitAsync();
            TempData["Basari"] = "Klinik bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            await using var islem = await _baglam.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var klinik = await _baglam.Klinikler.FindAsync(id);
            if (klinik == null) return NotFound();

            if (await _baglam.Veterinerler.AnyAsync(v => v.KlinikId == id) ||
                await _baglam.Hizmetler.AnyAsync(h => h.KlinikId == id))
            {
                TempData["Hata"] = "Kliniğe bağlı hekim veya hizmet bulunduğu için silinemedi.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                _baglam.Klinikler.Remove(klinik);
                await _baglam.SaveChangesAsync();
                await islem.CommitAsync();
            }
            catch (DbUpdateException)
            {
                TempData["Hata"] = "Kayıt silinemedi. Bağlı kayıtları kontrol edip tekrar deneyin.";
                return RedirectToAction(nameof(Index));
            }
            TempData["Basari"] = "Klinik silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}