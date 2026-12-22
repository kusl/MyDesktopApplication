using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace MyDesktopApplication.Infrastructure.Data;

public static class AppDbInitializer
{
    public static void Initialize(AppDbContext context)
    {
        context.Database.EnsureCreated();
        if (context.Database.GetDbConnection() is not SqliteConnection connection)
            return;

        context.Database.OpenConnection();
        try
        {
            SchemaUpgrader.Upgrade(connection);
        }
        finally
        {
            context.Database.CloseConnection();
        }
    }
}
