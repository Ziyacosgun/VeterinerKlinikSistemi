using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models;

public class RandevuDuzenleViewModel
{
    [Range(1, int.MaxValue,
        ErrorMessage = "Evcil hayvan seçin.")]
    public int EvcilHayvanId { get; set; }

    [Range(1, int.MaxValue,
        ErrorMessage = "Hizmet seçin.")]
    public int HizmetId { get; set; }

    [Range(1, int.MaxValue,
        ErrorMessage = "Veteriner seçin.")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Tarih ve saat seçin.")]
    public DateTime? RandevuTarihi { get; set; }
}