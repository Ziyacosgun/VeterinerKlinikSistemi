using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Veri;

namespace VeterinerKlinikSistemi.Services
{
    public class KlinikServisi : IKlinikServisi
    {
        private readonly VeritabaniBaglami _baglam;

        public KlinikServisi(VeritabaniBaglami baglam)
        {
            _baglam = baglam;
        }

        // 1. LINQ ile uzmanlık alanına ve hizmete göre veteriner filtreleme
        public async Task<List<VeterinerDto>> VeterinerleriGetirAsync(string? uzmanlik = null, int? hizmetId = null)
        {
            var sorgu = (hizmetId.HasValue ? _baglam.RandevuHekimleri() : _baglam.Veterinerler.AsQueryable())
                .Include(v => v.Klinik)
                .Include(v => v.Hizmetler)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(uzmanlik))
            {
                var aranan = uzmanlik.Trim().ToLower();
                sorgu = sorgu.Where(v => v.UzmanlikAlani.ToLower().Contains(aranan));
            }

            if (hizmetId.HasValue)
            {
                sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId.Value && h.KlinikId == v.KlinikId));
            }

            return await sorgu
                .OrderBy(v => v.AdSoyad)
                .Select(v => new VeterinerDto
                {
                    Id = v.Id,
                    AdSoyad = v.AdSoyad,
                    UzmanlikAlani = v.UzmanlikAlani,
                    KlinikAdi = v.Klinik != null ? v.Klinik.Ad : string.Empty,
                    Hizmetler = v.Hizmetler.Where(h => h.KlinikId == v.KlinikId).Select(h => h.Ad).ToList()
                })
                .ToListAsync();
        }

        // 2. Belirli tarih ve hizmet için uygun hekim ve boş saat aralıklarını hesaplama
        public async Task<(bool Basarili, string? HataMesaji, List<UygunSaatSlotDto> UygunSlotlar, ServisHatasi Hata)> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih)
        {
            if (tarih.Date < DateTime.Today)
            {
                return (false, "Geçmiş bir tarih için uygun saat sorgulanamaz.", new List<UygunSaatSlotDto>(), ServisHatasi.GecersizIstek);
            }

            var hizmet = await _baglam.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
            {
                return (false, "Belirtilen hizmet bulunamadı.", new List<UygunSaatSlotDto>(), ServisHatasi.Bulunamadi);
            }

            if (hizmet.SureDakika < 5 || hizmet.SureDakika > 480)
                return (false, "Geçersiz hizmet süresi.", new List<UygunSaatSlotDto>(), ServisHatasi.GecersizIstek);
            var gun = tarih.DayOfWeek;

            var veterinerler = await _baglam.RandevuHekimleri()
                .Include(v => v.Klinik)
                .Include(v => v.Musaitlikler)
                .Where(v => v.KlinikId == hizmet.KlinikId && v.Hizmetler.Any(h => h.Id == hizmetId))
                .ToListAsync();

            var veterinerIdListesi = veterinerler.Select(v => v.Id).ToList();

            var gununRandevulari = await _baglam.Randevular
                .Where(r => veterinerIdListesi.Contains(r.VeterinerId) &&
                            r.RandevuTarihi.Date == tarih.Date &&
                            r.Durum != RandevuDurumu.Reddedildi)
                .ToListAsync();

            var uygunSlotlar = new List<UygunSaatSlotDto>();

            foreach (var vet in veterinerler)
            {
                var gunlukCalisma = vet.Musaitlikler
                    .Where(m => m.Gun == gun)
                    .OrderBy(m => m.BaslangicSaati)
                    .ToList();

                var vetRandevulari = gununRandevulari
                    .Where(r => r.VeterinerId == vet.Id)
                    .ToList();

                foreach (var aralik in gunlukCalisma)
                {
                    if (vet.Klinik == null) continue;
                    var mevcutSaat = aralik.BaslangicSaati < vet.Klinik.AcilisSaati
                        ? vet.Klinik.AcilisSaati : aralik.BaslangicSaati;
                    var sonSaat = aralik.BitisSaati > vet.Klinik.KapanisSaati
                        ? vet.Klinik.KapanisSaati : aralik.BitisSaati;
                    var hizmetSuresi = TimeSpan.FromMinutes(hizmet.SureDakika);

                    while (mevcutSaat + hizmetSuresi <= sonSaat)
                    {
                        var slotBaslangic = tarih.Date.Add(mevcutSaat);
                        var slotBitis = slotBaslangic.AddMinutes(hizmet.SureDakika);

                        bool gecmisMi = slotBaslangic <= DateTime.Now;
                        bool cakismaVar = vetRandevulari.Any(r =>
                            r.RandevuTarihi < slotBitis &&
                            slotBaslangic < r.RandevuTarihi.AddMinutes(r.SureDakika));

                        if (!gecmisMi && !cakismaVar)
                        {
                            uygunSlotlar.Add(new UygunSaatSlotDto
                            {
                                VeterinerId = vet.Id,
                                VeterinerAdSoyad = vet.AdSoyad,
                                UzmanlikAlani = vet.UzmanlikAlani,
                                KlinikAdi = vet.Klinik?.Ad ?? string.Empty,
                                Tarih = tarih.ToString("yyyy-MM-dd"),
                                BaslangicSaati = mevcutSaat.ToString(@"hh\:mm"),
                                BitisSaati = (mevcutSaat + hizmetSuresi).ToString(@"hh\:mm"),
                                HizmetAdi = hizmet.Ad,
                                SureDakika = hizmet.SureDakika,
                                Ucret = hizmet.Ucret
                            });
                        }

                        mevcutSaat = mevcutSaat.Add(hizmetSuresi);
                    }
                }
            }

            return (true, null, uygunSlotlar, ServisHatasi.Yok);
        }

        // MVC, REST ve MCP aynı kuralları kullanır. Oluşturma bir düzenleme ID'si kabul etmez.
        public Task<(bool Basarili, string Mesaj, RandevuDto? Randevu, ServisHatasi Hata)> RandevuOlusturAsync(
            string kullaniciId, int evcilHayvanId, int hizmetId, int veterinerId, DateTime randevuTarihi) =>
            RandevuKaydetAsync(null, kullaniciId, evcilHayvanId, hizmetId, veterinerId, randevuTarihi);

        public Task<(bool Basarili, string Mesaj, RandevuDto? Randevu, ServisHatasi Hata)> RandevuGuncelleAsync(
            int randevuId, string kullaniciId, int evcilHayvanId, int hizmetId, int veterinerId, DateTime randevuTarihi) =>
            RandevuKaydetAsync(randevuId, kullaniciId, evcilHayvanId, hizmetId, veterinerId, randevuTarihi);

        private async Task<(bool Basarili, string Mesaj, RandevuDto? Randevu, ServisHatasi Hata)> RandevuKaydetAsync(
            int? randevuId, string kullaniciId, int evcilHayvanId, int hizmetId, int veterinerId, DateTime randevuTarihi)
        {
            if (string.IsNullOrWhiteSpace(kullaniciId))
                return (false, "Oturum doğrulanamadı.", null, ServisHatasi.OturumYok);

            if (randevuTarihi <= DateTime.Now)
            {
                return (false, "Geçmiş bir tarih veya saat için randevu alamazsınız.", null, ServisHatasi.GecersizIstek);
            }

            await using var islem = await _baglam.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable);

            Randevu? mevcut = null;
            if (randevuId.HasValue)
            {
                mevcut = await _baglam.Randevular.FirstOrDefaultAsync(r =>
                    r.Id == randevuId.Value && r.EvcilHayvan!.SahipId == kullaniciId &&
                    r.Durum == RandevuDurumu.Bekliyor);
                if (mevcut == null)
                    return (false, "Randevu bulunamadı veya artık düzenlenemiyor.", null, ServisHatasi.Bulunamadi);
            }

            var hayvan = await _baglam.EvcilHayvanlar
                .FirstOrDefaultAsync(e => e.Id == evcilHayvanId && e.SahipId == kullaniciId);
            if (hayvan == null)
            {
                return (false, "Geçersiz evcil hayvan seçimi veya bu hayvana erişim yetkiniz yok.", null, ServisHatasi.Bulunamadi);
            }

            var hizmet = await _baglam.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
            {
                return (false, "Geçersiz hizmet seçimi.", null, ServisHatasi.Bulunamadi);
            }

            var veteriner = await _baglam.RandevuHekimleri()
                .Include(v => v.Klinik)
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == veterinerId);

            if (veteriner == null)
            {
                return (false, "Seçilen veteriner hekim bulunamadı.", null, ServisHatasi.Bulunamadi);
            }

            if (!veteriner.Hizmetler.Any(h => h.Id == hizmetId))
            {
                return (false, $"{veteriner.AdSoyad} seçilen '{hizmet.Ad}' hizmetini vermemektedir.", null, ServisHatasi.GecersizIstek);
            }

            if (veteriner.Klinik == null || veteriner.KlinikId != hizmet.KlinikId)
                return (false, "Hekim ve hizmet aynı klinikte olmalıdır.", null, ServisHatasi.GecersizIstek);
            if (hizmet.SureDakika < 5 || hizmet.SureDakika > 480 ||
                randevuTarihi > DateTime.MaxValue.AddMinutes(-hizmet.SureDakika))
                return (false, "Geçersiz tarih veya hizmet süresi.", null, ServisHatasi.GecersizIstek);

            var baslangic = randevuTarihi;
            var bitis = baslangic.AddMinutes(hizmet.SureDakika);
            var gun = baslangic.DayOfWeek;
            var baslangicSaati = baslangic.TimeOfDay;
            var bitisSaati = bitis.TimeOfDay;

            if (bitis.Date != baslangic.Date ||
                baslangicSaati < veteriner.Klinik.AcilisSaati ||
                bitisSaati > veteriner.Klinik.KapanisSaati)
                return (false, "Randevunun tamamı klinik saatleri içinde olmalıdır.", null, ServisHatasi.GecersizIstek);

            bool musaitMi = await _baglam.VeterinerMusaitlikleri.AnyAsync(m =>
                m.VeterinerId == veterinerId &&
                m.Gun == gun &&
                m.BaslangicSaati <= baslangicSaati &&
                m.BitisSaati >= bitisSaati);

            if (!musaitMi)
            {
                return (false, "Seçilen veteriner bu gün ve saat aralığında çalışmamaktadır.", null, ServisHatasi.GecersizIstek);
            }

            var digerleri = _baglam.Randevular.Where(r =>
                r.VeterinerId == veterinerId && r.Durum != RandevuDurumu.Reddedildi);
            if (randevuId.HasValue)
                digerleri = digerleri.Where(r => r.Id != randevuId.Value);

            var cakisanRandevu = await digerleri.FirstOrDefaultAsync(r =>
                r.RandevuTarihi < bitis &&
                baslangic < r.RandevuTarihi.AddMinutes(r.SureDakika));

            if (cakisanRandevu != null)
            {
                var doluAralik = $"{cakisanRandevu.RandevuTarihi:HH:mm} - {cakisanRandevu.RandevuTarihi.AddMinutes(cakisanRandevu.SureDakika):HH:mm}";
                return (false, $"Çakışma tespit edildi: Hekimin {doluAralik} saatleri arasında başka bir randevusu bulunmaktadır.", null, ServisHatasi.Cakisma);
            }

            var kayit = mevcut ?? new Randevu { Durum = RandevuDurumu.Bekliyor };
            kayit.EvcilHayvanId = evcilHayvanId;
            kayit.HizmetId = hizmetId;
            kayit.VeterinerId = veterinerId;
            kayit.RandevuTarihi = randevuTarihi;
            kayit.SureDakika = hizmet.SureDakika;
            kayit.Ucret = hizmet.Ucret;
            if (mevcut == null) _baglam.Randevular.Add(kayit);
            await _baglam.SaveChangesAsync();
            await islem.CommitAsync();

            var dto = new RandevuDto
            {
                Id = kayit.Id,
                EvcilHayvanAdi = hayvan.Ad,
                HizmetAdi = hizmet.Ad,
                VeterinerAdi = veteriner.AdSoyad,
                KlinikAdi = veteriner.Klinik?.Ad ?? string.Empty,
                RandevuTarihi = kayit.RandevuTarihi,
                SureDakika = kayit.SureDakika,
                Ucret = kayit.Ucret,
                Durum = kayit.Durum.ToString()
            };

            return (true, randevuId.HasValue ? "Randevunuz güncellendi. Veteriner onayı bekleniyor." : "Randevunuz başarıyla oluşturuldu. Veteriner onayı bekleniyor.", dto, ServisHatasi.Yok);
        }

        // Kimlik ve roller yalnızca sunucudaki doğrulanmış oturumdan alınır.
        public async Task<RandevuDto?> RandevuGetirAsync(int id, ClaimsPrincipal kullanici)
        {
            var uid = kullanici.FindFirstValue(ClaimTypes.NameIdentifier);
            if (kullanici.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(uid))
                return null;

            var sorgu = _baglam.Randevular.AsNoTracking().Where(r => r.Id == id);
            if (!kullanici.IsInRole("Admin"))
            {
                bool uye = kullanici.IsInRole("Uye");
                bool hekim = kullanici.IsInRole("Veteriner");
                sorgu = sorgu.Where(r => (uye && r.EvcilHayvan!.SahipId == uid) ||
                    (hekim && r.Veteriner!.KullaniciId == uid));
            }

            return await sorgu.Select(r => new RandevuDto
            {
                Id = r.Id,
                EvcilHayvanAdi = r.EvcilHayvan!.Ad,
                HizmetAdi = r.Hizmet!.Ad,
                VeterinerAdi = r.Veteriner!.AdSoyad,
                KlinikAdi = r.Veteriner!.Klinik!.Ad,
                RandevuTarihi = r.RandevuTarihi,
                SureDakika = r.SureDakika,
                Ucret = r.Ucret,
                Durum = r.Durum.ToString()
            }).FirstOrDefaultAsync();
        }

        // 4. Hayvan ID'sine göre geçmiş ve yaklaşan aşı takvimi
        public async Task<(bool Basarili, string? HataMesaji, AsiTakvimiRaporDto? Rapor)> AsiTakvimiGetirByHayvanIdAsync(int hayvanId, ClaimsPrincipal kullanici)
        {
            var sorgu = _baglam.EvcilHayvanlar
                .Include(e => e.AsiKayitlari)
                .AsQueryable();

            var uid = kullanici.FindFirstValue(ClaimTypes.NameIdentifier);
            if (kullanici.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(uid))
                return (false, "Kullanıcı doğrulanamadı.", null);

            if (!kullanici.IsInRole("Admin"))
            {
                bool uye = kullanici.IsInRole("Uye");
                bool hekim = kullanici.IsInRole("Veteriner");
                sorgu = sorgu.Where(e => (uye && e.SahipId == uid) ||
                    (hekim && e.Randevular.Any(r => r.Veteriner!.KullaniciId == uid &&
                     (r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi))));
            }

            var hayvan = await sorgu.FirstOrDefaultAsync(e => e.Id == hayvanId);
            if (hayvan == null)
            {
                return (false, "Evcil hayvan bulunamadı veya bu kayda erişim yetkiniz yok.", null);
            }

            return (true, null, AsiRaporuOlustur(hayvan));
        }

        // 5. Hayvan adına göre (kullanıcıya ait) aşı takvimi (MCP aracı için)
        public async Task<(bool Basarili, string? HataMesaji, AsiTakvimiRaporDto? Rapor)> AsiTakvimiGetirByHayvanAdiAsync(string kullaniciId, string hayvanAdi)
        {
            if (string.IsNullOrWhiteSpace(hayvanAdi))
            {
                return (false, "Evcil hayvan adı belirtilmelidir.", null);
            }

            var aranan = hayvanAdi.Trim().ToLower();

            var hayvanlar = await _baglam.EvcilHayvanlar
                .Include(e => e.AsiKayitlari)
                .Where(e => e.SahipId == kullaniciId
                    && e.Ad.Trim().ToLower() == aranan)
                .Take(2)
                .ToListAsync();

            if (hayvanlar.Count > 1)
            {
                return (false,
                    "Hesabınızda aynı isimde birden fazla evcil hayvan bulunmaktadır.",
                    null);
            }

            var hayvan = hayvanlar.FirstOrDefault();
            if (hayvan == null)
            {
                return (false, $"Hesabınıza kayıtlı '{hayvanAdi}' isminde bir evcil hayvan bulunamadı.", null);
            }

            return (true, null, AsiRaporuOlustur(hayvan));
        }

        private static AsiTakvimiRaporDto AsiRaporuOlustur(EvcilHayvan hayvan)
        {
            var bugun = DateTime.Today;

            var gecmisAsilar = hayvan.AsiKayitlari
                .OrderByDescending(a => a.YapildigiTarih)
                .Select(a => new AsiKaydiDto
                {
                    Id = a.Id,
                    AsiAdi = a.AsiAdi,
                    YapildigiTarih = a.YapildigiTarih,
                    SonrakiDozTarihi = a.SonrakiDozTarihi
                })
                .ToList();

            var yaklasanAsilar = hayvan.AsiKayitlari
                .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value.Date >= bugun)
                .OrderBy(a => a.SonrakiDozTarihi)
                .Select(a => new AsiKaydiDto
                {
                    Id = a.Id,
                    AsiAdi = a.AsiAdi,
                    YapildigiTarih = a.YapildigiTarih,
                    SonrakiDozTarihi = a.SonrakiDozTarihi,
                    KalanGun = (a.SonrakiDozTarihi!.Value.Date - bugun).Days
                })
                .ToList();

            return new AsiTakvimiRaporDto
            {
                EvcilHayvanId = hayvan.Id,
                EvcilHayvanAdi = hayvan.Ad,
                Tur = hayvan.Tur,
                Irk = hayvan.Irk,
                GecmisAsilar = gecmisAsilar,
                YaklasanAsilar = yaklasanAsilar
            };
        }

        // 6. LINQ GroupBy ile hizmet türüne göre randevu sayısı ve ciro raporu
        public async Task<List<HizmetCiroRaporDto>> HizmetCiroRaporuGetirAsync()
        {
            return await _baglam.Hizmetler
                .Select(h => new HizmetCiroRaporDto
                {
                    HizmetId = h.Id,
                    HizmetAdi = h.Ad,
                    ToplamRandevuSayisi = _baglam.Randevular.Count(r => r.HizmetId == h.Id && r.Durum != RandevuDurumu.Reddedildi),
                    TamamlananRandevuSayisi = _baglam.Randevular.Count(r => r.HizmetId == h.Id && r.Durum == RandevuDurumu.Tamamlandi),
                    ToplamCiro = _baglam.Randevular
                        .Where(r => r.HizmetId == h.Id && r.Durum == RandevuDurumu.Tamamlandi)
                        .Sum(r => (decimal?)r.Ucret) ?? 0m
                })
                .OrderByDescending(x => x.ToplamCiro)
                .ToListAsync();
        }
    }
}