using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models;

public class AsiFormViewModel : IValidatableObject
{
    public int RandevuId { get; set; }
    public int? AsiId { get; set; }

    [Display(Name = "Aşı adı")]
    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Aşı adı en fazla 100 karakter olabilir.")]
    public string AsiAdi { get; set; } = "";

    [Display(Name = "Yapıldığı tarih")]
    [Required(ErrorMessage = "Aşının yapıldığı tarihi girin.")]
    [DataType(DataType.Date)]
    public DateTime? YapildigiTarih { get; set; }

    [Display(Name = "Sonraki doz tarihi (isteğe bağlı)")]
    [DataType(DataType.Date)]
    public DateTime? SonrakiDozTarihi { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (YapildigiTarih is not DateTime tarih) yield break;
        if (tarih.Date > DateTime.Today)
            yield return new ValidationResult("Aşı tarihi gelecekte olamaz.",
                new[] { nameof(YapildigiTarih) });
        if (SonrakiDozTarihi is DateTime doz && doz.Date <= tarih.Date)
            yield return new ValidationResult("Sonraki doz, aşı tarihinden sonra olmalıdır.",
                new[] { nameof(SonrakiDozTarihi) });
    }
}
