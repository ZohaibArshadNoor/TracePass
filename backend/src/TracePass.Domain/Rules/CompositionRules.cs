using TracePass.Domain.Entities;
using TracePass.Domain.Exceptions;

namespace TracePass.Domain.Rules;

/// <summary>
/// Validates product material composition percentages against DPP fibre rules.
/// </summary>
public static class CompositionRules
{
    public const decimal RequiredFibreTotalPercent = 100m;

    public static void ValidateComposition(
        IEnumerable<(MaterialCategory Category, decimal Percentage)> items)
    {
        var list = items.ToList();

        foreach (var item in list)
        {
            if (item.Percentage <= 0m || item.Percentage > 100m)
            {
                throw new DomainRuleException(
                    "INVALID_COMPOSITION_PERCENTAGE",
                    "Each material percentage must be greater than 0 and at most 100.");
            }
        }

        var fibres = list.Where(x => x.Category == MaterialCategory.Fibre).ToList();
        if (fibres.Count == 0)
        {
            throw new DomainRuleException(
                "FIBRE_COMPOSITION_REQUIRED",
                "At least one Fibre material is required in the product composition.");
        }

        var fibreTotal = fibres.Sum(x => x.Percentage);
        if (fibreTotal != RequiredFibreTotalPercent)
        {
            throw new DomainRuleException(
                "FIBRE_COMPOSITION_NOT_100",
                $"Fibre composition percentages must add up to {RequiredFibreTotalPercent}%, but got {fibreTotal}%.");
        }
    }
}
