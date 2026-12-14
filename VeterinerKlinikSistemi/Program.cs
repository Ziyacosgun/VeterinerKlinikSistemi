using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Veri;
using Microsoft.AspNetCore.Identity;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Services;
using Microsoft.AspNetCore.Authentication;
using VeterinerKlinikSistemi.Mcp;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddScoped<IKlinikServisi, KlinikServisi>();

builder.Services.AddHttpContextAccessor();

builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpApiKeyAuthenticationHandler>("McpApiKey", null);

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("McpYetkili", policy =>
    {
        policy.AddAuthenticationSchemes(IdentityConstants.ApplicationScheme, "McpApiKey");
        policy.RequireAuthenticatedUser();
    });
});

builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddDbContext<VeritabaniBaglami>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("VarsayilanBaglanti")));

builder.Services.AddIdentity<Kullanici, IdentityRole>(options =>
{
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 3;
})
.AddEntityFrameworkStores<VeritabaniBaglami>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.AccessDeniedPath = "/Hesap/ErisimReddedildi";
});
var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();
app.MapMcp("/mcp").RequireAuthorization("McpYetkili");

using (var scope = app.Services.CreateScope())
{
    await BaslangicVerisi.RolleriVeAdminiOlusturAsync(scope.ServiceProvider);
}

app.Run();
