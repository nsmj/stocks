using Microsoft.EntityFrameworkCore;
using Stocks.Extraction.Strategies;

namespace Stocks.Tests;

public class JsonStrategyTest
{
    [Fact]
    public async Task ExecutarAsyncPersisteOperacaoEAssociacoes()
    {
        string source = Path.Combine(AppContext.BaseDirectory, "files_test", "Json", "20200403.json");
        string directory = Directory.CreateTempSubdirectory("StocksJsonStrategyTest").FullName;

        try
        {
            File.Copy(source, Path.Combine(directory, "operacao.json"));
            using var db = Utils.GetDbContext();
            int countBefore = await db.Operacoes.CountAsync(TestContext.Current.CancellationToken);
            await new JsonStrategy(db).ExecutarAsync(directory);

            db.ChangeTracker.Clear();
            int countAfter = await db.Operacoes.CountAsync(TestContext.Current.CancellationToken);
            var operation = await db.Operacoes
                .Include(item => item.Ativo)
                .Include(item => item.TipoOperacao)
                .OrderByDescending(item => item.Id)
                .FirstAsync(TestContext.Current.CancellationToken);

            Assert.Equal(countBefore + 1, countAfter);
            Assert.Equal("JHSF3", operation.Ativo.Codigo);
            Assert.Equal("Swing Trade", operation.TipoOperacao.Nome);
            Assert.Equal(8.91m, operation.ValorTotal);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }
}
