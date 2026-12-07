using TenderLens.Ingestion;

namespace TenderLens.ResilienceTests;

public class IngestionResiliencePlaceholderTests
{
    [Fact]
    public void Ingestion_module_is_available_for_resilience_scenarios()
    {
        Assert.False(string.IsNullOrWhiteSpace(IngestionModule.Name));
    }
}
