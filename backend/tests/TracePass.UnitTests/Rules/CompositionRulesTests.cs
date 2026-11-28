using TracePass.Domain.Entities;
using TracePass.Domain.Exceptions;
using TracePass.Domain.Rules;

namespace TracePass.UnitTests.Rules;

public class CompositionRulesTests
{
    [Fact]
    public void ValidateComposition_Succeeds_WhenFibresSumTo100AndTrimsPresent()
    {
        var items = new[]
        {
            (MaterialCategory.Fibre, 60m),
            (MaterialCategory.Fibre, 40m),
            (MaterialCategory.Dye, 5m),
            (MaterialCategory.Trim, 10m)
        };

        CompositionRules.ValidateComposition(items);
    }

    [Fact]
    public void ValidateComposition_Throws_WhenFibresDoNotSumTo100()
    {
        var items = new[]
        {
            (MaterialCategory.Fibre, 70m),
            (MaterialCategory.Fibre, 20m)
        };

        var ex = Assert.Throws<DomainRuleException>(() =>
            CompositionRules.ValidateComposition(items));

        Assert.Equal("FIBRE_COMPOSITION_NOT_100", ex.Code);
    }

    [Fact]
    public void ValidateComposition_Throws_WhenNoFibresProvided()
    {
        var items = new[]
        {
            (MaterialCategory.Trim, 100m)
        };

        var ex = Assert.Throws<DomainRuleException>(() =>
            CompositionRules.ValidateComposition(items));

        Assert.Equal("FIBRE_COMPOSITION_REQUIRED", ex.Code);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(105)]
    public void ValidateComposition_Throws_WhenPercentageOutOfRange(decimal invalidPercentage)
    {
        var items = new[]
        {
            (MaterialCategory.Fibre, invalidPercentage)
        };

        var ex = Assert.Throws<DomainRuleException>(() =>
            CompositionRules.ValidateComposition(items));

        Assert.Equal("INVALID_COMPOSITION_PERCENTAGE", ex.Code);
    }
}
