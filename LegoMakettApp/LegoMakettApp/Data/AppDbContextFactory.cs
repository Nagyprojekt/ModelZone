using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace LegoMakettApp.Data;

public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContextFactory() : this(DatabasePath)
    {
    }

    public AppDbContextFactory(string databasePath)
    {
        ConnectionDatabasePath = databasePath;
    }

    public string ConnectionDatabasePath { get; }

    static AppDbContextFactory()
    {
        SQLitePCL.raw.SetProvider(new SQLitePCL.SQLite3Provider_winsqlite3());
    }

    public static string DatabasePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "LegoMakettApp",
        "legomakett.db");

    public AppDbContext CreateDbContext(string[] args)
    {
        var directory = Path.GetDirectoryName(ConnectionDatabasePath)
            ?? throw new InvalidOperationException("Az adatbázis könyvtára nem határozható meg.");
        Directory.CreateDirectory(directory);

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = ConnectionDatabasePath,
            DefaultTimeout = 30,
            Pooling = true
        }.ToString();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connectionString)
            .Options;

        return new AppDbContext(options);
    }
}
