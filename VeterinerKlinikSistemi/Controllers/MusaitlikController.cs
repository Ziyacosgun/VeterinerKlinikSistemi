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
    public class MusaitlikController : Controller
    {
        private readonly VeritabaniBaglami _baglam;

        public MusaitlikController(VeritabaniBaglami baglam)
        {
            _baglam = baglam;
        }

        private List<SelectListItem> GunListesiGetir() => new()
        {
            new SelectListItem("Pazartesi", ((int)DayOfWeek.Monday).ToString()),
            new SelectListItem("Salı", ((int)DayOfWeek.Tuesday).ToString()),
            new SelectListItem("Çarşamba", ((int)DayOfWeek.Wednesday).ToString()),
            new SelectListItem("Perşembe", ((int)DayOfWeek.Thursday).ToString()),
            new SelectListItem("Cuma", ((int)DayOfWeek.Friday).ToString()),
            new SelectListItem("Cumartesi", ((int)DayOfWeek.Saturday).ToString()),
            new SelectListItem("Pazar", ((int)DayOfWeek.Sunday).ToString())
        };

        private async Task DropdownlariDoldurAsync(int? seciliVeterinerId = null)
        {
            var veterinerListesi = await _baglam.Veterinerler
                .Include(v => v.Klinik)
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();

            var secenekler = veterinerListesi.Select(v => new
            {
                v.Id,
                Gorunum = v.Klinik != null
                    ? $"{v.AdSoyad} ({v.Klinik.Ad}: {v.Klinik.AcilisSaati:hh\\:mm} - {v.Klinik.KapanisSaati:hh\\:mm})"
                    : v.AdSoyad
            });

            ViewBag.Veterinerler = new SelectList(secenekler, "Id", "Gorunum", seciliVeterinerId);
            ViewBag.Gunler = GunListesiGetir();
        }

        private async Task MusaitlikDogrulaAsync(VeterinerMusaitlik musaitlik, bool guncellemeMi)
        {
            FormDogrulama.Saatler(ModelState, nameof(musaitlik.BaslangicSaati), musaitlik.BaslangicSaati,
                nameof(musaitlik.BitisSaati), musaitlik.BitisSaati);
            if (!ModelState.ContainsKey(nameof(musaitlik.Gun)) || !Enum.IsDefined(musaitlik.Gun))
                ModelState.AddModelError(nameof(musaitlik.Gun), "Geçerli bir gün seçin.");
            if (!ModelState.IsValid) return;

            var veteriner = await _baglam.Veterinerler
                .Include(v => v.Klinik)
                .FirstOrDefaultAsync(v => v.Id == musaitlik.VeterinerId);

            if (veteriner == null)
            {
                ModelState.AddModelError(string.Empty, "Seçilen veteriner hekim bulunamadı.");
                return;
            }

            if (veteriner.Klinik != null)
            {
                var acilis = veteriner.Klinik.AcilisSaati;
                var kapanis = veteriner.Klinik.KapanisSaati;

                if (musaitlik.BaslangicSaati < acilis || musaitlik.BitisSaati > kapanis)
                {
                    ModelState.AddModelError(string.Empty,
                        $"Müsaitlik saatleri, '{veteriner.Klinik.Ad}' kliniğinin çalışma saatleri ({acilis:hh\\:mm} - {kapanis:hh\\:mm}) içinde olmalıdır.");
                }
            }

            bool cakismaVar = await _baglam.VeterinerMusaitlikleri.AnyAsync(m =>
                (!guncellemeMi || m.Id != musaitlik.Id) &&
                m.VeterinerId == musaitlik.VeterinerId &&
                m.Gun == musaitlik.Gun &&
                m.BaslangicSaati < musaitlik.BitisSaati &&
                musaitlik.BaslangicSaati < m.BitisSaati);

            if (cakismaVar)
            {
                ModelState.AddModelError(string.Empty,
                    "Bu veteriner için seçilen gün ve saat aralığında başka bir müsaitlik kaydıyla çakışma var.");
            }
        }

        public async Task<IActionResult> Index()
        {
            var musaitlikler = await _baglam.VeterinerMusaitlikleri
                .Include(m => m.Veteriner)
                .ThenInclude(v => v!.Klinik)
                .OrderBy(m => m.Veteriner!.AdSoyad)
                .ThenBy(m => m.Gun)
                .ThenBy(m => m.BaslangicSaati)
                .ToListAsync();

            return View(musaitlikler);
        }

        [HttpGet]
        public async Task<IActionResult> Ekle()
        {
            await DropdownlariDoldurAsync();
            return View(new VeterinerMusaitlik
            {
                BaslangicSaati = TimeSpan.FromHours(9), BitisSaati = TimeSpan.FromHours(17)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle([Bind("VeterinerId,Gun,BaslangicSaati,BitisSaati")] VeterinerMusaitlik musaitlik)
        {
            await using var islem = await _baglam.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            await MusaitlikDogrulaAsync(musaitlik, guncellemeMi: false);

            if (!ModelState.IsValid)
            {
                await DropdownlariDoldurAsync(musaitlik.VeterinerId);
                return View(musaitlik);
            }

            _baglam.VeterinerMusaitlikleri.Add(musaitlik);
            await _baglam.SaveChangesAsync();
            await islem.CommitAsync();
            TempData["Basari"] = "Müsaitlik saati başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var musaitlik = await _baglam.VeterinerMusaitlikleri.FindAsync(id);
            if (musaitlik == null) return NotFound();

            await DropdownlariDoldurAsync(musaitlik.VeterinerId);
            return View(musaitlik);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle([Bind("Id,VeterinerId,Gun,BaslangicSaati,BitisSaati")] VeterinerMusaitlik musaitlik)
        {
            await using var islem = await _baglam.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var eski = await _baglam.VeterinerMusaitlikleri.AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == musaitlik.Id);
            if (eski == null) return NotFound();
            await MusaitlikDogrulaAsync(musaitlik, guncellemeMi: true);
            if (ModelState.IsValid && await KlinikKurallari.RandevuAciktaKalirMiAsync(_baglam, eski, musaitlik))
                ModelState.AddModelError("", "Bu değişiklik aktif bir randevuyu çalışma saatleri dışında bırakır.");

            if (!ModelState.IsValid)
            {
                await DropdownlariDoldurAsync(musaitlik.VeterinerId);
                return View(musaitlik);
            }

            _baglam.VeterinerMusaitlikleri.Update(musaitlik);
            await _baglam.SaveChangesAsync();
            await islem.CommitAsync();
            TempData["Basari"] = "Müsaitlik saati güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            await using var islem = await _baglam.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var musaitlik = await _baglam.VeterinerMusaitlikleri.FindAsync(id);
            if (musaitlik == null) return NotFound();

            if (await KlinikKurallari.RandevuAciktaKalirMiAsync(_baglam, musaitlik, null))
            {
                TempData["Hata"] = "Bu saat aralığında aktif bir randevu var. Müsaitlik silinemedi.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                _baglam.VeterinerMusaitlikleri.Remove(musaitlik);
                await _baglam.SaveChangesAsync();
                await islem.CommitAsync();
            }
            catch (DbUpdateException)
            {
                TempData["Hata"] = "Kayıt silinemedi. Bağlı kayıtları kontrol edip tekrar deneyin.";
                return RedirectToAction(nameof(Index));
            }
            TempData["Basari"] = "Müsaitlik saati silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}