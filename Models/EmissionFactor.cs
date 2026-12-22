namespace CarbonTracker.Models;

// How many kg of CO2e one unit of an activity produces, and who says so.
public record EmissionFactor(
    ActivityType Activity,
    EmissionScope Scope,
    string Unit,
    double KgPerUnit,
    string Source);
