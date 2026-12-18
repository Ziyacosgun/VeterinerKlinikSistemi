using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.DTOs
{
    public class VeterinerDto
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public string KlinikAdi { get; set; } = string.Empty;
        public List<string> Hizmetler { get; set; } = new();
    }

    public class UygunSaatSlotDto
    {
        public int VeterinerId { get; set; }
        public string VeterinerAdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public string KlinikAdi { get; set; } = string.Empty;
        public string Tarih { get; set; } = string.Empty;
        public string BaslangicSaati { get; set; } = string.Empty;
        public string BitisSaati { get; set; } = string.Empty;
        public string HizmetAdi { get; set; } = string.Empty;
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
    }

    public class RandevuOlusturApiDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "ID pozitif olmalıdır.")]
        public int EvcilHayvanId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "ID pozitif olmalıdır.")]
        public int HizmetId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "ID pozitif olmalıdır.")]
        public int VeterinerId { get; set; }

        [Required]
        public DateTime RandevuTarihi { get; set; }
    }

    public class RandevuDto
    {
        public int Id { get; set; }
        public string EvcilHayvanAdi { get; set; } = string.Empty;
        public string HizmetAdi { get; set; } = string.Empty;
        public string VeterinerAdi { get; set; } = string.Empty;
        public string KlinikAdi { get; set; } = string.Empty;
        public DateTime RandevuTarihi { get; set; }
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
        public string Durum { get; set; } = string.Empty;
    }

    public class AsiKaydiDto
    {
        public int Id { get; set; }
        public string AsiAdi { get; set; } = string.Empty;
        public DateTime YapildigiTarih { get; set; }
        public DateTime? SonrakiDozTarihi { get; set; }
        public int? KalanGun { get; set; }
    }

    public class AsiTakvimiRaporDto
    {
        public int EvcilHayvanId { get; set; }
        public string EvcilHayvanAdi { get; set; } = string.Empty;
        public string Tur { get; set; } = string.Empty;
        public string Irk { get; set; } = string.Empty;
        public List<AsiKaydiDto> GecmisAsilar { get; set; } = new();
        public List<AsiKaydiDto> YaklasanAsilar { get; set; } = new();
    }

    public class HizmetCiroRaporDto
    {
        public int HizmetId { get; set; }
        public string HizmetAdi { get; set; } = string.Empty;
        public int ToplamRandevuSayisi { get; set; }
        public int TamamlananRandevuSayisi { get; set; }
        public decimal ToplamCiro { get; set; }
    }
}