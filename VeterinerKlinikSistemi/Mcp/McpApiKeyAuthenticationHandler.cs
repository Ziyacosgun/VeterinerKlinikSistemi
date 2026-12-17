using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Mcp
{
    public class McpApiKeyAuthenticationHandler
        : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        private readonly IConfiguration _configuration;

        private readonly UserManager<Kullanici>
            _kullaniciYoneticisi;

        public McpApiKeyAuthenticationHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            IConfiguration configuration,
            UserManager<Kullanici> kullaniciYoneticisi)
            : base(options, logger, encoder)
        {
            _configuration = configuration;
            _kullaniciYoneticisi = kullaniciYoneticisi;
        }

        protected override async Task<AuthenticateResult>
            HandleAuthenticateAsync()
        {
            // 1. API anahtarı gönderilmiş mi?
            if (!Request.Headers.TryGetValue(
                "X-Mcp-Api-Key", out var anahtarBasligi))
            {
                return AuthenticateResult.NoResult();
            }

            // 2. Boş veya birden fazla anahtarı reddet.
            if (anahtarBasligi.Count != 1 ||
                string.IsNullOrWhiteSpace(anahtarBasligi[0]))
            {
                return AuthenticateResult.Fail(
                    "Geçersiz MCP API anahtarı.");
            }

            var gelenAnahtar = anahtarBasligi[0]!;

            // 3. User Secrets içerisindeki kullanıcıları getir.
            var kullanicilar = _configuration
                .GetSection("McpAyarlari:Kullanicilar")
                .GetChildren();

            var gelenAnahtarBytes =
                Encoding.UTF8.GetBytes(gelenAnahtar);

            string? kullaniciId = null;

            // 4. Anahtarın hangi kullanıcıya ait olduğunu bul.
            foreach (var kayit in kullanicilar)
            {
                var kayitliAnahtar = kayit["ApiKey"];

                if (string.IsNullOrWhiteSpace(kayitliAnahtar))
                {
                    continue;
                }

                var kayitliAnahtarBytes =
                    Encoding.UTF8.GetBytes(kayitliAnahtar);

                if (CryptographicOperations.FixedTimeEquals(
                    gelenAnahtarBytes,
                    kayitliAnahtarBytes))
                {
                    // Aynı anahtar iki hesaba atanmışsa reddet.
                    if (kullaniciId != null ||
                        string.IsNullOrWhiteSpace(
                            kayit["KullaniciId"]))
                    {
                        return AuthenticateResult.Fail(
                            "Geçersiz MCP kullanıcı ayarı.");
                    }

                    kullaniciId = kayit["KullaniciId"];
                }
            }

            // 5. Anahtar hiçbir kullanıcıya ait değilse reddet.
            if (string.IsNullOrWhiteSpace(kullaniciId))
            {
                return AuthenticateResult.Fail(
                    "Geçersiz MCP API anahtarı.");
            }

            // 6. Kullanıcıyı Identity üzerinden doğrula.
            var kullanici = await _kullaniciYoneticisi
                .FindByIdAsync(kullaniciId);

            if (kullanici == null)
            {
                return AuthenticateResult.Fail(
                    "Kullanıcı doğrulanamadı.");
            }

            // 7. Kullanıcının üye rolünde olduğunu kontrol et.
            if (!await _kullaniciYoneticisi
                .IsInRoleAsync(kullanici, "Uye"))
            {
                return AuthenticateResult.Fail(
                    "MCP erişim yetkisi bulunmamaktadır.");
            }

            // 8. Kilitlenmiş hesaplara izin verme.
            if (await _kullaniciYoneticisi
                .IsLockedOutAsync(kullanici))
            {
                return AuthenticateResult.Fail(
                    "Kullanıcı hesabı kilitli.");
            }

            // 9. Doğrulanmış kullanıcı kimliğini oluştur.
            var claims = new List<Claim>
            {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    kullanici.Id),

                new Claim(
                    ClaimTypes.Name,
                    kullanici.UserName ?? kullanici.Id),

                new Claim(
                    ClaimTypes.Role,
                    "Uye")
            };

            if (!string.IsNullOrWhiteSpace(kullanici.Email))
            {
                claims.Add(new Claim(
                    ClaimTypes.Email,
                    kullanici.Email));
            }

            var identity = new ClaimsIdentity(
                claims,
                Scheme.Name);

            var principal = new ClaimsPrincipal(identity);

            var ticket = new AuthenticationTicket(
                principal,
                Scheme.Name);

            return AuthenticateResult.Success(ticket);
        }
    }
}