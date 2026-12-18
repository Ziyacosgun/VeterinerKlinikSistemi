using VeterinerKlinikSistemi.DTOs;

namespace VeterinerKlinikSistemi.Services
{
    public interface IKlinikServisi
    {
        Task<List<VeterinerDto>> VeterinerleriGetirAsync(string? uzmanlik = null, int? hizmetId = null);
        Task<(bool Basarili, string? HataMesaji, List<UygunSaatSlotDto> UygunSlotlar)> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih);
        Task<(bool Basarili, string Mesaj, RandevuDto? Randevu)> RandevuOlusturAsync(string kullaniciId, int evcilHayvanId, int hizmetId, int veterinerId, DateTime randevuTarihi);
        Task<(bool Basarili, string Mesaj, RandevuDto? Randevu)> RandevuGuncelleAsync(int randevuId, string kullaniciId, int evcilHayvanId, int hizmetId, int veterinerId, DateTime randevuTarihi);
        Task<(bool Basarili, string? HataMesaji, AsiTakvimiRaporDto? Rapor)> AsiTakvimiGetirByHayvanIdAsync(int hayvanId, string? sahipId = null);
        Task<(bool Basarili, string? HataMesaji, AsiTakvimiRaporDto? Rapor)> AsiTakvimiGetirByHayvanAdiAsync(string kullaniciId, string hayvanAdi);
        Task<List<HizmetCiroRaporDto>> HizmetCiroRaporuGetirAsync();
    }
}