
using Microsoft.Data.SqlClient;

namespace BistAnalytics.Data;

public sealed class Database
{
    private readonly string _connectionString;

    public Database(IConfiguration configuration)
    {
        _connectionString =
            configuration.GetConnectionString("BistDB")
            ?? throw new InvalidOperationException(
                "BistDB baglanti ayari bulunamadi.");
    }

    public SqlConnection CreateConnection()
    {
        return new SqlConnection(_connectionString);
    }
}
