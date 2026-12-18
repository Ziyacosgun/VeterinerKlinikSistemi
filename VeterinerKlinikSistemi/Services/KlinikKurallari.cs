using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Veri;

namespace VeterinerKlinikSistemi.Services;

internal static class KlinikKurallari
{
    // Sadece etkin bir Veteriner hesabı olan hekimler yeni randevu alabilir.
    internal static IQueryable<Veteriner> RandevuHekimleri(this VeritabaniBaglami db)
    {
        var simdi = DateTimeOffset.UtcNow;
        var hesaplar = from ur in db.UserRoles
                       join rol in db.Roles on ur.RoleId equals rol.Id
                       join u in db.Users on ur.UserId equals u.Id
                       where rol.NormalizedName == "VETERINER" &&
                           (!u.LockoutEnabled || u.LockoutEnd == null || u.LockoutEnd <= simdi)
                       select u.Id;
        return db.Veterinerler.Where(v => v.KullaniciId != null && hesaplar.Contains(v.KullaniciId));
    }

    internal static IQueryable<Randevu> AktifRandevular(this VeritabaniBaglami db)
    {
        var simdi = DateTime.Now;
        return db.Randevular.Where(r =>
            (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi) &&
            r.RandevuTarihi.AddMinutes(r.SureDakika) > simdi);
    }

    internal static bool Kapsiyor(TimeSpan ilk, TimeSpan son, DateTime tarih, int dakika) =>
        ilk <= tarih.TimeOfDay && tarih.TimeOfDay.Add(TimeSpan.FromMinutes(dakika)) <= son;

    internal static async Task<bool> RandevuAciktaKalirMiAsync(VeritabaniBaglami db,
        VeterinerMusaitlik eski, VeterinerMusaitlik? yeni)
    {
        var randevular = await db.AktifRandevular().Where(r => r.VeterinerId == eski.VeterinerId)
            .Select(r => new { r.RandevuTarihi, r.SureDakika }).ToListAsync();
        return randevular.Any(r => r.RandevuTarihi.DayOfWeek == eski.Gun &&
            Kapsiyor(eski.BaslangicSaati, eski.BitisSaati, r.RandevuTarihi, r.SureDakika) &&
            (yeni == null || yeni.VeterinerId != eski.VeterinerId || yeni.Gun != eski.Gun ||
             !Kapsiyor(yeni.BaslangicSaati, yeni.BitisSaati, r.RandevuTarihi, r.SureDakika)));
    }
}
