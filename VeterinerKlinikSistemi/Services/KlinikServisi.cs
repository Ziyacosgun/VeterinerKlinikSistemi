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
            var sorgu = _baglam.Veterinerler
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
                sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId.Value));
            }

            return await sorgu
                .OrderBy(v => v.AdSoyad)
                .Select(v => new VeterinerDto
                {
                    Id = v.Id,
                    AdSoyad = v.AdSoyad,
                    UzmanlikAlani = v.UzmanlikAlani,
                    KlinikAdi = v.Klinik != null ? v.Klinik.Ad : string.Empty,
                    Hizmetler = v.Hizmetler.Select(h => h.Ad).ToList()
                })
                .ToListAsync();
        }

        // 2. Belirli tarih ve hizmet için uygun hekim ve boş saat aralıklarını hesaplama
        public async Task<(bool Basarili, string? HataMesaji, List<UygunSaatSlotDto> UygunSlotlar)> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih)
        {
            var hizmet = await _baglam.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
            {
                return (false, "Belirtilen hizmet bulunamadı.", new List<UygunSaatSlotDto>());
            }

            if (tarih.Date < DateTime.Today)
            {
                return (false, "Geçmiş bir tarih için uygun saat sorgulanamaz.", new List<UygunSaatSlotDto>());
            }

            var gun = tarih.DayOfWeek;

            var veterinerler = await _baglam.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.Musaitlikler)
                .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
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
                    var mevcutSaat = aralik.BaslangicSaati;
                    var hizmetSuresi = TimeSpan.FromMinutes(hizmet.SureDakika);

                    while (mevcutSaat + hizmetSuresi <= aralik.BitisSaati)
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

            return (true, null, uygunSlotlar);
        }

        // 3. Tek merkezden çakışma ve müsaitlik kontrollü randevu oluşturma (MVC, API ve MCP ortak kullanır)
        public async Task<(bool Basarili, string Mesaj, RandevuDto? Randevu)> RandevuOlusturAsync(
            string kullaniciId, int evcilHayvanId, int hizmetId, int veterinerId, DateTime randevuTarihi)
        {
            if (randevuTarihi <= DateTime.Now)
            {
                return (false, "Geçmiş bir tarih veya saat için randevu alamazsınız.", null);
            }

            var hayvan = await _baglam.EvcilHayvanlar
                .FirstOrDefaultAsync(e => e.Id == evcilHayvanId && e.SahipId == kullaniciId);
            if (hayvan == null)
            {
                return (false, "Geçersiz evcil hayvan seçimi veya bu hayvana erişim yetkiniz yok.", null);
            }

            var hizmet = await _baglam.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
            {
                return (false, "Geçersiz hizmet seçimi.", null);
            }

            var veteriner = await _baglam.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == veterinerId);

            if (veteriner == null)
            {
                return (false, "Seçilen veteriner hekim bulunamadı.", null);
            }

            if (!veteriner.Hizmetler.Any(h => h.Id == hizmetId))
            {
                return (false, $"{veteriner.AdSoyad} seçilen '{hizmet.Ad}' hizmetini vermemektedir.", null);
            }

            var baslangic = randevuTarihi;
            var bitis = baslangic.AddMinutes(hizmet.SureDakika);
            var gun = baslangic.DayOfWeek;
            var baslangicSaati = baslangic.TimeOfDay;
            var bitisSaati = bitis.TimeOfDay;

            bool musaitMi = await _baglam.VeterinerMusaitlikleri.AnyAsync(m =>
                m.VeterinerId == veterinerId &&
                m.Gun == gun &&
                m.BaslangicSaati <= baslangicSaati &&
                m.BitisSaati >= bitisSaati);

            if (!musaitMi)
            {
                return (false, "Seçilen veteriner bu gün ve saat aralığında çalışmamaktadır.", null);
            }

            var gununRandevulari = await _baglam.Randevular
                .Where(r => r.VeterinerId == veterinerId &&
                            r.RandevuTarihi.Date == baslangic.Date &&
                            r.Durum != RandevuDurumu.Reddedildi)
                .ToListAsync();

            var cakisanRandevu = gununRandevulari.FirstOrDefault(r =>
                r.RandevuTarihi < bitis &&
                baslangic < r.RandevuTarihi.AddMinutes(r.SureDakika));

            if (cakisanRandevu != null)
            {
                var doluAralik = $"{cakisanRandevu.RandevuTarihi:HH:mm} - {cakisanRandevu.RandevuTarihi.AddMinutes(cakisanRandevu.SureDakika):HH:mm}";
                return (false, $"Çakışma tespit edildi: Hekimin {doluAralik} saatleri arasında başka bir randevusu bulunmaktadır.", null);
            }

            var yeniRandevu = new Randevu
            {
                EvcilHayvanId = evcilHayvanId,
                HizmetId = hizmetId,
                VeterinerId = veterinerId,
                RandevuTarihi = randevuTarihi,
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                Durum = RandevuDurumu.Bekliyor
            };

            _baglam.Randevular.Add(yeniRandevu);
            await _baglam.SaveChangesAsync();

            var dto = new RandevuDto
            {
                Id = yeniRandevu.Id,
                EvcilHayvanAdi = hayvan.Ad,
                HizmetAdi = hizmet.Ad,
                VeterinerAdi = veteriner.AdSoyad,
                KlinikAdi = veteriner.Klinik?.Ad ?? string.Empty,
                RandevuTarihi = yeniRandevu.RandevuTarihi,
                SureDakika = yeniRandevu.SureDakika,
                Ucret = yeniRandevu.Ucret,
                Durum = yeniRandevu.Durum.ToString()
            };

            return (true, "Randevunuz başarıyla oluşturuldu. Veteriner onayı bekleniyor.", dto);
        }

        // 4. Hayvan ID'sine göre geçmiş ve yaklaşan aşı takvimi
        public async Task<(bool Basarili, string? HataMesaji, AsiTakvimiRaporDto? Rapor)> AsiTakvimiGetirByHayvanIdAsync(int hayvanId, string? sahipId = null)
        {
            var sorgu = _baglam.EvcilHayvanlar
                .Include(e => e.AsiKayitlari)
                .AsQueryable();

            if (!string.IsNullOrEmpty(sahipId))
            {
                sorgu = sorgu.Where(e => e.SahipId == sahipId);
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
            var hayvan = await _baglam.EvcilHayvanlar
                .Include(e => e.AsiKayitlari)
                .FirstOrDefaultAsync(e => e.SahipId == kullaniciId && e.Ad.ToLower().Contains(aranan));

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