using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MyDesktopApplication.Infrastructure.Data;

namespace MyDesktopApplication.Integration.Tests;

internal sealed class TestDatabase : IDbContextFactory<AppDbContext>, IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("countryquiz-tests-");
    private readonly DbContextOptions<AppDbContext> _options;

    public TestDatabase(bool initialize = true)
    {
        FilePath = Path.Combine(_directory.FullName, "countryquiz.db");
        ConnectionString = new SqliteConnectionStringBuilder { DataSource = FilePath, Pooling = false }.ToString();
        _options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(ConnectionString).Options;
        if (initialize)
            Initialize();
    }

    public string FilePath { get; }

    public string ConnectionString { get; }

    public AppDbContext CreateDbContext() => new(_options);

    public void Initialize()
    {
        using var context = CreateDbContext();
        AppDbInitializer.Initialize(context);
    }

    public void Execute(string sql)
    {
        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    public List<string> ReadColumn(string sql)
    {
        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        using var reader = command.ExecuteReader();

        List<string> values = [];
        while (reader.Read())
            values.Add(reader.GetString(0));
        return values;
    }

    public void Dispose() => _directory.Delete(recursive: true);
}
