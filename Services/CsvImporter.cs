using System.Globalization;
using CarbonTracker.Models;

namespace CarbonTracker.Services;

public record ImportResult(List<EmissionRecord> Records, List<string> Problems);

// Turns the lines of an accounting CSV file into emission records.
// Expected columns: invoice_no,date,activity,quantity
// A bad line is reported with its number and skipped. It never stops the import.
public class CsvImporter
{
    private readonly EmissionCalculator _calculator;

    public CsvImporter(EmissionCalculator calculator)
    {
        _calculator = calculator;
    }

    public ImportResult Parse(string[] lines, IReadOnlyList<EmissionRecord> existing)
    {
        var records = new List<EmissionRecord>();
        var problems = new List<string>();

        for (int i = 1; i < lines.Length; i++)    // line 0 is the header
        {
            string line = lines[i].Trim();
            if (line.Length == 0) continue;

            int number = i + 1;
            string[] f = line.Split(',');
            if (f.Length != 4)
            {
                problems.Add($"line {number}: expected 4 fields, found {f.Length}");
                continue;
            }

            string invoiceNo = f[0].Trim();
            string activity = f[2].Trim();

            if (invoiceNo.Length == 0)
            {
                problems.Add($"line {number}: invoice number is missing");
                continue;
            }

            // One fixed format, so 05.12 can never be read as 12 May.
            if (!DateTime.TryParseExact(f[1].Trim(), "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date))
            {
                problems.Add($"line {number}: bad date '{f[1].Trim()}', use yyyy-MM-dd");
                continue;
            }

            EmissionFactor? factor = _calculator.Factors.FirstOrDefault(x =>
                x.Activity.ToString().Equals(activity, StringComparison.OrdinalIgnoreCase));
            if (factor is null)
            {
                problems.Add($"line {number}: unknown activity '{activity}'");
                continue;
            }

            // In the file the decimal separator is always a dot.
            if (!double.TryParse(f[3].Trim(), NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture, out double quantity)
                || quantity <= 0)
            {
                problems.Add($"line {number}: bad quantity '{f[3].Trim()}'");
                continue;
            }

            // Importing the same file twice must not double the emissions.
            bool isDuplicate = existing.Concat(records).Any(r =>
                r.InvoiceNo == invoiceNo
                && r.InvoiceDate == date
                && r.Activity == factor.Activity);
            if (isDuplicate)
            {
                problems.Add($"line {number}: {invoiceNo} is already recorded");
                continue;
            }

            var record = new EmissionRecord
            {
                InvoiceNo = invoiceNo,
                InvoiceDate = date,
                Activity = factor.Activity,
                Quantity = quantity
            };
            _calculator.Calculate(record);
            records.Add(record);
        }

        return new ImportResult(records, problems);
    }
}
