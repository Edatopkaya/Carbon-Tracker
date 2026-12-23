namespace CarbonTracker.Models;

public record ActivityTotal(
    ActivityType Activity,
    EmissionScope Scope,
    double Tonnes,
    double Percent);
