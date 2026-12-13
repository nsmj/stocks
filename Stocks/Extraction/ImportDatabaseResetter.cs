using Stocks.Interfaces;
using Stocks.Models;

namespace Stocks.Extraction;

public class ImportDatabaseResetter : IImportDatabaseResetter
{
    public void Reset() => DbConnection.Reset();
}
