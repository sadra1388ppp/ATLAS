using ATLAS.Domain;
using Xunit;

namespace ATLAS.UnitTests;

public sealed class DomainAssemblyTests
{
    [Fact]
    public void Domain_assembly_has_the_expected_name()
    {
        Assert.Equal(
            "ATLAS.Domain",
            typeof(DomainAssemblyMarker).Assembly.GetName().Name);
    }
}
