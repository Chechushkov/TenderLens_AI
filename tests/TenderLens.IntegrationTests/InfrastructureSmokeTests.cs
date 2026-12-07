using TenderLens.Infrastructure;

namespace TenderLens.IntegrationTests;

public class InfrastructureSmokeTests
{
    [Fact]
    public void Infrastructure_assembly_loads()
    {
        Assert.Equal("TenderLens.Infrastructure", typeof(InfrastructureMarker).Assembly.GetName().Name);
    }
}
