using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Mcp;

[McpServerToolType]
public static class VetKlinikAraclari
{
    private const string GirisGerekli = "Bu araç için giriş yapılmış olmalıdır.";

    private static readonly JsonSerializerOptions JsonAyarlari = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,   // Türkçe karakterler bozulmasın
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private static bool GirisVar(ClaimsPrincipal? kullanici, out KullaniciBaglami baglam)
    {
        baglam = kullanici?.Identity?.IsAuthenticated == true
            ? KullaniciBaglami.Olustur(kullanici)
            : new KullaniciBaglami();
        return baglam.GirisYapmisMi;
    }

    // Başarıda veriyi JSON olarak, hatada nedenini düz metin olarak döndürür.
    // Böylece yapay zekâ asistanı çakışma gibi durumların nedenini kullanıcıya açıklayabilir.
    private static string Cevir<T>(IslemSonucu<T> sonuc) =>
        sonuc.Basarili
            ? JsonSerializer.Serialize(sonuc.Veri, JsonAyarlari)
            : $"İşlem yapılamadı ({sonuc.Tur}): {sonuc.Mesaj}";

    [McpServerTool(Name = "hayvanlarim")]
    [Description("Giriş yapmış kullanıcının kendi evcil hayvanlarını (numara, ad, tür, ırk) listeler. Randevu almadan önce hayvanın numarasını öğrenmek için kullanılır.")]
    public static async Task<string> Hayvanlarim(ApplicationDbContext db, ClaimsPrincipal? kullanici)
    {
        if (!GirisVar(kullanici, out var kb)) return GirisGerekli;

        var liste = await db.Set<EvcilHayvan>().AsNoTracking()
            .Where(h => h.SahipId == kb.Id)
            .OrderBy(h => h.Ad)
            .Select(h => new { h.Id, h.Ad, h.Tur, h.Irk })
            .ToListAsync();

        return JsonSerializer.Serialize(liste, JsonAyarlari);
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Seçilen hizmet için belirtilen günde boş olan veteriner hekimleri ve randevu başlangıç saatlerini listeler.")]
    public static async Task<string> UygunSaatler(
        IRandevuService randevular,
        [Description("Hizmet numarası (ör. 1)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde (ör. 2026-12-18)")] string tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                                    DateTimeStyles.None, out var gun))
            return "Tarih yyyy-MM-dd biçiminde olmalıdır (ör. 2026-12-18).";

        return Cevir(await randevular.UygunSaatleriGetirAsync(hizmetId, gun));
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Kullanıcının bir evcil hayvanının geçmiş ve yaklaşan aşılarını, gecikmiş olanları ve sıradaki aşıyı getirir. Yalnızca kullanıcının erişebildiği hayvanlar aranır.")]
    public static async Task<string> AsiTakvimi(
        IAsiService asilar,
        ClaimsPrincipal? kullanici,
        [Description("Evcil hayvanın adı (ör. Pamuk)")] string hayvanAdi)
    {
        if (!GirisVar(kullanici, out var kb)) return GirisGerekli;
        return Cevir(await asilar.HayvanAdiylaTakvimGetirAsync(hayvanAdi, kb));
    }

    [McpServerTool(Name = "randevularim")]
    [Description("Giriş yapmış kullanıcının randevularını (hizmet, hekim, hayvan, tarih, süre, ücret, durum) listeler.")]
    public static async Task<string> Randevularim(IRandevuService randevular, ClaimsPrincipal? kullanici)
    {
        if (!GirisVar(kullanici, out var kb)) return GirisGerekli;
        var liste = await randevular.ListeleAsync(kb);
        return JsonSerializer.Serialize(liste, JsonAyarlari);
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Seçilen evcil hayvan, hizmet ve veteriner için 'Bekliyor' durumunda randevu oluşturur. Saat uygun değilse (çakışma, müsaitlik, geçmiş tarih) nedenini açıklayan bir mesaj döner. Hayvan numarası için 'hayvanlarim', hekim numarası ve saatler için 'uygun_saatler' aracı kullanılabilir.")]
    public static async Task<string> RandevuOlustur(
        IRandevuService randevular,
        ClaimsPrincipal? kullanici,
        [Description("Evcil hayvanın numarası")] int evcilHayvanId,
        [Description("Hizmet numarası")] int hizmetId,
        [Description("Veteriner numarası")] int veterinerId,
        [Description("Tarih, yyyy-MM-dd biçiminde (ör. 2026-12-18)")] string tarih,
        [Description("Başlangıç saati, HH:mm biçiminde (ör. 10:00)")] string saat)
    {
        if (!GirisVar(kullanici, out var kb)) return GirisGerekli;

        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return "Tarih yyyy-MM-dd biçiminde olmalıdır (ör. 2026-12-18).";
        if (!TimeOnly.TryParseExact(saat, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var zaman))
            return "Saat HH:mm biçiminde olmalıdır (ör. 10:00).";

        var talep = new RandevuOlusturDto
        {
            EvcilHayvanId = evcilHayvanId,
            HizmetId = hizmetId,
            VeterinerId = veterinerId,
            Baslangic = gun.ToDateTime(zaman)
        };

        var sonuc = await randevular.OlusturAsync(talep, kb);
        return sonuc.Basarili
            ? "Randevu oluşturuldu (durum: Bekliyor).\n" + JsonSerializer.Serialize(sonuc.Veri, JsonAyarlari)
            : $"Randevu oluşturulamadı ({sonuc.Tur}): {sonuc.Mesaj}";
    }
}