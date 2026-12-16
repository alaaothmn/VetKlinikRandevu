using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Services;

public partial class AsiService : IAsiService
{
    private const string DurumYapildi = "Yapıldı";
    private const string DurumYaklasiyor = "Yaklaşıyor";
    private const string DurumGecikmis = "Gecikmiş";

    // Veteriner hayvanı bu randevu durumlarında okuyabilir
    private static readonly RandevuDurumu[] OkumaDurumlari =
        { RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi, RandevuDurumu.Tamamlandi };

    // Veteriner aşı kaydını yalnızca bu durumlarda girebilir
    private static readonly RandevuDurumu[] YazmaDurumlari =
        { RandevuDurumu.Onaylandi, RandevuDurumu.Tamamlandi };

    private readonly ApplicationDbContext _context;

    public AsiService(ApplicationDbContext context)
    {
        _context = context;
    }

    private static DateOnly Bugun => DateOnly.FromDateTime(DateTime.Now);

    private static IslemSonucu<T> Hata<T>(HataTuru tur, string mesaj) =>
        IslemSonucu<T>.Hata(tur, mesaj);

    private static bool YazabilirRolMu(KullaniciBaglami kullanici) =>
        kullanici.YoneticiMi || kullanici.VeterinerMi;

    // Kullanıcının rolüne göre erişebildiği hayvanlar (yetki kontrolü tek yerde)
    private IQueryable<EvcilHayvan> GorunurHayvanlar(KullaniciBaglami kullanici, bool yazma)
    {
        var sorgu = _context.EvcilHayvanlar.AsQueryable();

        if (!kullanici.GirisYapmisMi)
            return sorgu.Where(h => false);

        if (kullanici.YoneticiMi)
            return sorgu;

        var kullaniciId = kullanici.Id;

        if (kullanici.VeterinerMi)
        {
            var durumlar = yazma ? YazmaDurumlari : OkumaDurumlari;
            return sorgu.Where(h => h.Randevular.Any(r =>
                r.Veteriner.ApplicationUserId == kullaniciId && durumlar.Contains(r.Durum)));
        }

        // Üye yalnızca kendi hayvanlarını okur, aşı kaydı giremez
        if (yazma)
            return sorgu.Where(h => false);

        return sorgu.Where(h => h.SahipId == kullaniciId);
    }

    // ---------------------------------------------------------------
    // Takvim oluşturma: her aşı türünün son kaydına göre yaklaşan/gecikmiş
    // ---------------------------------------------------------------
    private static AsiTakvimiDto TakvimOlustur(EvcilHayvan hayvan, List<AsiKaydi> kayitlar)
    {
        var bugun = Bugun;

        var sonKayitlar = kayitlar
            .GroupBy(k => k.AsiAdi.Trim().ToLowerInvariant())
            .Select(g => g.OrderByDescending(k => k.YapildigiTarih).ThenByDescending(k => k.Id).First())
            .ToList();

        AsiKaydiDto Donustur(AsiKaydi k)
        {
            var durum = DurumYapildi;
            int? kalanGun = null;

            if (sonKayitlar.Contains(k) && k.SonrakiDozTarihi.HasValue)
            {
                kalanGun = k.SonrakiDozTarihi.Value.DayNumber - bugun.DayNumber;
                durum = kalanGun < 0 ? DurumGecikmis : DurumYaklasiyor;
            }

            return new AsiKaydiDto
            {
                Id = k.Id,
                EvcilHayvanId = hayvan.Id,
                EvcilHayvanAdi = hayvan.Ad,
                AsiAdi = k.AsiAdi,
                YapildigiTarih = k.YapildigiTarih,
                SonrakiDozTarihi = k.SonrakiDozTarihi,
                Durum = durum,
                KalanGun = kalanGun
            };
        }

        var gecmis = kayitlar
            .OrderByDescending(k => k.YapildigiTarih)
            .ThenByDescending(k => k.Id)
            .Select(Donustur)
            .ToList();

        var yaklasan = gecmis.Where(d => d.Durum == DurumYaklasiyor)
            .OrderBy(d => d.SonrakiDozTarihi).ToList();
        var gecikmis = gecmis.Where(d => d.Durum == DurumGecikmis)
            .OrderBy(d => d.SonrakiDozTarihi).ToList();

        return new AsiTakvimiDto
        {
            EvcilHayvanId = hayvan.Id,
            EvcilHayvanAdi = hayvan.Ad,
            Tur = hayvan.Tur,
            SiradakiAsi = yaklasan.FirstOrDefault(),
            Yaklasan = yaklasan,
            Gecikmis = gecikmis,
            Gecmis = gecmis
        };
    }

