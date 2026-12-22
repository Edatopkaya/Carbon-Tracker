using System.Text;
using CarbonTracker.Models;

namespace CarbonTracker.Services;

// Writes a text report that an auditor can check line by line.
public class ReportWriter
{
    private readonly string _folder;

    public ReportWriter(string folder)
    {
        _folder = folder;
    }

    // Returns the full path of the new file.
    public async Task<string> SaveAsync(IReadOnlyList<EmissionRecord> records)
    {
        string path = Path.Combine(
            _folder, $"emission-report-{DateTime.Now:yyyy-MM-dd-HHmmss}.txt");

        await File.WriteAllTextAsync(path, Build(records));
        return path;
    }

    public string Build(IReadOnlyList<EmissionRecord> records)
    {
        if (records.Count == 0)
            throw new ArgumentException("A report needs at least one record.", nameof(records));

        double total = records.Sum(r => r.KgCo2e);
        var sb = new StringBuilder();

        sb.AppendLine("CARBON EMISSION REPORT");
        sb.AppendLine($"Created : {DateTime.Now:yyyy-MM-dd HH:mm}");
        sb.AppendLine($"Period  : {records.Min(r => r.InvoiceDate):yyyy-MM-dd}"
                    + $" to {records.Max(r => r.InvoiceDate):yyyy-MM-dd}");
        sb.AppendLine($"Records : {records.Count}");
        sb.AppendLine();

        sb.AppendLine("1. METHOD");
        sb.AppendLine("Emissions are grouped into scopes as in the GHG Protocol.");
        sb.AppendLine("emission (kg CO2e) = quantity x emission factor");
        sb.AppendLine("Scope 1: fuel burned by the company. Scope 2: purchased electricity.");
        sb.AppendLine("Scope 3 is not included.");
        sb.AppendLine();

        sb.AppendLine("2. TOTAL BY SCOPE");
        foreach (var g in records.GroupBy(r => r.Scope).OrderBy(g => g.Key))
        {
            double kg = g.Sum(r => r.KgCo2e);
            sb.AppendLine($"{g.Key,-12} {kg / 1000,12:F3} t CO2e  {100 * kg / total,6:F1} %");
        }
        sb.AppendLine($"{"Total",-12} {total / 1000,12:F3} t CO2e");
        sb.AppendLine();

        sb.AppendLine("3. TOTAL BY ACTIVITY");
        foreach (var g in records.GroupBy(r => r.Activity).OrderBy(g => g.Key))
            sb.AppendLine($"{g.Key,-12} {g.Sum(r => r.KgCo2e) / 1000,12:F3} t CO2e"
                        + $"  from {g.Sum(r => r.Quantity):F2} {g.First().Unit}");
        sb.AppendLine();

        // Read from the records, not from the calculator: these are the
        // factors that were really used, even if the table changes later.
        sb.AppendLine("4. EMISSION FACTORS USED");
        foreach (var g in records
                     .GroupBy(r => new { r.Activity, r.Unit, r.FactorUsed, r.FactorSource })
                     .OrderBy(g => g.Key.Activity))
            sb.AppendLine($"{g.Key.Activity,-12} {g.Key.FactorUsed,9:F5} kg CO2e per "
                        + $"{g.Key.Unit,-6} {g.Key.FactorSource}");
        sb.AppendLine();

        sb.AppendLine("5. RECORDS");
        sb.AppendLine($"{"Invoice",-16} {"Date",-10} {"Activity",-12} "
                    + $"{"Quantity",12} {"Unit",-6} {"Factor",9} {"kg CO2e",12}");
        foreach (var r in records.OrderBy(r => r.InvoiceDate))
            sb.AppendLine($"{r.InvoiceNo,-16} {r.InvoiceDate:yyyy-MM-dd} {r.Activity,-12} "
                        + $"{r.Quantity,12:F2} {r.Unit,-6} {r.FactorUsed,9:F5} {r.KgCo2e,12:F2}");

        return sb.ToString();
    }
}
