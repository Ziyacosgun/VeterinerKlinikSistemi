using System.ComponentModel;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using ModelContextProtocol.Server;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Mcp
{
    [McpServerToolType]
    public class VeterinerMcpAraclari
    {
        private readonly IKlinikServisi _klinikServisi;
        private readonly IHttpContextAccessor _httpContextAccessor;

        private static readonly JsonSerializerOptions _jsonAyarlari = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        public VeterinerMcpAraclari(IKlinikServisi klinikServisi, IHttpContextAccessor httpContextAccessor)
        {
            _klinikServisi = klinikServisi;
            _httpContextAccessor = httpContextAccessor;
        }

        private string? AktifKullaniciIdGetir()
        {
            return _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        }

        [McpServerTool(Name = "veteriner_ve_hizmet_listesi")]
        [Description("Sistemdeki veteriner hekimleri, uzmanlık alanlarını ve verdikleri hizmetleri listeler.")]
        public async Task<string> VeterinerVeHizmetListesiAsync(
        [Description("Opsiyonel uzmanlık alanı filtresi (örn: egzotik, cerrahi)")] string uzmanlik = "")
        {
            var liste = await _klinikServisi.VeterinerleriGetirAsync(uzmanlik);
            return JsonSerializer.Serialize(liste, _jsonAyarlari);
        }

        [McpServerTool(Name = "uygun_saatler")]
        [Description("Belirtilen hizmetId ve tarih (YYYY-AA-GG) için boş olan veteriner hekim ve saat aralıklarını listeler.")]
        public async Task<string> UygunSaatlerAsync(
            [Description("Hizmet ID numarası")] int hizmetId,
            [Description("Tarih (YYYY-AA-GG formatında, örn: 2026-12-20)")] string tarih)
        {
            if (!DateTime.TryParseExact(
               tarih,
               "yyyy-MM-dd",
               System.Globalization.CultureInfo.InvariantCulture,
               System.Globalization.DateTimeStyles.None,
                out var parsedTarih))
            {
                return JsonSerializer.Serialize(new { basarili = false, mesaj = "Geçersiz tarih formatı. YYYY-AA-GG kullanınız." }, _jsonAyarlari);
            }

            var sonuc = await _klinikServisi.UygunSaatleriGetirAsync(hizmetId, parsedTarih);
            if (!sonuc.Basarili)
            {
                return JsonSerializer.Serialize(new { basarili = false, mesaj = sonuc.HataMesaji }, _jsonAyarlari);
            }

            return JsonSerializer.Serialize(new
            {
                basarili = true,
                toplamUygunSlot = sonuc.UygunSlotlar.Count,
                uygunSaatler = sonuc.UygunSlotlar
            }, _jsonAyarlari);
        }

        [McpServerTool(Name = "asi_takvimi")]
        [Description("Giriş yapmış hayvan sahibine ait evcil hayvanın geçmiş ve yaklaşan aşı kayıtlarını döndürür.")]
        public async Task<string> AsiTakvimiAsync(
            [Description("Evcil hayvanın adı (örn: Pamuk)")] string hayvanAdi)
        {
            var kullaniciId = AktifKullaniciIdGetir();
            if (string.IsNullOrEmpty(kullaniciId))
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    mesaj = "Kullanıcı kimliği doğrulanamadı. Geçerli bir MCP API anahtarı kullanınız."
                }, _jsonAyarlari);
            }

            var sonuc = await _klinikServisi.AsiTakvimiGetirByHayvanAdiAsync(kullaniciId, hayvanAdi);
            if (!sonuc.Basarili)
            {
                return JsonSerializer.Serialize(new { basarili = false, mesaj = sonuc.HataMesaji }, _jsonAyarlari);
            }

            return JsonSerializer.Serialize(sonuc.Rapor, _jsonAyarlari);
        }

        [McpServerTool(Name = "randevu_olustur")]
        [Description("Giriş yapmış hayvan sahibi adına 'Bekliyor' durumunda yeni randevu oluşturur; saat doluysa veya hekim müsait değilse nedenini açıklar.")]
        public async Task<string> RandevuOlusturAsync(
            [Description("Evcil hayvan ID numarası")] int evcilHayvanId,
            [Description("Hizmet ID numarası")] int hizmetId,
            [Description("Veteriner hekim ID numarası")] int veterinerId,
            [Description("Randevu tarih ve saati (YYYY-AA-GGTHH:mm formatında, örn: 2026-12-20T10:00)")] string randevuTarihi)
        {
            var kullaniciId = AktifKullaniciIdGetir();
            if (string.IsNullOrEmpty(kullaniciId))
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    mesaj = "Yetkilendirme hatası: X-Kullanici-Email başlığı ile geçerli bir üye hesabı belirtilmelidir."
                }, _jsonAyarlari);
            }

            if (!DateTime.TryParseExact(
                 randevuTarihi,
                 "yyyy-MM-ddTHH:mm",
                 System.Globalization.CultureInfo.InvariantCulture,
                 System.Globalization.DateTimeStyles.None,
                 out var parsedTarih))
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    mesaj = "Geçersiz tarih/saat formatı. Örnek: 2026-12-20T10:00"
                }, _jsonAyarlari);
            }

            var sonuc = await _klinikServisi.RandevuOlusturAsync(
                kullaniciId, evcilHayvanId, hizmetId, veterinerId, parsedTarih);

            return JsonSerializer.Serialize(new
            {
                basarili = sonuc.Basarili,
                mesaj = sonuc.Mesaj,
                randevu = sonuc.Randevu
            }, _jsonAyarlari);
        }
    }
}