namespace CarbonTracker.Models;

// One row of the summary on the Report page.
public record ActivityTotal(
    ActivityType Activity,
    EmissionScope Scope,
    double Tonnes,
    double Percent);
