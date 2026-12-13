using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Stocks.Data;

namespace Stocks.Tests;

public static class Utils
{
    public static BancoContext GetDbContext()
    {
        string sourceDatabase = Path.Combine(AppContext.BaseDirectory, "Data", "BancoTeste.db");
        string isolatedDatabase = Path.Combine(
            Path.GetTempPath(),
            $"Stocks.Tests.{Guid.NewGuid():N}.db"
        );
        File.Copy(sourceDatabase, isolatedDatabase);

        var options = new DbContextOptionsBuilder<BancoContext>()
            .UseSqlite($"Data Source={isolatedDatabase};Pooling=False")
            .Options;

        return new TestBancoContext(options, isolatedDatabase);
    }

    public static IConfigurationRoot GetConfiguration()
    {
        var builder = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory()) // Define o diretório base
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true); // Adiciona o arquivo JSON

        return builder.Build(); // Constrói a configuração
    }

    private sealed class TestBancoContext(
        DbContextOptions<BancoContext> options,
        string databasePath
    ) : BancoContext(options)
    {
        private bool _disposed;

        public override void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            base.Dispose();

            if (File.Exists(databasePath))
            {
                File.Delete(databasePath);
            }
        }
    }
}
