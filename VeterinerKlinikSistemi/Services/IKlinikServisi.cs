using System.Security.Claims;
using VeterinerKlinikSistemi.DTOs;

namespace VeterinerKlinikSistemi.Services
{
    public enum ServisHatasi { Yok, GecersizIstek, Bulunamadi, Cakisma, OturumYok }

    public interface IKlinikServisi
    {
        Task<RandevuDto?> RandevuGetirAsync(int id, ClaimsPrincipal kullanici);
        Task<List<VeterinerDto>> VeterinerleriGetirAsync(string? uzmanlik = null, int? hizmetId = null);
        Task<(bool Basarili, string? HataMesaji, List<UygunSaatSlotDto> UygunSlotlar, ServisHatasi Hata)> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih);
        Task<(bool Basarili, string Mesaj, RandevuDto? Randevu, ServisHatasi Hata)> RandevuOlusturAsync(string kullaniciId, int evcilHayvanId, int hizmetId, int veterinerId, DateTime randevuTarihi);
        Task<(bool Basarili, string Mesaj, RandevuDto? Randevu, ServisHatasi Hata)> RandevuGuncelleAsync(int randevuId, string kullaniciId, int evcilHayvanId, int hizmetId, int veterinerId, DateTime randevuTarihi);
        Task<(bool Basarili, string? HataMesaji, AsiTakvimiRaporDto? Rapor)> AsiTakvimiGetirByHayvanIdAsync(int hayvanId, ClaimsPrincipal kullanici);
        Task<(bool Basarili, string? HataMesaji, AsiTakvimiRaporDto? Rapor)> AsiTakvimiGetirByHayvanAdiAsync(string kullaniciId, string hayvanAdi);
        Task<List<HizmetCiroRaporDto>> HizmetCiroRaporuGetirAsync();
    }
}