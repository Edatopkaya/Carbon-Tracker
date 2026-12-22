namespace CarbonTracker.Models;

// The GHG Protocol sorts emissions into scopes.
// Scope 3 (suppliers, travel...) is left out of this project on purpose.
public enum EmissionScope
{
    Scope1,   // fuel the company burns itself
    Scope2    // electricity the company buys
}
