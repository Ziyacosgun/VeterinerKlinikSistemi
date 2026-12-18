using VeterinerKlinikSistemi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Veri;

namespace VeterinerKlinikSistemi.Controllers
{
    [Authorize(Roles = "Admin")]
    public class VeterinerController : Controller
    {
        private readonly VeritabaniBaglami _baglam;
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;

        public VeterinerController(VeritabaniBaglami baglam, UserManager<Kullanici> kullaniciYoneticisi)
        {
            _baglam = baglam;
            _kullaniciYoneticisi = kullaniciYoneticisi;
        }

        public async Task<IActionResult> Index()
        {
            var veterinerler = await _baglam.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.Hizmetler)
                .Include(v => v.Kullanici)
                .ToListAsync();
            return View(veterinerler);
        }

        [HttpGet]
        public IActionResult Ekle()
        {
            ViewBag.Klinikler = new SelectList(_baglam.Klinikler.ToList(), "Id", "Ad");
            ViewBag.Hizmetler = _baglam.Hizmetler.ToList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle([Bind("AdSoyad,UzmanlikAlani,KlinikId")] Veteriner veteriner, int[] secilenHizmetler, string? email, string? sifre)
        {
            email = email?.Trim();
            FormDogrulama.Hesap(ModelState, email, sifre);
            await using var islem = await _baglam.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            if (Request.HasFormContentType && (await Request.ReadFormAsync()).ContainsKey("jsKapali"))
                ModelState.AddModelError("", "Hizmet seçimi için JavaScript gerekli.");
            var uygun = await HizmetleriDogrulaAsync(veteriner.KlinikId, secilenHizmetler);
            if (!ModelState.IsValid) return EkleFormu(veteriner, secilenHizmetler, email);

            var hesap = new Kullanici
            {
                UserName = email, Email = email, AdSoyad = veteriner.AdSoyad, EmailConfirmed = true
            };
            // Hesap, rol ve hekim profili birlikte kaydedilir.
            var sonuc = await _kullaniciYoneticisi.CreateAsync(hesap, sifre!);
            if (sonuc.Succeeded)
                sonuc = await _kullaniciYoneticisi.AddToRoleAsync(hesap, "Veteriner");
            if (!sonuc.Succeeded)
            {
                foreach (var hata in sonuc.Errors)
                    ModelState.AddModelError("", hata.Description);
                return EkleFormu(veteriner, secilenHizmetler, email);
            }
            veteriner.KullaniciId = hesap.Id;
            veteriner.Hizmetler = uygun;
            _baglam.Veterinerler.Add(veteriner);
            await _baglam.SaveChangesAsync();
            await islem.CommitAsync();
            TempData["Basari"] = "Veteriner başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        private IActionResult EkleFormu(Veteriner veteriner, int[]? secilen, string? email)
        {
            ViewBag.Email = email;
            ViewBag.SecilenHizmetIds = secilen?.ToList() ?? new List<int>();
            ViewBag.Klinikler = new SelectList(_baglam.Klinikler.ToList(), "Id", "Ad", veteriner.KlinikId);
            ViewBag.Hizmetler = _baglam.Hizmetler.ToList();
            return View("Ekle", veteriner);
        }

        private async Task<List<Hizmet>> HizmetleriDogrulaAsync(int id, int[]? secilen)
        {
            if (!await _baglam.Klinikler.AnyAsync(k => k.Id == id))
                ModelState.AddModelError("KlinikId", "Geçerli bir klinik seçin.");
            var ids = (secilen ?? Array.Empty<int>()).Distinct().ToArray();
            if (ids.Length == 0) return new List<Hizmet>();
            var uygun = await _baglam.Hizmetler.Where(h => h.KlinikId == id && ids.Contains(h.Id)).ToListAsync();
            if (uygun.Count != ids.Length)
                ModelState.AddModelError("", "Yalnızca seçilen kliniğin hizmetlerini ekleyebilirsiniz.");
            return uygun;
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var veteriner = await _baglam.Veterinerler
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null) return NotFound();

            ViewBag.Klinikler = new SelectList(_baglam.Klinikler.ToList(), "Id", "Ad", veteriner.KlinikId);
            ViewBag.Hizmetler = _baglam.Hizmetler.ToList();
            ViewBag.HesapGerekli = veteriner.KullaniciId == null;
            ViewBag.SecilenHizmetIds = veteriner.Hizmetler.Select(h => h.Id).ToList();
            return View(veteriner);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle([Bind("Id,AdSoyad,UzmanlikAlani,KlinikId")] Veteriner veteriner, int[] secilenHizmetler, string? email, string? sifre)
        {
            await using var islem = await _baglam.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            if (Request.HasFormContentType && (await Request.ReadFormAsync()).ContainsKey("jsKapali"))
                ModelState.AddModelError("", "Hizmet seçimi için JavaScript gerekli.");
            var uygun = await HizmetleriDogrulaAsync(veteriner.KlinikId, secilenHizmetler);
            var mevcut = await _baglam.Veterinerler.Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == veteriner.Id);
            if (mevcut == null) return NotFound();
            email = email?.Trim();
            if (mevcut.KullaniciId == null) FormDogrulama.Hesap(ModelState, email, sifre);
            if (mevcut.KlinikId != veteriner.KlinikId &&
                (await _baglam.Randevular.AnyAsync(r => r.VeterinerId == mevcut.Id) ||
                 await _baglam.VeterinerMusaitlikleri.AnyAsync(m => m.VeterinerId == mevcut.Id)))
                ModelState.AddModelError("KlinikId", "Randevu geçmişi veya müsaitliği olan hekimin kliniği değiştirilemez.");

            var aktifHizmetler = await _baglam.AktifRandevular()
                .Where(r => r.VeterinerId == mevcut.Id).Select(r => r.HizmetId).Distinct().ToListAsync();
            if (aktifHizmetler.Any(id => uygun.All(h => h.Id != id)))
                ModelState.AddModelError("", "Aktif randevuda kullanılan hizmeti hekimden kaldıramazsınız.");

            IActionResult FormuGoster()
            {
                ViewBag.HesapGerekli = mevcut.KullaniciId == null;
                ViewBag.Email = email;
                ViewBag.Klinikler = new SelectList(_baglam.Klinikler.ToList(), "Id", "Ad", veteriner.KlinikId);
                ViewBag.Hizmetler = _baglam.Hizmetler.ToList();
                ViewBag.SecilenHizmetIds = uygun.Select(h => h.Id).ToList();
                return View("Duzenle", veteriner);
            }
            if (!ModelState.IsValid) return FormuGoster();

            if (mevcut.KullaniciId == null)
            {
                var yeni = new Kullanici { UserName = email, Email = email, AdSoyad = veteriner.AdSoyad,
                    EmailConfirmed = true };
                var sonuc = await _kullaniciYoneticisi.CreateAsync(yeni, sifre!);
                if (sonuc.Succeeded) sonuc = await _kullaniciYoneticisi.AddToRoleAsync(yeni, "Veteriner");
                if (!sonuc.Succeeded)
                {
                    foreach (var hata in sonuc.Errors) ModelState.AddModelError("", hata.Description);
                    return FormuGoster();
                }
                mevcut.KullaniciId = yeni.Id;
            }
            else
            {
                var hesap = await _kullaniciYoneticisi.FindByIdAsync(mevcut.KullaniciId);
                if (hesap == null || !await _kullaniciYoneticisi.IsInRoleAsync(hesap, "Veteriner") ||
                    await _baglam.Veterinerler.AnyAsync(v => v.Id != mevcut.Id && v.KullaniciId == mevcut.KullaniciId))
                {
                    ModelState.AddModelError("", "Hekim hesabı, rolü veya hesap eşleştirmesi geçersiz.");
                    return FormuGoster();
                }
                if (hesap.AdSoyad != veteriner.AdSoyad)
                {
                    hesap.AdSoyad = veteriner.AdSoyad;
                    var sonuc = await _kullaniciYoneticisi.UpdateAsync(hesap);
                    if (!sonuc.Succeeded)
                    {
                        foreach (var hata in sonuc.Errors) ModelState.AddModelError("", hata.Description);
                        return FormuGoster();
                    }
                }
            }
            mevcut.AdSoyad = veteriner.AdSoyad;
            mevcut.UzmanlikAlani = veteriner.UzmanlikAlani;
            mevcut.KlinikId = veteriner.KlinikId;
            mevcut.Hizmetler = uygun;
            await _baglam.SaveChangesAsync();
            await islem.CommitAsync();
            TempData["Basari"] = "Veteriner bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            await using var islem = await _baglam.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var veteriner = await _baglam.Veterinerler.FindAsync(id);
            if (veteriner == null) return NotFound();

            if (await _baglam.Randevular.AnyAsync(r => r.VeterinerId == id) ||
                await _baglam.VeterinerMusaitlikleri.AnyAsync(m => m.VeterinerId == id))
            {
                TempData["Hata"] = "Randevu veya müsaitlik kaydı bulunan hekim silinemez.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                if (veteriner.KullaniciId != null)
                {
                    var hesap = await _kullaniciYoneticisi.FindByIdAsync(veteriner.KullaniciId);
                    if (hesap != null && await _kullaniciYoneticisi.IsInRoleAsync(hesap, "Veteriner"))
                    {
                        if (await _baglam.Veterinerler.AnyAsync(v => v.Id != id && v.KullaniciId == hesap.Id))
                        {
                            TempData["Hata"] = "Aynı hesap başka bir hekimle bağlantılı. Silme iptal edildi.";
                            return RedirectToAction(nameof(Index));
                        }
                        var rol = await _kullaniciYoneticisi.RemoveFromRoleAsync(hesap, "Veteriner");
                        if (!rol.Succeeded || !(await _kullaniciYoneticisi.UpdateSecurityStampAsync(hesap)).Succeeded)
                        {
                            TempData["Hata"] = "Hesap yetkisi güncellenemedi. Silme iptal edildi.";
                            return RedirectToAction(nameof(Index));
                        }
                    }
                }
                _baglam.Veterinerler.Remove(veteriner);
                await _baglam.SaveChangesAsync();
                await islem.CommitAsync();
            }
            catch (DbUpdateException)
            {
                TempData["Hata"] = "Kayıt silinemedi. Bağlı kayıtları kontrol edip tekrar deneyin.";
                return RedirectToAction(nameof(Index));
            }
            TempData["Basari"] = "Veteriner silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}