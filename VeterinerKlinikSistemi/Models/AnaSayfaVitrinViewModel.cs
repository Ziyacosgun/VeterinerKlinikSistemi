namespace VeterinerKlinikSistemi.Models
{
    public class AnaSayfaVitrinViewModel
    {
        public List<Klinik> Klinikler { get; set; } = new();
        public List<Hizmet> Hizmetler { get; set; } = new();
        public List<Veteriner> Veterinerler { get; set; } = new();
    }
}