    private async Task<AsiKaydiDto> KayitDtoAsync(int evcilHayvanId, int asiKaydiId)
    {
        var hayvan = await _context.EvcilHayvanlar.AsNoTracking()
            .Include(h => h.AsiKayitlari)
            .FirstAsync(h => h.Id == evcilHayvanId);

        var takvim = TakvimOlustur(hayvan, hayvan.AsiKayitlari.ToList());
        return takvim.Gecmis.First(d => d.Id == asiKaydiId);
    }

    private static string? Dogrula(AsiKaydiYazDto dto, DateOnly dogumTarihi)
    {
        var ad = dto.AsiAdi?.Trim();
        if (string.IsNullOrEmpty(ad))
            return "Aşı adı zorunludur.";

        if (ad.Length > 100)
            return "Aşı adı en fazla 100 karakter olabilir.";

        if (dto.YapildigiTarih == default)
            return "Aşının yapıldığı tarih belirtilmelidir.";

        if (dto.YapildigiTarih > Bugun)
            return "Aşının yapıldığı tarih gelecekte olamaz.";

        if (dto.YapildigiTarih < dogumTarihi)
            return "Aşının yapıldığı tarih, hayvanın doğum tarihinden önce olamaz.";

        if (dto.SonrakiDozTarihi.HasValue && dto.SonrakiDozTarihi.Value <= dto.YapildigiTarih)
            return "Sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.";

        return null;
    }

    // ---------------------------------------------------------------
    // Takvim (hayvan numarasıyla)
    // ---------------------------------------------------------------
    public async Task<IslemSonucu<AsiTakvimiDto>> TakvimGetirAsync(int evcilHayvanId, KullaniciBaglami kullanici)
    {
        if (!kullanici.GirisYapmisMi)
            return Hata<AsiTakvimiDto>(HataTuru.Yasak, "Bu işlem için giriş yapmalısınız.");

        var hayvan = await GorunurHayvanlar(kullanici, yazma: false).AsNoTracking()
            .Include(h => h.AsiKayitlari)
            .FirstOrDefaultAsync(h => h.Id == evcilHayvanId);

        if (hayvan == null)
            return Hata<AsiTakvimiDto>(HataTuru.Bulunamadi, "Evcil hayvan bulunamadı.");

        return IslemSonucu<AsiTakvimiDto>.Basari(TakvimOlustur(hayvan, hayvan.AsiKayitlari.ToList()));
    }

    // ---------------------------------------------------------------
    // Takvim (hayvan adıyla, MCP için)
    // ---------------------------------------------------------------
    public async Task<IslemSonucu<AsiTakvimiDto>> HayvanAdiylaTakvimGetirAsync(
        string hayvanAdi, KullaniciBaglami kullanici)
    {
        if (!kullanici.GirisYapmisMi)
            return Hata<AsiTakvimiDto>(HataTuru.Yasak, "Bu işlem için giriş yapmalısınız.");

        var ad = hayvanAdi?.Trim();
        if (string.IsNullOrEmpty(ad))
            return Hata<AsiTakvimiDto>(HataTuru.Gecersiz, "Evcil hayvan adı belirtilmelidir.");

        // SQLite büyük/küçük harf eşleştirmesinde Türkçe karakterleri bilmez,
        // bu yüzden kullanıcının erişebildiği hayvanları çekip bellekte karşılaştırıyoruz.
        var adaylar = await GorunurHayvanlar(kullanici, yazma: false).AsNoTracking()
            .Select(h => new { h.Id, h.Ad, Sahip = h.Sahip.AdSoyad })
            .ToListAsync();

        var tr = new CultureInfo("tr-TR");
        var eslesenler = adaylar
            .Where(h => string.Compare(h.Ad.Trim(), ad, tr, CompareOptions.IgnoreCase) == 0)
            .ToList();

        if (eslesenler.Count == 0)
            return Hata<AsiTakvimiDto>(HataTuru.Bulunamadi, $"'{ad}' adında bir evcil hayvan bulunamadı.");

        if (eslesenler.Count > 1)
        {
            var liste = string.Join(", ", eslesenler.Select(h => $"No {h.Id} ({h.Sahip})"));
            return Hata<AsiTakvimiDto>(HataTuru.Gecersiz,
                $"'{ad}' adında birden fazla evcil hayvan var: {liste}. Lütfen hayvan numarasıyla sorgulayın.");
        }

        return await TakvimGetirAsync(eslesenler[0].Id, kullanici);
    }

