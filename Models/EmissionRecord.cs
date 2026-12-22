using SQLite;

namespace CarbonTracker.Models;

// One invoice line from the accounting system, with its calculated emission.
[Table("emissions")]
public class EmissionRecord
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }                        // 0 means "never saved"
    public DateTime InvoiceDate { get; set; }

    [NotNull, MaxLength(30)]
    public string InvoiceNo { get; set; } = "";

    public ActivityType Activity { get; set; }
    public double Quantity { get; set; }

    // Filled in by EmissionCalculator and kept with the record, so an auditor
    // can repeat the calculation even if the factors change later.
    public EmissionScope Scope { get; set; }
    public string Unit { get; set; } = "";
    public double FactorUsed { get; set; }
    public string FactorSource { get; set; } = "";
    public double KgCo2e { get; set; }

    [Ignore]
    public double TonnesCo2e => KgCo2e / 1000;
}
