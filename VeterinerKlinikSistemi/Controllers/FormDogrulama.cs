using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Controllers;

// ModelState'e alan adıyla eklenen mesajlar Razor'daki asp-validation-for alanına gider.
internal static class FormDogrulama
{
    public static void Saatler(ModelStateDictionary durum, string ilkAlan, TimeSpan ilk,
        string sonAlan, TimeSpan son)
    {
        foreach (var (alan, saat) in new[] { (ilkAlan, ilk), (sonAlan, son) })
        {
            if (!durum.ContainsKey(alan) || saat < TimeSpan.Zero || saat >= TimeSpan.FromDays(1))
                durum.AddModelError(alan, "00:00 ile 23:59 arasında bir saat girin.");
        }
        if (son <= ilk)
            durum.AddModelError(sonAlan, "Bitiş saati başlangıç saatinden sonra olmalıdır.");
    }

    public static void Hayvan(ModelStateDictionary durum, EvcilHayvan hayvan)
    {
        if (hayvan.DogumTarihi == default || hayvan.DogumTarihi.Date > DateTime.Today)
            durum.AddModelError(nameof(hayvan.DogumTarihi), "Bugün veya daha önceki geçerli bir tarih girin.");
        if (!double.IsFinite(hayvan.Kilo))
            durum.AddModelError(nameof(hayvan.Kilo), "Geçerli bir kilo girin.");
        if (!string.IsNullOrWhiteSpace(hayvan.FotografUrl) &&
            (!Uri.TryCreate(hayvan.FotografUrl, UriKind.Absolute, out var url) ||
             (url.Scheme != Uri.UriSchemeHttp && url.Scheme != Uri.UriSchemeHttps) ||
             string.IsNullOrWhiteSpace(url.Host)))
            durum.AddModelError(nameof(hayvan.FotografUrl), "Fotoğraf adresi http:// veya https:// ile başlamalıdır.");
    }

    public static void Hesap(ModelStateDictionary durum, string? email, string? sifre)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Length > 256 ||
            !new EmailAddressAttribute().IsValid(email))
            durum.AddModelError("email", "Geçerli bir e-posta adresi girin.");
        if (string.IsNullOrWhiteSpace(sifre) || sifre.Length < 3)
            durum.AddModelError("sifre", "Şifre en az 3 karakter olmalıdır.");
    }

    public static void Ucret(ModelStateDictionary durum, decimal tutar)
    {
        if (!durum.ContainsKey("Ucret") || decimal.Round(tutar, 2) != tutar)
            durum.AddModelError("Ucret", "Ücreti en fazla iki ondalık basamakla girin.");
    }

    public static bool NotGecerli(string? not) => not == null || not.Length <= 1000;
}
