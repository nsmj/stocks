using Microsoft.Extensions.Configuration;
using Stocks.Data;
using Stocks.Extraction;
using Stocks.Interfaces;
using Stocks.Tests.DadosTeste;

namespace Stocks.Tests;

public class NotaCorretagemTest : IDisposable
{
    protected IConfigurationRoot Configuration { get; }
    protected BancoContext Db { get; }
    protected IPdfExtractor PdfExtractor { get; }
    protected NotaNegociacao? NotaCorretagem { get; set; }

    public NotaCorretagemTest()
    {
        Configuration = Utils.GetConfiguration();
        Db = Utils.GetDbContext();
        PdfExtractor = new PdfExtractor();
    }

    public void Dispose() => Db.Dispose();

    [Theory]
    [MemberData(
        nameof(ClearDadosTeste.DadosExtrairDataNotaCorretagem),
        MemberType = typeof(ClearDadosTeste)
    )]
    [MemberData(
        nameof(NuinvestDadosTeste.DadosExtrairDataNotaCorretagem),
        MemberType = typeof(NuinvestDadosTeste)
    )]
    public async Task ExtrairDataNotaCorretagem(Corretora corretora, string filePath, string data)
    {
        NotaCorretagem = new(corretora, Configuration, Db, PdfExtractor);

        await NotaCorretagem.ExtraiDadosDoArquivoAsync(filePath);

        Assert.Equal(data, NotaCorretagem.Data.ToString("dd/MM/yyyy"));
    }

    [Theory]
    [MemberData(
        nameof(ClearDadosTeste.DadosExtrairDadosNotaCorretagem),
        MemberType = typeof(ClearDadosTeste)
    )]
    [MemberData(
        nameof(NuinvestDadosTeste.DadosExtrairDadosNotaCorretagem),
        MemberType = typeof(NuinvestDadosTeste)
    )]
    public async Task ExtrairDadosNotaCorretagem(
        Corretora corretora,
        string filePath,
        int compra,
        int quantidade,
        decimal precoAtivo,
        decimal valorTotal,
        decimal taxas,
        int indiceOperacao
    )
    {
        NotaCorretagem = new(corretora, Configuration, Db, PdfExtractor);

        await NotaCorretagem.ExtraiDadosDoArquivoAsync(filePath);

        var operacao = NotaCorretagem.Operacoes[indiceOperacao];

        // TODO: Verificar se dá de converter o campo Compra pra BOOL.
        Assert.Equal(compra, operacao.Compra);
        Assert.Equal(quantidade, operacao.Quantidade);
        Assert.Equal(precoAtivo, operacao.PrecoAtivo);
        Assert.Equal(valorTotal, operacao.ValorTotal);

        decimal totalOperacoes = NotaCorretagem.Operacoes.Sum(o =>
            o.ValorTotal.GetValueOrDefault()
        );
        decimal percentualOperacao = operacao.ValorTotal.GetValueOrDefault() / totalOperacoes;
        decimal taxaSemArredondamento = NotaCorretagem.TotalTaxas * percentualOperacao;

        Assert.Equal(taxaSemArredondamento, operacao.Taxas.GetValueOrDefault());
        Assert.Equal(taxas, decimal.Round(operacao.Taxas.GetValueOrDefault(), 2));
    }

    [Theory]
    [MemberData(
        nameof(ClearDadosTeste.DadosExtrairIrrfNotaCorretagem),
        MemberType = typeof(ClearDadosTeste)
    )]
    public async Task ExtrairIrrfNotaCorretagem(
        Corretora corretora,
        string filePath,
        decimal valor,
        string data,
        string tipoOperacao
    )
    {
        NotaCorretagem = new NotaNegociacao(corretora, Configuration, Db, PdfExtractor);

        await NotaCorretagem.ExtraiDadosDoArquivoAsync(filePath);

        var irrf = NotaCorretagem.Irrfs.First();

        Assert.Equal(valor, irrf.Valor);
        Assert.Equal(data, irrf.Data.ToString("dd/MM/yyyy"));
        Assert.Equal(tipoOperacao, irrf.TipoOperacao.Nome);
    }
}
