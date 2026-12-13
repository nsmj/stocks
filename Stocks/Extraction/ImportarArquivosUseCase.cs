using System.IO.Compression;
using Stocks.Extraction.Strategies;
using Stocks.Interfaces;
using Stocks.Models;

namespace Stocks.Extraction;

public class ImportarArquivosUseCase(
    IEstrategiaImportacaoFactory estrategiaFactory,
    ICalcularResultadosUseCase calcularResultadosUseCase,
    IConfiguration configuration,
    IImportDatabaseResetter databaseResetter
) : IImportarArquivosUseCase
{
    public async Task ExecutarAsync(IFormFile arquivo)
    {
        databaseResetter.Reset();
        string caminhoUpload = ObterCaminhoUpload();
        string caminhoArquivo = await UploadArquivoAsync(arquivo, caminhoUpload);
        string caminhoExtracao = Path.Combine(caminhoUpload, "ArquivosExtracao");

        await ProcessarImportacaoAsync(caminhoArquivo, caminhoExtracao);
    }

    private string ObterCaminhoUpload()
    {
        return configuration["CaminhoUpload"]
            ?? throw new ArgumentNullException(
                "CaminhoUpload",
                "Configuration value for 'CaminhoUpload' cannot be null."
            );
    }

    private async Task ProcessarImportacaoAsync(string caminhoArquivo, string caminhoExtracao)
    {
        try
        {
            ExtrairZipSeNecessario(caminhoArquivo, caminhoExtracao);
            await ExecutarEstrategiasAsync(caminhoExtracao, estrategiaFactory);
            await calcularResultadosUseCase.ExecutarAsync();
        }
        finally
        {
            ExcluirArquivosTemporarios(caminhoArquivo, caminhoExtracao);
        }
    }

    private static void ExtrairZipSeNecessario(string caminhoArquivo, string caminhoExtracao)
    {
        if (Path.GetExtension(caminhoArquivo).Equals(".zip", StringComparison.OrdinalIgnoreCase))
        {
            ZipFile.ExtractToDirectory(caminhoArquivo, caminhoExtracao);
        }
    }

    #region Métodos privados.
    /// <summary>
    /// Faz o upload do arquivo para o caminho especificado.
    /// </summary>
    /// <param name="arquivo"></param>
    /// <param name="caminhoDestino"></param>
    /// <returns></returns>
    /// <exception cref="ArgumentException"></exception>
    private async Task<string> UploadArquivoAsync(IFormFile arquivo, string caminhoDestino)
    {
        if (arquivo == null || arquivo.Length == 0)
        {
            throw new ArgumentException("Arquivo inválido.");
        }

        // FIXME: Mudar o arquivo.FileName para outra coisa.
        string caminhoArquivo = Path.Combine(caminhoDestino, arquivo.FileName);

        using var stream = new FileStream(caminhoArquivo, FileMode.Create);
        await arquivo.CopyToAsync(stream);

        return caminhoArquivo;
    }

    /// <summary>
    /// Detecta as pastas na extração e executa as estratégias apropriadas.
    /// </summary>
    private async Task ExecutarEstrategiasAsync(
        string caminhoExtracao,
        IEstrategiaImportacaoFactory factory
    )
    {
        if (!Directory.Exists(caminhoExtracao))
        {
            return;
        }

        // Obtém todas as pastas dentro de ArquivosExtracao
        List<Task> tarefasImportacao = [];

        foreach (string pastaCompleta in Directory.GetDirectories(caminhoExtracao))
        {
            AdicionarTarefaImportacao(pastaCompleta, factory, tarefasImportacao);
        }

        // Executa todas as estratégias em paralelo
        if (tarefasImportacao.Count > 0)
        {
            await Task.WhenAll(tarefasImportacao);
        }
    }

    private static void AdicionarTarefaImportacao(
        string pastaCompleta,
        IEstrategiaImportacaoFactory factory,
        List<Task> tarefasImportacao
    )
    {
        string nomePasta = Path.GetFileName(pastaCompleta);
        var estrategia = factory.CriarEstrategia(nomePasta);

        if (estrategia is not null && Directory.Exists(pastaCompleta))
        {
            tarefasImportacao.Add(estrategia.ExecutarAsync(pastaCompleta));
        }
    }

    private static void ExcluirArquivosTemporarios(string caminhoArquivo, string caminhoExtracao)
    {
        if (File.Exists(caminhoArquivo))
        {
            File.Delete(caminhoArquivo);
        }

        if (Directory.Exists(caminhoExtracao))
        {
            Directory.Delete(caminhoExtracao, true);
        }
    }

    #endregion
}
