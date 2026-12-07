using TenderLens.Ingestion;

namespace TenderLens.UnitTests;

public class IngestionModuleTests
{
    [Fact]
    public void Name_is_ingestion()
    {
        Assert.Equal("Ingestion", IngestionModule.Name);
    }
}