    // ---------------------------------------------------------------
    // Ekle
    // ---------------------------------------------------------------
    public async Task<IslemSonucu<AsiKaydiDto>> EkleAsync(AsiKaydiYazDto dto, KullaniciBaglami kullanici)
    {
        if (!kullanici.GirisYapmisMi)
            return Hata<AsiKaydiDto>(HataTuru.Yasak, "Bu işlem için giriş yapmalısınız.");

        if (!YazabilirRolMu(kullanici))
            return Hata<AsiKaydiDto>(HataTuru.Yasak, "Aşı kaydını yalnızca veteriner veya yönetici ekleyebilir.");

        var hayvan = await GorunurHayvanlar(kullanici, yazma: true).AsNoTracking()
            .Where(h => h.Id == dto.EvcilHayvanId)
            .Select(h => new { h.Id, h.DogumTarihi })
            .FirstOrDefaultAsync();

        // Hayvanın var olup olmadığını sızdırmamak için tek bir mesaj kullanılır
        if (hayvan == null)
            return Hata<AsiKaydiDto>(HataTuru.Bulunamadi,
                "Evcil hayvan bulunamadı veya bu hayvana aşı kaydı girme yetkiniz yok.");

        var hata = Dogrula(dto, hayvan.DogumTarihi);
        if (hata != null)
            return Hata<AsiKaydiDto>(HataTuru.Gecersiz, hata);

        var kayit = new AsiKaydi
        {
            EvcilHayvanId = hayvan.Id,
            AsiAdi = dto.AsiAdi.Trim(),
            YapildigiTarih = dto.YapildigiTarih,
            SonrakiDozTarihi = dto.SonrakiDozTarihi
        };

        _context.AsiKayitlari.Add(kayit);
        await _context.SaveChangesAsync();

        return IslemSonucu<AsiKaydiDto>.Basari(
            await KayitDtoAsync(hayvan.Id, kayit.Id), "Aşı kaydı eklendi.");
    }

    // ---------------------------------------------------------------
    // Güncelle
    // ---------------------------------------------------------------
    public async Task<IslemSonucu<AsiKaydiDto>> GuncelleAsync(
        int asiKaydiId, AsiKaydiYazDto dto, KullaniciBaglami kullanici)
    {
        if (!kullanici.GirisYapmisMi)
            return Hata<AsiKaydiDto>(HataTuru.Yasak, "Bu işlem için giriş yapmalısınız.");

        if (!YazabilirRolMu(kullanici))
            return Hata<AsiKaydiDto>(HataTuru.Yasak, "Aşı kaydını yalnızca veteriner veya yönetici güncelleyebilir.");

        var kayit = await _context.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == asiKaydiId);

        if (kayit == null || !await GorunurHayvanlar(kullanici, yazma: true)
                .AnyAsync(h => h.Id == kayit.EvcilHayvanId))
            return Hata<AsiKaydiDto>(HataTuru.Bulunamadi, "Aşı kaydı bulunamadı.");

        var hata = Dogrula(dto, kayit.EvcilHayvan.DogumTarihi);
        if (hata != null)
            return Hata<AsiKaydiDto>(HataTuru.Gecersiz, hata);

        kayit.AsiAdi = dto.AsiAdi.Trim();
        kayit.YapildigiTarih = dto.YapildigiTarih;
        kayit.SonrakiDozTarihi = dto.SonrakiDozTarihi;
        await _context.SaveChangesAsync();

        return IslemSonucu<AsiKaydiDto>.Basari(
            await KayitDtoAsync(kayit.EvcilHayvanId, kayit.Id), "Aşı kaydı güncellendi.");
    }

    // ---------------------------------------------------------------
    // Sil
    // ---------------------------------------------------------------
    public async Task<IslemSonucu<bool>> SilAsync(int asiKaydiId, KullaniciBaglami kullanici)
    {
        if (!kullanici.GirisYapmisMi)
            return Hata<bool>(HataTuru.Yasak, "Bu işlem için giriş yapmalısınız.");

        if (!YazabilirRolMu(kullanici))
            return Hata<bool>(HataTuru.Yasak, "Aşı kaydını yalnızca veteriner veya yönetici silebilir.");

        var kayit = await _context.AsiKayitlari.FirstOrDefaultAsync(a => a.Id == asiKaydiId);

        if (kayit == null || !await GorunurHayvanlar(kullanici, yazma: true)
                .AnyAsync(h => h.Id == kayit.EvcilHayvanId))
            return Hata<bool>(HataTuru.Bulunamadi, "Aşı kaydı bulunamadı.");

        _context.AsiKayitlari.Remove(kayit);
        await _context.SaveChangesAsync();

        return IslemSonucu<bool>.Basari(true, "Aşı kaydı silindi.");
    }
}
