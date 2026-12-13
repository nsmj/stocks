using System.IO.Compression;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Moq;
using Stocks.Extraction;
using Stocks.Interfaces;

namespace Stocks.Tests;

public class ImportarArquivosUseCaseTest
{
    [Fact]
    public async Task ExecutarZipProcessaPastasConhecidasIgnoraDesconhecidasECleanUp()
    {
        string uploadPath = Directory.CreateTempSubdirectory("StocksImportTest").FullName;
        var strategy = new Mock<IEstrategiaImportacao>();
        var factory = CreateFactory(strategy.Object);
        var calculator = new Mock<ICalcularResultadosUseCase>();
        var resetter = new Mock<IImportDatabaseResetter>();
        strategy.Setup(item => item.ExecutarAsync(It.IsAny<string>())).Returns(Task.CompletedTask);
        calculator.Setup(item => item.ExecutarAsync()).Returns(Task.CompletedTask);
        var useCase = CreateUseCase(uploadPath, factory.Object, calculator.Object, resetter.Object);

        try
        {
            using var content = new MemoryStream(CreateZipArchive());
            var file = new FormFile(content, 0, content.Length, "arquivo", "dados.zip");
            await useCase.ExecutarAsync(file);

            factory.Verify(item => item.CriarEstrategia("Json"), Times.Once);
            factory.Verify(item => item.CriarEstrategia("Outros"), Times.Once);
            strategy.Verify(
                item => item.ExecutarAsync(Path.Combine(uploadPath, "ArquivosExtracao", "Json")),
                Times.Once
            );
            calculator.Verify(item => item.ExecutarAsync(), Times.Once);
            resetter.Verify(item => item.Reset(), Times.Once);
            Assert.Empty(Directory.GetFileSystemEntries(uploadPath));
        }
        finally
        {
            Directory.Delete(uploadPath, true);
        }
    }

    [Fact]
    public async Task ExecutarZipLimpaArquivosEPropagaFalhaDaEstrategia()
    {
        string uploadPath = Directory.CreateTempSubdirectory("StocksImportTest").FullName;
        var strategy = new Mock<IEstrategiaImportacao>();
        var factory = CreateFactory(strategy.Object);
        var calculator = new Mock<ICalcularResultadosUseCase>();
        var exception = new InvalidOperationException("Falha de teste.");
        strategy
            .Setup(item => item.ExecutarAsync(It.IsAny<string>()))
            .Returns(Task.FromException(exception));
        calculator.Setup(item => item.ExecutarAsync()).Returns(Task.CompletedTask);
        var useCase = CreateUseCase(
            uploadPath,
            factory.Object,
            calculator.Object,
            Mock.Of<IImportDatabaseResetter>()
        );

        try
        {
            using var content = new MemoryStream(CreateZipArchive());
            var file = new FormFile(content, 0, content.Length, "arquivo", "dados.zip");
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                useCase.ExecutarAsync(file)
            );

            Assert.Same(exception, error);
            calculator.Verify(item => item.ExecutarAsync(), Times.Never);
            Assert.Empty(Directory.GetFileSystemEntries(uploadPath));
        }
        finally
        {
            Directory.Delete(uploadPath, true);
        }
    }

    private static ImportarArquivosUseCase CreateUseCase(
        string uploadPath,
        IEstrategiaImportacaoFactory factory,
        ICalcularResultadosUseCase calculator,
        IImportDatabaseResetter resetter
    )
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["CaminhoUpload"] = uploadPath })
            .Build();

        return new ImportarArquivosUseCase(factory, calculator, configuration, resetter);
    }

    private static Mock<IEstrategiaImportacaoFactory> CreateFactory(
        IEstrategiaImportacao strategy
    )
    {
        var factory = new Mock<IEstrategiaImportacaoFactory>();
        factory.Setup(item => item.CriarEstrategia("Json")).Returns(strategy);
        factory.Setup(item => item.CriarEstrategia("Outros")).Returns((IEstrategiaImportacao?)null);
        return factory;
    }

    private static byte[] CreateZipArchive()
    {
        using var content = new MemoryStream();
        using (var archive = new ZipArchive(content, ZipArchiveMode.Create, true))
        {
            archive.CreateEntry("Json/operacao.json");
            archive.CreateEntry("Outros/ignorado.txt");
        }

        return content.ToArray();
    }
}
