using Stocks.Extraction;

namespace Stocks.Tests.DadosTeste;

public class ClearDadosTeste
{
    private static Corretora Corretora => new Clear();

    public static TheoryData<Corretora, string, string> DadosExtrairDataNotaCorretagem =>
        [new(Corretora, "files_test/NotasCorretagem/Clear/20201202.pdf", "02/12/2020")];

    public static TheoryData<
        Corretora,
        string,
        int,
        int,
        decimal,
        decimal,
        decimal,
        int
    > DadosExtrairDadosNotaCorretagem =>
        new()
        {
            {
                Corretora,
                "files_test/NotasCorretagem/Clear/20201202.pdf",
                1,
                14,
                14.53m,
                203.42m,
                0.06m,
                0
            }, // Operações comuns.
            {
                Corretora,
                "files_test/NotasCorretagem/Clear/20210715.pdf",
                1,
                100,
                31.68m,
                3168,
                0.73m,
                0
            }, // Day trade.
            {
                Corretora,
                "files_test/NotasCorretagem/Clear/20261215.pdf",
                1,
                26,
                19.30m,
                501.80m,
                0.14m,
                0
            }, // Cotação unitária normal.
            {
                Corretora,
                "files_test/NotasCorretagem/Clear/20261215.pdf",
                0,
                500,
                0.1625m,
                81.25m,
                0.02m,
                1
            }, // Cotação por lote de 100 (exato).
            {
                Corretora,
                "files_test/NotasCorretagem/Clear/20261215.pdf",
                0,
                50,
                0.1665m,
                8.32m,
                0m,
                2
            }, // Cotação por lote de 100 (com arredondamento).
            {
                Corretora,
                "files_test/NotasCorretagem/Clear/20261215.pdf",
                0,
                45,
                0.1665m,
                7.49m,
                0m,
                3
            }, // Cotação por lote de 100 (com arredondamento).
        };

    public static TheoryData<
        Corretora,
        string,
        decimal,
        string,
        string
    > DadosExtrairIrrfNotaCorretagem =>
        [
            new(
                Corretora,
                "files_test/NotasCorretagem/Clear/20210706.pdf",
                0.23m,
                "06/07/2021",
                "Swing Trade"
            ), // Swing trade.
            new(
                Corretora,
                "files_test/NotasCorretagem/Clear/20210728.pdf",
                1.26m,
                "28/07/2021",
                "Day Trade"
            ), // Day Trade.
            new(
                Corretora,
                "files_test/NotasCorretagem/Clear/20210201.pdf",
                0.07m,
                "01/02/2021",
                "FII"
            ), // FII.
        ];
}
