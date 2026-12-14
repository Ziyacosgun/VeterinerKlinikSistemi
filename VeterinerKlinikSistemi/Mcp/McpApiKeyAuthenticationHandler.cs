using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VeterinerKlinikSistemi.Veri;

namespace VeterinerKlinikSistemi.Mcp
{
    public class McpApiKeyAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        private readonly IConfiguration _configuration;
        private readonly VeritabaniBaglami _baglam;

        public McpApiKeyAuthenticationHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            IConfiguration configuration,
            VeritabaniBaglami baglam)
            : base(options, logger, encoder)
        {
            _configuration = configuration;
            _baglam = baglam;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue("X-Mcp-Api-Key", out var gelenAnahtar))
            {
                return AuthenticateResult.NoResult();
            }

            var beklenenAnahtar = _configuration["McpAyarlari:ApiKey"];
            if (string.IsNullOrWhiteSpace(beklenenAnahtar) || gelenAnahtar != beklenenAnahtar)
            {
                return AuthenticateResult.Fail("Geçersiz MCP API Anahtarı.");
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, "McpClient")
            };

            // İstemci hangi üye adına işlem yapıyorsa sadece o kullanıcının Id'sini claim'e ekle
            if (Request.Headers.TryGetValue("X-Kullanici-Email", out var emailHeader) &&
                !string.IsNullOrWhiteSpace(emailHeader))
            {
                var email = emailHeader.ToString().Trim().ToLower();
                var kullanici = await _baglam.Users
                    .FirstOrDefaultAsync(u => u.Email != null && u.Email.ToLower() == email);

                if (kullanici != null)
                {
                    claims.Add(new Claim(ClaimTypes.NameIdentifier, kullanici.Id));
                    claims.Add(new Claim(ClaimTypes.Email, kullanici.Email!));
                }
            }

            var identity = new ClaimsIdentity(claims, Scheme.Name);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, Scheme.Name);

            return AuthenticateResult.Success(ticket);
        }
    }
}