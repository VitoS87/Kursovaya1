using Microsoft.Data.Sqlite;

namespace FurnitureSales.Data;

public class AppDbContext
{
    private readonly string _connectionString;

    public AppDbContext(string dbPath = "furniture.db")
    {
        _connectionString = new SqliteConnectionStringBuilder { DataSource = dbPath }.ToString();
    }

    public SqliteConnection Open()
    {
        var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var pragma = conn.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON;";
        pragma.ExecuteNonQuery();
        return conn;
    }
}