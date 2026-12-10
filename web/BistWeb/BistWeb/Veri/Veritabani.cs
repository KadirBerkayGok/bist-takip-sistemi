using Microsoft.Data.SqlClient;

namespace BistWeb.Veri
{
    // tum sayfalarin kullandigi kucuk yardimci sinif.
    // entity framework YOK: sql'ler controller'larda elle yaziliyor,
    // burada sadece baglanti acma / SqlCommand calistirma tekrarini topladim.
    public class Veritabani
    {
        private readonly string _baglantiCumlesi;

        public Veritabani(IConfiguration config)
        {
            _baglantiCumlesi = config.GetConnectionString("Bist")
                ?? throw new InvalidOperationException("appsettings.json icinde 'Bist' baglanti cumlesi yok.");
        }

        public SqlConnection BaglantiAc()
        {
            var baglanti = new SqlConnection(_baglantiCumlesi);
            baglanti.Open();
            return baglanti;
        }

        // parametre olusturmayi kisaltiyorum; null gelirse DBNull gonderiyorum
        public static SqlParameter P(string ad, object? deger) => new(ad, deger ?? DBNull.Value);

        // SELECT -> liste
        public List<T> Listele<T>(string sql, Func<SqlDataReader, T> donustur, params SqlParameter[] parametreler)
        {
            using var baglanti = BaglantiAc();
            using var komut = new SqlCommand(sql, baglanti);
            komut.Parameters.AddRange(parametreler);
            using var okuyucu = komut.ExecuteReader();
            var liste = new List<T>();
            while (okuyucu.Read())
                liste.Add(donustur(okuyucu));
            return liste;
        }

        // SELECT -> tek kayit (yoksa default)
        public T? Getir<T>(string sql, Func<SqlDataReader, T> donustur, params SqlParameter[] parametreler)
            => Listele(sql, donustur, parametreler).FirstOrDefault();

        // INSERT / UPDATE / DELETE -> etkilenen satir sayisi
        public int Calistir(string sql, params SqlParameter[] parametreler)
        {
            using var baglanti = BaglantiAc();
            using var komut = new SqlCommand(sql, baglanti);
            komut.Parameters.AddRange(parametreler);
            return komut.ExecuteNonQuery();
        }

        // tek deger donduren sorgular (COUNT, SCOPE_IDENTITY ...)
        public object? Deger(string sql, params SqlParameter[] parametreler)
        {
            using var baglanti = BaglantiAc();
            using var komut = new SqlCommand(sql, baglanti);
            komut.Parameters.AddRange(parametreler);
            var sonuc = komut.ExecuteScalar();
            return sonuc == DBNull.Value ? null : sonuc;
        }

        // sql server hata numaralarini kullaniciya anlasilir mesaja ceviriyorum
        public static string HataMesaji(SqlException ex) => ex.Number switch
        {
            547 => "Bu işlem bir kısıta takıldı (bağlı kayıt var ya da değer geçersiz). " + ex.Message,
            2601 or 2627 => "Bu değer zaten kayıtlı, aynısı tekrar eklenemez.",
            _ => "Veritabanı hatası: " + ex.Message,
        };
    }

    // SqlDataReader'dan NULL olabilen alanlari okurken tekrar eden kodu kisaltiyorum
    public static class OkuyucuUzanti
    {
        public static decimal? DecimalYaDaNull(this SqlDataReader r, string alan)
            => r[alan] is DBNull ? null : Convert.ToDecimal(r[alan]);

        public static DateTime? TarihYaDaNull(this SqlDataReader r, string alan)
            => r[alan] is DBNull ? null : Convert.ToDateTime(r[alan]);

        public static string? MetinYaDaNull(this SqlDataReader r, string alan)
            => r[alan] is DBNull ? null : Convert.ToString(r[alan]);
    }
}
