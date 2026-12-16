using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(options =>
{
    // Model bağlama hata mesajları Türkçe
    var mesajlar = options.ModelBindingMessageProvider;
    mesajlar.SetValueMustBeANumberAccessor(alan => $"{alan} alanı için geçerli bir sayı giriniz.");
    mesajlar.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"'{deger}' değeri {alan} alanı için geçerli değil.");
    mesajlar.SetValueIsInvalidAccessor(deger => $"'{deger}' değeri geçerli değil.");
    mesajlar.SetMissingBindRequiredValueAccessor(alan => $"{alan} alanı için bir değer girilmelidir.");
    mesajlar.SetValueMustNotBeNullAccessor(alan => $"{alan} alanı zorunludur.");
    mesajlar.SetUnknownValueIsInvalidAccessor(alan => $"{alan} alanı için geçersiz bir değer girildi.");
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("DefaultConnection bağlantı dizesi bulunamadı.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));

// İş kuralları tek yerde: MVC, REST API ve MCP bu servisleri ortak kullanacak
builder.Services.AddScoped<IRandevuService, RandevuService>();
builder.Services.AddScoped<IAsiService, AsiService>();

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    // Admin şifresi ("sau") kabul edilsin diye gevşetildi.
    // Üyeler için daha sıkı kural kayıt formunda uygulanacak.
    options.Password.RequiredLength = 3;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredUniqueChars = 1;

    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedAccount = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// Çalışırken yüklenen dosyaların (hayvan fotoğrafları) sunulması için
app.UseStaticFiles();

// Sayı ve tarih biçimleri her zaman Türkçe (ondalık ayracı virgül)
var turkce = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(turkce),
    SupportedCultures = new List<CultureInfo> { turkce },
    SupportedUICultures = new List<CultureInfo> { turkce }
});

app.UseRouting();

app.UseAuthentication();   // Önce kimlik doğrulama,
app.UseAuthorization();    // sonra yetkilendirme (sıra önemli)

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// Açılışta veritabanı, roller, admin ve başlangıç verileri
using (var scope = app.Services.CreateScope())
{
    await SeedData.InitializeAsync(scope.ServiceProvider);
}

app.Run();