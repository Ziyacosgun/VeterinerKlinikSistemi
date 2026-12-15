using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Veri;

namespace VeterinerKlinikSistemi.Controllers
{
    public class HomeController : Controller
    {
        private readonly VeritabaniBaglami _baglam;

        public HomeController(VeritabaniBaglami baglam)
        {
            _baglam = baglam;
        }

        public async Task<IActionResult> Index()
        {
            var model = new AnaSayfaVitrinViewModel
            {
                Klinikler = await _baglam.Klinikler
                    .Include(k => k.Veterinerler)
                    .OrderBy(k => k.Ad)
                    .ToListAsync(),

                Hizmetler = await _baglam.Hizmetler
                    .Include(h => h.Klinik)
                    .OrderBy(h => h.Ad)
                    .ToListAsync(),

                Veterinerler = await _baglam.Veterinerler
                    .Include(v => v.Klinik)
                    .Include(v => v.Hizmetler)
                    .Include(v => v.Musaitlikler)
                    .OrderBy(v => v.AdSoyad)
                    .ToListAsync()
            };

            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}