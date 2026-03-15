using Microsoft.Data.Sqlite;
using PindahLatencyTest.Models;

namespace PindahLatencyTest.Services;

public class DatabaseService
{
    private readonly string _connectionString;

    public DatabaseService(string dbPath = "benchmarks.db")
    {
        _connectionString = $"Data Source={dbPath}";
        InitializeDatabase();
    }

    private void InitializeDatabase()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = 
        @"
            CREATE TABLE IF NOT EXISTS Sessions (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
            );
            CREATE TABLE IF NOT EXISTS SessionUrls (
                SessionId INTEGER,
                Url TEXT NOT NULL,
                FOREIGN KEY(SessionId) REFERENCES Sessions(Id) ON DELETE CASCADE
            );
        ";
        command.ExecuteNonQuery();
    }

    public void SaveSession(string name, List<string> urls)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var transaction = connection.BeginTransaction();
        try
        {
            var insertSession = connection.CreateCommand();
            insertSession.CommandText = "INSERT INTO Sessions (Name) VALUES (@name); SELECT last_insert_rowid();";
            insertSession.Parameters.AddWithValue("@name", name);
            var sessionId = (long)insertSession.ExecuteScalar()!;

            foreach (var url in urls)
            {
                var insertUrl = connection.CreateCommand();
                insertUrl.CommandText = "INSERT INTO SessionUrls (SessionId, Url) VALUES (@sessionId, @url)";
                insertUrl.Parameters.AddWithValue("@sessionId", sessionId);
                insertUrl.Parameters.AddWithValue("@url", url);
                insertUrl.ExecuteNonQuery();
            }

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public List<BenchmarkSession> GetSessions()
    {
        var sessions = new List<BenchmarkSession>();
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Name, CreatedAt FROM Sessions ORDER BY CreatedAt DESC";
        
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            sessions.Add(new BenchmarkSession
            {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1),
                CreatedAt = reader.GetDateTime(2),
                Urls = GetUrlsForSession(reader.GetInt32(0))
            });
        }
        return sessions;
    }

    private List<string> GetUrlsForSession(int sessionId)
    {
        var urls = new List<string>();
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = "SELECT Url FROM SessionUrls WHERE SessionId = @sessionId";
        command.Parameters.AddWithValue("@sessionId", sessionId);

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            urls.Add(reader.GetString(0));
        }
        return urls;
    }
}
