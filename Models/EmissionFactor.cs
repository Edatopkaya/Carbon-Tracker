namespace CarbonTracker.Models;

public record EmissionFactor(
    ActivityType Activity,
    EmissionScope Scope,
    string Unit,
    double KgPerUnit,
    string Source);
