
using BistAnalytics.Data;
using BistAnalytics.DTOs;
using Microsoft.Data.SqlClient;

namespace BistAnalytics.Repositories;

public sealed class StockRepository
{
    private readonly Database _database;

    public StockRepository(Database database)
    {
        _database = database;
    }

    public async Task<List<StockDto>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var stocks = new List<StockDto>();

        const string sql = """
            SELECT
                h.HisseId,
                h.Sembol,
                h.SirketAdi,
                s.SektorAdi,
                a.SonFiyat,
                a.OncekiKapanis,
                CAST(
                    (a.SonFiyat - a.OncekiKapanis)
                    * 100.0 / NULLIF(a.OncekiKapanis, 0)
                    AS DECIMAL(18, 2)
                ) AS DegisimYuzdesi,
                a.GuncellemeZamani
            FROM dbo.Hisse h
            INNER JOIN dbo.Sektor s
                ON h.SektorId = s.SektorId
            LEFT JOIN dbo.AnlikFiyat a
                ON h.HisseId = a.HisseId
            ORDER BY h.Sembol;
            """;

        await using var connection =
            _database.CreateConnection();

        await connection.OpenAsync(cancellationToken);

        await using var command =
            new SqlCommand(sql, connection);

        await using var reader =
            await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            stocks.Add(new StockDto
            {
                HisseId = reader.GetInt32(0),
                Sembol = reader.GetString(1),
                SirketAdi = reader.GetString(2),
                SektorAdi = reader.GetString(3),

                SonFiyat = reader.IsDBNull(4)
                    ? null : reader.GetDecimal(4),

                OncekiKapanis = reader.IsDBNull(5)
                    ? null : reader.GetDecimal(5),

                DegisimYuzdesi = reader.IsDBNull(6)
                    ? null : reader.GetDecimal(6),

                GuncellemeZamani = reader.IsDBNull(7)
                    ? null : reader.GetDateTime(7)
            });
        }

        return stocks;
    }
}
