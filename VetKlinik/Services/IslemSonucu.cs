namespace VetKlinik.Services;

public enum HataTuru
{
    Yok = 0,
    Gecersiz,     // 400: istek hatalı veya iş kuralına aykırı
    Yasak,        // 403: bu işlem için yetki yok
    Bulunamadi,   // 404: kayıt yok (veya kullanıcıya ait değil)
    Cakisma       // 409: saat çakışması veya durum çakışması
}

public class IslemSonucu<T>
{
    public bool Basarili { get; private init; }
    public string Mesaj { get; private init; } = string.Empty;
    public HataTuru Tur { get; private init; }
    public T? Veri { get; private init; }

    public static IslemSonucu<T> Basari(T veri, string mesaj = "") =>
        new() { Basarili = true, Veri = veri, Mesaj = mesaj, Tur = HataTuru.Yok };

    public static IslemSonucu<T> Hata(HataTuru tur, string mesaj) =>
        new() { Basarili = false, Tur = tur, Mesaj = mesaj };
}