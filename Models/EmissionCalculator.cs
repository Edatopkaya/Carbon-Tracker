namespace CarbonTracker.Models;

// emission = quantity x emission factor
// There is no "using Microsoft.Maui" here: this class knows nothing about screens.
public class EmissionCalculator
{
    private readonly List<EmissionFactor> _factors =
    [
        new(ActivityType.NaturalGas,  EmissionScope.Scope1, "m3",    2.02633, "UK Government (DESNZ) 2026"),
        new(ActivityType.Diesel,      EmissionScope.Scope1, "litre", 2.58354, "UK Government (DESNZ) 2026"),
        new(ActivityType.Petrol,      EmissionScope.Scope1, "litre", 2.07500, "UK Government (DESNZ) 2026"),
        new(ActivityType.Electricity, EmissionScope.Scope2, "kWh",   0.478,   "Türkiye Energy Ministry 2022, distribution line")
    ];

    public IReadOnlyList<EmissionFactor> Factors => _factors;

    public EmissionFactor GetFactor(ActivityType activity) =>
        _factors.First(f => f.Activity == activity);

    public void Calculate(EmissionRecord record)
    {
        // "is not > 0" also catches NaN
        if (record.Quantity is not > 0)
            throw new ArgumentOutOfRangeException(
                nameof(record), "Quantity must be greater than zero.");

        EmissionFactor factor = GetFactor(record.Activity);

        record.Scope = factor.Scope;
        record.Unit = factor.Unit;
        record.FactorUsed = factor.KgPerUnit;
        record.FactorSource = factor.Source;
        record.KgCo2e = record.Quantity * factor.KgPerUnit;
    }
}
